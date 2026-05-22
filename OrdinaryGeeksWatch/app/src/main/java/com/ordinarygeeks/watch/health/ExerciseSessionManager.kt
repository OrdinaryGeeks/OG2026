package com.ordinarygeeks.watch.health

import android.content.Context
import android.util.Log
import androidx.health.services.client.ExerciseUpdateCallback
import androidx.health.services.client.HealthServices
import androidx.health.services.client.data.Availability
import androidx.health.services.client.data.DataType
import androidx.health.services.client.data.ExerciseConfig
import androidx.health.services.client.data.ExerciseLapSummary
import androidx.health.services.client.data.ExerciseUpdate
import androidx.health.services.client.endExercise
import androidx.health.services.client.startExercise
import com.ordinarygeeks.watch.api.EndSessionWorker
import com.ordinarygeeks.watch.api.TLifeClient
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.launch
import java.util.UUID

/**
 * Single-instance wrapper around [androidx.health.services.client.ExerciseClient]
 * that exposes the rolling state of one active workout as [StateFlow]s and
 * mirrors the metric stream (calories, HR, distance) to the TLife backend.
 *
 * Driven from the phone via [com.ordinarygeeks.watch.pairing.WorkoutCommandListenerService] —
 * the watch UI itself is a passive dashboard, not an initiator.
 */
object ExerciseSessionManager {

    private const val TAG = "ExerciseSessionMgr"
    private const val SAMPLE_POST_INTERVAL_MS = 5_000L

    enum class State { Idle, Active, Ended }

    private val _state = MutableStateFlow(State.Idle)
    val state: StateFlow<State> = _state.asStateFlow()

    private val _workoutName = MutableStateFlow("Workout")
    val workoutName: StateFlow<String> = _workoutName.asStateFlow()

    private val _workoutType = MutableStateFlow(WatchExerciseType.Strength)
    val workoutType: StateFlow<WatchExerciseType> = _workoutType.asStateFlow()

    private val _caloriesSinceStart = MutableStateFlow(0)
    val caloriesSinceStart: StateFlow<Int> = _caloriesSinceStart.asStateFlow()

    private val _heartRate = MutableStateFlow<Int?>(null)
    val heartRate: StateFlow<Int?> = _heartRate.asStateFlow()

    private val _distanceMeters = MutableStateFlow<Double?>(null)
    val distanceMeters: StateFlow<Double?> = _distanceMeters.asStateFlow()

    private val _activeSeconds = MutableStateFlow(0L)
    val activeSeconds: StateFlow<Long> = _activeSeconds.asStateFlow()

    private val _lastError = MutableStateFlow<String?>(null)
    val lastError: StateFlow<String?> = _lastError.asStateFlow()

    private val _serverSessionId = MutableStateFlow<UUID?>(null)
    val serverSessionId: StateFlow<UUID?> = _serverSessionId.asStateFlow()

    private val _lastSyncError = MutableStateFlow<String?>(null)
    val lastSyncError: StateFlow<String?> = _lastSyncError.asStateFlow()

    private val ioScope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    @Volatile
    private var lastSamplePostedAt: Long = 0L

    @Volatile
    private var appContext: Context? = null

