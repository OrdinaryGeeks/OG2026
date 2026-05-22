package com.ordinarygeeks.watch.pairing

import android.util.Log
import com.google.android.gms.wearable.MessageEvent
import com.google.android.gms.wearable.WearableListenerService
import com.ordinarygeeks.watch.health.ExerciseSessionManager
import com.ordinarygeeks.watch.health.WatchExerciseType
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.launch
import org.json.JSONObject
import java.util.UUID

/**
 * Receives workout-control messages from the phone via the Wearable Data
 * Layer. The phone is the source of truth for "is there a workout in
 * progress" — the watch is a sensor + dashboard.
 *
 * Paths:
 *  - `/tlife/workout/start`  body: { sessionId, workoutName, workoutType }
 *  - `/tlife/workout/stop`   body: {} (no params needed)
 *
 * The phone creates the [LiveWorkoutSession] row server-side before sending
 * `start`, so the watch joins an existing session rather than minting one.
 */
class WorkoutCommandListenerService : WearableListenerService() {

    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    override fun onMessageReceived(messageEvent: MessageEvent) {
        when (messageEvent.path) {
            START_PATH -> handleStart(messageEvent)
            STOP_PATH -> handleStop()
        }
    }

    private fun handleStart(event: MessageEvent) {
        val payload = try {
            JSONObject(String(event.data, Charsets.UTF_8))
        } catch (t: Throwable) {
            Log.w(TAG, "bad start payload", t)
            return
        }
        val sessionId = try {
            UUID.fromString(payload.optString("sessionId").trim())
        } catch (t: Throwable) {
            Log.w(TAG, "bad sessionId in start payload", t)
            return
        }
        val workoutName = payload.optString("workoutName").trim()
            .ifEmpty { "Workout" }
        val workoutType = payload.optString("workoutType").trim()
        val type = WatchExerciseType.fromWire(workoutType)
        Log.i(TAG, "phone start: '$workoutName' ($sessionId, ${type.wireName})")
        scope.launch {
            ExerciseSessionManager.startFromPhone(
                applicationContext,
                sessionId,
                workoutName,
                type,
            )
        }
    }

    private fun handleStop() {
        Log.i(TAG, "phone stop")
        scope.launch {
            ExerciseSessionManager.stop(applicationContext)
        }
    }

    companion object {
        private const val TAG = "WorkoutCommandLs"
        const val START_PATH = "/tlife/workout/start"
        const val STOP_PATH = "/tlife/workout/stop"
    }
}
