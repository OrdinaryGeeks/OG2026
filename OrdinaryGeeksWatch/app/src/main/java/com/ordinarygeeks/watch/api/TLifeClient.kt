package com.ordinarygeeks.watch.api

import android.content.Context
import com.ordinarygeeks.watch.BuildConfig
import com.ordinarygeeks.watch.auth.WatchAuthStore
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.flow.firstOrNull
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import org.json.JSONObject
import java.time.Instant
import java.util.UUID
import java.util.concurrent.TimeUnit

/**
 * HTTP client for the TLife live-workouts endpoints. Reads credentials from
 * the on-device [WatchAuthStore] (populated by phone pairing); falls back to
 * `BuildConfig.TLIFE_API_BASE` / `TLIFE_DEV_JWT` for local dev when no phone
 * pairing has happened yet.
 */
object TLifeClient {

    private val http: OkHttpClient = OkHttpClient.Builder()
        .callTimeout(15, TimeUnit.SECONDS)
        .connectTimeout(10, TimeUnit.SECONDS)
        .build()

    private val jsonMedia = "application/json; charset=utf-8".toMediaType()

    suspend fun isConfigured(context: Context): Boolean {
        val (base, token) = currentCreds(context)
        return base.isNotEmpty() && token.isNotEmpty()
    }

    suspend fun postSample(
        context: Context,
        sessionId: UUID,
        caloriesSinceStart: Int,
        heartRate: Int?,
        distanceMeters: Double?,
    ) = withContext(Dispatchers.IO) {
        val payload = JSONObject()
            .put("caloriesSinceStart", caloriesSinceStart)
            .put("sampledAt", Instant.now().toString())
        if (heartRate != null) payload.put("heartRate", heartRate)
        if (distanceMeters != null) payload.put("distanceMeters", distanceMeters)
        exec(
            context,
            "POST",
            "/api/tlife/live-workouts/$sessionId/samples",
            payload.toString(),
        )
    }

    suspend fun endSession(
        context: Context,
        sessionId: UUID,
        caloriesSinceStart: Int,
        durationSeconds: Long,
    ) = withContext(Dispatchers.IO) {
        val payload = JSONObject()
            .put("caloriesSinceStart", caloriesSinceStart)
            .put("endedAt", Instant.now().toString())
            .put("durationSeconds", durationSeconds)
            .toString()
        exec(context, "POST", "/api/tlife/live-workouts/$sessionId/end", payload)
    }

    private suspend fun currentCreds(context: Context): Pair<String, String> {
        val store = WatchAuthStore(context)
        val storedBase = store.apiBaseFlow.firstOrNull().orEmpty()
        val storedToken = store.tokenFlow.firstOrNull().orEmpty()
        val base = storedBase.ifEmpty { BuildConfig.TLIFE_API_BASE }
        val token = storedToken.ifEmpty { BuildConfig.TLIFE_DEV_JWT }
        return base.trimEnd('/') to token
    }

    private suspend fun exec(
        context: Context,
        method: String,
        path: String,
        body: String,
    ): String {
        val (base, token) = currentCreds(context)
        if (base.isEmpty() || token.isEmpty()) {
            throw TLifeApiException.NotConfigured()
        }
        val req = Request.Builder()
            .url(base + path)
            .header("Authorization", "Bearer $token")
            .header("Accept", "application/json")
            .method(method, body.toRequestBody(jsonMedia))
            .build()
        val resp = try {
            http.newCall(req).execute()
        } catch (t: Throwable) {
            throw TLifeApiException.Network(t)
        }
        resp.use {
            val text = it.body?.string().orEmpty()
            return when {
                it.isSuccessful -> text
                it.code == 401 -> throw TLifeApiException.Unauthorized()
                it.code in 400..499 ->
                    throw TLifeApiException.ClientError(it.code, text.take(200))
                else -> throw TLifeApiException.ServerError(it.code, text.take(200))
            }
        }
    }
}

sealed class TLifeApiException(message: String) : Exception(message) {
    class NotConfigured : TLifeApiException("TLife not paired and no dev JWT")
    class Network(cause: Throwable) : TLifeApiException(cause.message ?: "network error")
    class Unauthorized : TLifeApiException("HTTP 401")
    class ClientError(val status: Int, body: String) :
        TLifeApiException("HTTP $status: $body")
    class ServerError(val status: Int, body: String) :
        TLifeApiException("HTTP $status: $body")
}
