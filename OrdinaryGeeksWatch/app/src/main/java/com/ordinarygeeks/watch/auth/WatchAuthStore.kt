package com.ordinarygeeks.watch.auth

import android.content.Context
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.map

/**
 * Persistent store for the watch's TLife credentials, populated by the phone
 * over the Wearable Data Layer ([com.ordinarygeeks.watch.pairing.PairingListenerService]).
 *
 * Everything is per-process — there's no encrypted DataStore on Wear OS, but
 * the watch is single-user and the token still expires server-side. Treat
 * this like a session cookie, not a long-lived secret.
 */
class WatchAuthStore(private val context: Context) {

    val apiBaseFlow: Flow<String> = context.dataStore.data.map {
        it[KEY_API_BASE] ?: ""
    }
    val tokenFlow: Flow<String> = context.dataStore.data.map {
        it[KEY_TOKEN] ?: ""
    }

    suspend fun set(apiBase: String, token: String) {
        context.dataStore.edit {
            it[KEY_API_BASE] = apiBase
            it[KEY_TOKEN] = token
        }
    }

    suspend fun clear() {
        context.dataStore.edit {
            it.remove(KEY_API_BASE)
            it.remove(KEY_TOKEN)
        }
    }

    companion object {
        private val KEY_API_BASE = stringPreferencesKey("api_base")
        private val KEY_TOKEN = stringPreferencesKey("token")

        // File-scoped extension keeps the DataStore instance singleton-per-process
        // without bringing in a DI framework.
        private val Context.dataStore by preferencesDataStore("watch_auth")
    }
}
