package com.ordinarygeeks.watch.api

import android.content.Context
import android.util.Log
import androidx.work.BackoffPolicy
import androidx.work.Constraints
import androidx.work.CoroutineWorker
import androidx.work.Data
import androidx.work.NetworkType
import androidx.work.OneTimeWorkRequestBuilder
import androidx.work.OneTimeWorkRequest
import androidx.work.WorkManager
import androidx.work.WorkerParameters
import androidx.work.workDataOf
import java.time.Duration
import java.util.UUID

/**
 * Durably finalizes a live workout. Once the user taps Stop on the watch
 * this worker is enqueued; WorkManager retries with exponential backoff
 * until the call lands. Survives screen-off, app death, and watch reboots.
 *
 * Idempotent on the server side ([LiveWorkoutsController.End] returns the
 * existing row when called twice), so a double-fire is harmless.
 */
class EndSessionWorker(
    appContext: Context,
    params: WorkerParameters,
) : CoroutineWorker(appContext, params) {

    override suspend fun doWork(): Result {
        val sessionIdStr = inputData.getString(KEY_SESSION_ID) ?: return Result.failure()
        val sessionId = runCatching { UUID.fromString(sessionIdStr) }.getOrNull()
            ?: return Result.failure()
        val calories = inputData.getInt(KEY_CALORIES, 0)
        val seconds = inputData.getLong(KEY_DURATION_S, 0L)

        return try {
            TLifeClient.endSession(applicationContext, sessionId, calories, seconds)
            Result.success()
        } catch (e: TLifeApiException.Network) {
            Log.w(TAG, "network failure, will retry", e)
            Result.retry()
        } catch (e: TLifeApiException.ServerError) {
            Log.w(TAG, "server ${e.status}, will retry", e)
            Result.retry()
        } catch (e: TLifeApiException.Unauthorized) {
            // Token expired or revoked — re-pair from phone. Retrying burns
            // battery, so give up and surface the failure via WorkInfo.
            Log.e(TAG, "401, giving up", e)
            Result.failure()
        } catch (e: TLifeApiException.ClientError) {
            Log.e(TAG, "${e.status}, giving up", e)
            Result.failure()
        } catch (e: TLifeApiException.NotConfigured) {
            // No creds yet — keep retrying. User may pair from phone shortly.
            Log.w(TAG, "not configured, will retry", e)
            Result.retry()
        }
    }

    companion object {
        private const val TAG = "EndSessionWorker"
        private const val KEY_SESSION_ID = "sessionId"
        private const val KEY_CALORIES = "calories"
        private const val KEY_DURATION_S = "durationSeconds"
        private const val UNIQUE_PREFIX = "end-session-"

        fun enqueue(
            context: Context,
            sessionId: UUID,
            caloriesSinceStart: Int,
            durationSeconds: Long,
        ) {
            val data: Data = workDataOf(
                KEY_SESSION_ID to sessionId.toString(),
                KEY_CALORIES to caloriesSinceStart,
                KEY_DURATION_S to durationSeconds,
            )
            val constraints = Constraints.Builder()
                .setRequiredNetworkType(NetworkType.CONNECTED)
                .build()
            val request: OneTimeWorkRequest =
                OneTimeWorkRequestBuilder<EndSessionWorker>()
                    .setInputData(data)
                    .setConstraints(constraints)
                    .setBackoffCriteria(
                        BackoffPolicy.EXPONENTIAL,
                        Duration.ofSeconds(10),
                    )
                    .build()
            // Unique name per-session so re-tapping Stop on the same session
            // collapses into one job instead of stacking duplicates.
            WorkManager.getInstance(context)
                .enqueueUniqueWork(
                    UNIQUE_PREFIX + sessionId,
                    androidx.work.ExistingWorkPolicy.REPLACE,
                    request,
                )
        }
    }
}
