package com.ordinarygeeks.watch.pairing

import android.util.Log
import com.google.android.gms.wearable.MessageEvent
import com.google.android.gms.wearable.WearableListenerService
import com.ordinarygeeks.watch.auth.WatchAuthStore
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.launch
import org.json.JSONObject

/**
 * Receives pairing payloads from the Flutter phone app and persists them
 * into [WatchAuthStore]. Payload format:
 *
 * ```
 * { "apiBase": "https://og.example.com", "token": "eyJhbGciOi…" }
 * ```
 *
 * Sender side lives in `MainActivity.kt` inside the Flutter app — see the
 * `tlife/watch_pairing` MethodChannel.
 */
class PairingListenerService : WearableListenerService() {

    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    override fun onMessageReceived(messageEvent: MessageEvent) {
        if (messageEvent.path != PAIR_PATH) return

        val payload = try {
            JSONObject(String(messageEvent.data, Charsets.UTF_8))
        } catch (t: Throwable) {
            Log.w(TAG, "bad pairing payload", t)
            return
        }
        val apiBase = payload.optString("apiBase").trim()
        val token = payload.optString("token").trim()
        if (apiBase.isEmpty() || token.isEmpty()) {
            Log.w(TAG, "pairing payload missing apiBase or token")
            return
        }

        scope.launch {
            WatchAuthStore(applicationContext).set(apiBase, token)
            Log.i(TAG, "paired with ${redact(apiBase)}")
        }
    }

    private fun redact(s: String) = s.take(24) + if (s.length > 24) "…" else ""

    companion object {
        private const val TAG = "PairingListener"
        const val PAIR_PATH = "/tlife/pair"
    }
}