    private val callback = object : ExerciseUpdateCallback {
        override fun onExerciseUpdateReceived(update: ExerciseUpdate) {
            update.latestMetrics.getData(DataType.CALORIES_TOTAL)?.let { cum ->
                _caloriesSinceStart.value = cum.total.toInt()
            }

            // HR is a sample data type — take the most recent sample.
            val hrSamples = update.latestMetrics.getData(DataType.HEART_RATE_BPM)
            hrSamples.lastOrNull()?.let { sample ->
                _heartRate.value = sample.value.toInt()
            }

            // Distance only flows when subscribed (cardio workouts).
            update.latestMetrics.getData(DataType.DISTANCE_TOTAL)?.let { cum ->
                _distanceMeters.value = cum.total
            }

            update.activeDurationCheckpoint?.let { ckpt ->
                _activeSeconds.value = ckpt.activeDuration.seconds
            }

            val sid = _serverSessionId.value
            val ctx = appContext
            val now = System.currentTimeMillis()
            if (sid != null && ctx != null &&
                now - lastSamplePostedAt >= SAMPLE_POST_INTERVAL_MS
            ) {
                lastSamplePostedAt = now
                val cal = _caloriesSinceStart.value
                val hr = _heartRate.value
                val dist = _distanceMeters.value
                ioScope.launch {
                    runCatching { TLifeClient.postSample(ctx, sid, cal, hr, dist) }
                        .onFailure {
                            Log.w(TAG, "sample post failed", it)
                            _lastSyncError.value = it.message
                        }
                }
            }
        }

        override fun onLapSummaryReceived(lapSummary: ExerciseLapSummary) = Unit

        override fun onAvailabilityChanged(
            dataType: DataType<*, *>,
            availability: Availability,
        ) {
            Log.d(TAG, "availability $dataType -> $availability")
        }

        override fun onRegistered() {
            Log.d(TAG, "callback registered")
        }

        override fun onRegistrationFailed(throwable: Throwable) {
            Log.e(TAG, "callback registration failed", throwable)
            _lastError.value = throwable.message ?: "registration failed"
        }
    }

    /**
     * Starts an exercise driven by the phone. The phone has already created
     * the [LiveWorkoutSession] row on the backend and passes the [sessionId]
     * — the watch only opens the Health Services exercise and starts posting
     * samples against that id.
     *
     * Idempotent: if a workout is already active, this is a no-op.
     */
    suspend fun startFromPhone(
        context: Context,
        sessionId: UUID,
        workoutName: String,
        type: WatchExerciseType,
    ) {
        if (_state.value == State.Active) {
            Log.i(TAG, "start ignored — already active")
            return
        }
        _lastError.value = null
        _lastSyncError.value = null
        _caloriesSinceStart.value = 0
        _heartRate.value = null
        _distanceMeters.value = null
        _activeSeconds.value = 0
        _serverSessionId.value = sessionId
        _workoutName.value = workoutName
        _workoutType.value = type
        lastSamplePostedAt = 0L
        appContext = context.applicationContext

        val client = HealthServices.getClient(context).exerciseClient
        client.setUpdateCallback(callback)

        val config = ExerciseConfig(
            exerciseType = type.backingType,
            dataTypes = type.dataTypes,
            isAutoPauseAndResumeEnabled = false,
            isGpsEnabled = type == WatchExerciseType.Cardio,
        )
        try {
            client.startExercise(config)
            _state.value = State.Active
            ExerciseForegroundService.start(context.applicationContext)
        } catch (t: Throwable) {
            Log.e(TAG, "startExercise failed", t)
            _lastError.value = t.message ?: "start failed"
            _state.value = State.Idle
            return
        }
    }

    suspend fun stop(context: Context) {
        val client = HealthServices.getClient(context).exerciseClient
        try {
            client.endExercise()
        } catch (t: Throwable) {
            Log.w(TAG, "endExercise threw", t)
            _lastError.value = t.message ?: "end failed"
        }
        ExerciseForegroundService.stop(context.applicationContext)

        val sid = _serverSessionId.value
        val finalCalories = _caloriesSinceStart.value
        val duration = _activeSeconds.value
        if (sid != null) {
            EndSessionWorker.enqueue(
                context.applicationContext,
                sid,
                finalCalories,
                duration,
            )
        }

        _state.value = State.Ended
    }

    fun reset() {
        _state.value = State.Idle
        _caloriesSinceStart.value = 0
        _heartRate.value = null
        _distanceMeters.value = null
        _activeSeconds.value = 0
        _lastError.value = null
        _lastSyncError.value = null
        _serverSessionId.value = null
    }
}
