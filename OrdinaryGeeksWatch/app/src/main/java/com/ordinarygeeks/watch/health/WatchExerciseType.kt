package com.ordinarygeeks.watch.health

import androidx.health.services.client.data.DataType
import androidx.health.services.client.data.ExerciseType

/**
 * Maps the phone-supplied workout type onto a Health Services [ExerciseType]
 * and the set of [DataType]s we want to subscribe to for that workout.
 *
 * Strength workouts track HR + calories only. Cardio additionally tracks
 * cumulative distance so the phone can populate distance on the resulting
 * ExerciseEntry.
 */
enum class WatchExerciseType(
    val wireName: String,
    val backingType: ExerciseType,
    val dataTypes: Set<DataType<*, *>>,
) {
    Strength(
        wireName = "strength",
        backingType = ExerciseType.STRENGTH_TRAINING,
        dataTypes = setOf(DataType.CALORIES_TOTAL, DataType.HEART_RATE_BPM),
    ),
    Cardio(
        wireName = "cardio",
        backingType = ExerciseType.RUNNING,
        dataTypes = setOf(
            DataType.CALORIES_TOTAL,
            DataType.HEART_RATE_BPM,
            DataType.DISTANCE_TOTAL,
        ),
    );

    companion object {
        /** Defaults unknown / empty types to Strength — safer for indoor use. */
        fun fromWire(value: String?): WatchExerciseType =
            entries.firstOrNull { it.wireName.equals(value, ignoreCase = true) }
                ?: Strength
    }
}
