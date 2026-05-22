package com.ordinarygeeks.watch.health

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.os.Build
import android.os.IBinder
import androidx.core.app.NotificationCompat
import androidx.core.content.getSystemService
import com.ordinarygeeks.watch.MainActivity
import com.ordinarygeeks.watch.R
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.launch

/**
 * Keeps the process alive at FOREGROUND_SERVICE priority while a Health
 * Services exercise is running, so the [ExerciseSessionManager] callback
 * keeps firing after the screen sleeps.
 *
 * The service owns nothing exercise-related itself — it just publishes a
 * persistent notification mirroring the manager's StateFlows. The
 * Health Services lifecycle still lives in [ExerciseSessionManager].
 */
class ExerciseForegroundService : Service() {

    private val scope = CoroutineScope(Dispatchers.Main.immediate)
    private var collectJob: Job? = null

    override fun onCreate() {
        super.onCreate()
        createChannelIfNeeded()
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        startForeground(NOTIF_ID, buildNotification(exerciseName = "Workout", calories = 0, seconds = 0L))

        // Mirror StateFlows -> notification text. The combine() emits whenever
        // any of the three sources change; we throttle implicitly by relying
        // on the manager's ~once-per-second cadence.
        collectJob?.cancel()
        collectJob = scope.launch {
            combine(
                ExerciseSessionManager.caloriesSinceStart,
                ExerciseSessionManager.activeSeconds,
                ExerciseSessionManager.state,
            ) { cal, sec, _ -> cal to sec }
                .collect { (cal, sec) ->
                    val nm = getSystemService<NotificationManager>() ?: return@collect
                    nm.notify(
                        NOTIF_ID,
                        buildNotification("Workout", cal, sec),
                    )
                }
        }
        return START_NOT_STICKY
    }

    override fun onDestroy() {
        collectJob?.cancel()
        super.onDestroy()
    }

    override fun onBind(intent: Intent?): IBinder? = null

    private fun createChannelIfNeeded() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            val channel = NotificationChannel(
                CHANNEL_ID,
                "Exercise tracking",
                NotificationManager.IMPORTANCE_LOW, // silent persistent
            )
            getSystemService<NotificationManager>()?.createNotificationChannel(channel)
        }
    }

    private fun buildNotification(
        exerciseName: String,
        calories: Int,
        seconds: Long,
    ): Notification {
        val tap = PendingIntent.getActivity(
            this,
            0,
            Intent(this, MainActivity::class.java),
            PendingIntent.FLAG_IMMUTABLE,
        )
        return NotificationCompat.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.drawable.ic_launcher_foreground)
            .setContentTitle(exerciseName)
            .setContentText("$calories kcal · ${formatDuration(seconds)}")
            .setOngoing(true)
            .setOnlyAlertOnce(true)
            .setContentIntent(tap)
            .build()
    }

    private fun formatDuration(totalSeconds: Long): String {
        val h = totalSeconds / 3600
        val m = (totalSeconds % 3600) / 60
        val s = totalSeconds % 60
        return if (h > 0) "%d:%02d:%02d".format(h, m, s) else "%d:%02d".format(m, s)
    }

    companion object {
        private const val CHANNEL_ID = "tlife_exercise"
        private const val NOTIF_ID = 4201

        fun start(context: Context) {
            val intent = Intent(context, ExerciseForegroundService::class.java)
            context.startForegroundService(intent)
        }

        fun stop(context: Context) {
            context.stopService(Intent(context, ExerciseForegroundService::class.java))
        }
    }
}
