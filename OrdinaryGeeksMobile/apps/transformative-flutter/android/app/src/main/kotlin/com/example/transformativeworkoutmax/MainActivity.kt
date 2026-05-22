package com.example.transformativeworkoutmax

import android.util.Log
import com.google.android.gms.tasks.Tasks
import com.google.android.gms.wearable.Wearable
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

class MainActivity : FlutterActivity() {

    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)

        MethodChannel(flutterEngine.dartExecutor.binaryMessenger, CHANNEL)
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "sendPairingMessage" -> {
                        val apiBase = call.argument<String>("apiBase").orEmpty()
                        val token = call.argument<String>("token").orEmpty()
                        if (apiBase.isEmpty() || token.isEmpty()) {
                            result.error("ARG", "apiBase and token are required", null)
                            return@setMethodCallHandler
                        }
                        runOnIo(result) {
                            sendToAllNodes(
                                path = PAIR_PATH,
                                json = """{"apiBase":${jsonStr(apiBase)},"token":${jsonStr(token)}}""",
                            )
                        }
                    }
                    "sendWorkoutStart" -> {
                        val sessionId = call.argument<String>("sessionId").orEmpty()
                        val workoutName = call.argument<String>("workoutName").orEmpty()
                        val workoutType = call.argument<String>("workoutType").orEmpty()
                        if (sessionId.isEmpty()) {
                            result.error("ARG", "sessionId is required", null)
                            return@setMethodCallHandler
                        }
                        runOnIo(result) {
                            sendToAllNodes(
                                path = START_PATH,
                                json = """{"sessionId":${jsonStr(sessionId)},"workoutName":${jsonStr(workoutName)},"workoutType":${jsonStr(workoutType)}}""",
                            )
                        }
                    }
                    "sendWorkoutStop" -> {
                        runOnIo(result) {
                            sendToAllNodes(path = STOP_PATH, json = "{}")
                        }
                    }
                    else -> result.notImplemented()
                }
            }
    }

    private fun runOnIo(result: MethodChannel.Result, block: suspend () -> Int) {
        scope.launch {
            try {
                val count = block()
                withContext(Dispatchers.Main) { result.success(count) }
            } catch (t: Throwable) {
                Log.e(TAG, "wearable send failed", t)
                withContext(Dispatchers.Main) {
                    result.error("SEND", t.message, null)
                }
            }
        }
    }

    /**
     * Pushes [json] to every paired wearable node at [path] and returns the
     * count of nodes that ack'd. Zero means no paired watch is reachable —
     * Wear OS routes Data Layer messages over Bluetooth, so the watch must
     * be on, paired, and within range.
     */
    private suspend fun sendToAllNodes(path: String, json: String): Int =
        withContext(Dispatchers.IO) {
            val nodeClient = Wearable.getNodeClient(this@MainActivity)
            val messageClient = Wearable.getMessageClient(this@MainActivity)
            val nodes = Tasks.await(nodeClient.connectedNodes)
            if (nodes.isEmpty()) return@withContext 0

            val payload = json.toByteArray(Charsets.UTF_8)
            var ack = 0
            for (node in nodes) {
                try {
                    Tasks.await(messageClient.sendMessage(node.id, path, payload))
                    ack++
                } catch (t: Throwable) {
                    Log.w(TAG, "node ${node.displayName} send failed", t)
                }
            }
            ack
        }

    private fun jsonStr(s: String): String =
        "\"" + s.replace("\\", "\\\\").replace("\"", "\\\"") + "\""

    companion object {
        private const val TAG = "TLifeMainActivity"
        private const val CHANNEL = "tlife/watch_pairing"
        private const val PAIR_PATH = "/tlife/pair"
        private const val START_PATH = "/tlife/workout/start"
        private const val STOP_PATH = "/tlife/workout/stop"
    }
}
