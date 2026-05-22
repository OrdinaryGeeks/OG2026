package com.ordinarygeeks.watch.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.wear.compose.material.Button
import androidx.wear.compose.material.MaterialTheme
import androidx.wear.compose.material.Scaffold
import androidx.wear.compose.material.Text
import androidx.wear.compose.material.TimeText
import com.ordinarygeeks.watch.health.ExerciseSessionManager
import com.ordinarygeeks.watch.health.WatchExerciseType
import kotlinx.coroutines.launch

@Composable
fun CalorieApp() {
    val state by ExerciseSessionManager.state.collectAsStateWithLifecycle()
    Scaffold(timeText = { TimeText() }) {
        when (state) {
            ExerciseSessionManager.State.Idle,
            ExerciseSessionManager.State.Ended -> WaitingScreen()
            ExerciseSessionManager.State.Active -> LiveDashboardScreen()
        }
    }
}

@Composable
private fun WaitingScreen() {
    val lastError by ExerciseSessionManager.lastError.collectAsStateWithLifecycle()
    val lastSyncError by ExerciseSessionManager.lastSyncError.collectAsStateWithLifecycle()

    Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center,
            modifier = Modifier.padding(16.dp),
        ) {
            Text(
                text = "TLife",
                style = MaterialTheme.typography.title2,
            )
            Spacer(modifier = Modifier.height(8.dp))
            Text(
                text = "Start a workout on your phone",
                style = MaterialTheme.typography.caption2,
                color = MaterialTheme.colors.onSurfaceVariant,
            )
            lastError?.let {
                Spacer(modifier = Modifier.height(8.dp))
                Text(
                    text = it,
                    style = MaterialTheme.typography.caption3,
                    color = MaterialTheme.colors.error,
                )
            }
            lastSyncError?.let {
                Spacer(modifier = Modifier.height(4.dp))
                Text(
                    text = "sync: $it",
                    style = MaterialTheme.typography.caption3,
                    color = MaterialTheme.colors.error,
                )
            }
        }
    }
}

@Composable
private fun LiveDashboardScreen() {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    val workoutName by ExerciseSessionManager.workoutName.collectAsStateWithLifecycle()
    val workoutType by ExerciseSessionManager.workoutType.collectAsStateWithLifecycle()
    val calories by ExerciseSessionManager.caloriesSinceStart.collectAsStateWithLifecycle()
    val heartRate by ExerciseSessionManager.heartRate.collectAsStateWithLifecycle()
    val distance by ExerciseSessionManager.distanceMeters.collectAsStateWithLifecycle()
    val seconds by ExerciseSessionManager.activeSeconds.collectAsStateWithLifecycle()
    val serverSessionId by ExerciseSessionManager.serverSessionId.collectAsStateWithLifecycle()
    val syncError by ExerciseSessionManager.lastSyncError.collectAsStateWithLifecycle()

    Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
        Column(
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center,
            modifier = Modifier.padding(12.dp),
        ) {
            Text(
                text = workoutName,
                style = MaterialTheme.typography.caption1,
                fontWeight = FontWeight.Bold,
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = "$calories kcal",
                style = MaterialTheme.typography.title2,
            )
            Spacer(modifier = Modifier.height(2.dp))
            Text(
                text = heartRate?.let { "♥ $it bpm" } ?: "♥ —",
                style = MaterialTheme.typography.caption2,
            )
            if (workoutType == WatchExerciseType.Cardio) {
                Spacer(modifier = Modifier.height(2.dp))
                Text(
                    text = distance?.let { "%.2f km".format(it / 1000.0) } ?: "0.00 km",
                    style = MaterialTheme.typography.caption2,
                )
            }
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = formatDuration(seconds),
                style = MaterialTheme.typography.caption3,
                color = MaterialTheme.colors.onSurfaceVariant,
            )
            Spacer(modifier = Modifier.height(2.dp))
            Text(
                text = syncStatusLabel(serverSessionId != null, syncError),
                style = MaterialTheme.typography.caption3,
                color = if (syncError != null) MaterialTheme.colors.error
                        else MaterialTheme.colors.onSurfaceVariant,
            )
            Spacer(modifier = Modifier.height(10.dp))
            Button(onClick = {
                scope.launch { ExerciseSessionManager.stop(context) }
            }) {
                Text("Stop")
            }
        }
    }
}

private fun syncStatusLabel(synced: Boolean, error: String?): String = when {
    error != null -> "sync error"
    synced -> "syncing"
    else -> "starting…"
}

private fun formatDuration(totalSeconds: Long): String {
    val h = totalSeconds / 3600
    val m = (totalSeconds % 3600) / 60
    val s = totalSeconds % 60
    return if (h > 0) "%d:%02d:%02d".format(h, m, s) else "%d:%02d".format(m, s)
}
