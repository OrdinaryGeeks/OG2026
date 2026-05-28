import java.util.Properties

plugins {
    alias(libs.plugins.android.application)
    alias(libs.plugins.kotlin.android)
    alias(libs.plugins.kotlin.compose)
}

// Read dev-only secrets from local.properties (gitignored). Both values
// default to empty strings — at runtime the app surfaces "API not configured"
// instead of crashing if you forget to set them.
val localProps = Properties().apply {
    val f = rootProject.file("local.properties")
    if (f.exists()) f.inputStream().use { load(it) }
}
val tlifeApiBase: String = localProps.getProperty("tlife.api.base", "")
val tlifeDevJwt: String = localProps.getProperty("tlife.dev.jwt", "")

android {
    namespace = "com.ordinarygeeks.watch"
    compileSdk = 35

    defaultConfig {
        applicationId = "com.ordinarygeeks.tlife"
        // Wear OS 3 = SDK 30 (Galaxy Watch 4+). Below this we can't rely on
        // Health Services or the modern Wear Compose stack.
        minSdk = 30
        targetSdk = 34
        versionCode = 1
        versionName = "0.1.0"

        buildConfigField("String", "TLIFE_API_BASE", "\"$tlifeApiBase\"")
        buildConfigField("String", "TLIFE_DEV_JWT", "\"$tlifeDevJwt\"")
    }

    buildTypes {
        release {
            isMinifyEnabled = false
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"), "proguard-rules.pro")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    kotlinOptions {
        jvmTarget = "17"
    }

    buildFeatures {
        compose = true
        buildConfig = true
    }
}

dependencies {
    implementation(libs.core.splashscreen)
    implementation(libs.activity.compose)
    implementation(libs.lifecycle.runtime.ktx)
    implementation(libs.lifecycle.runtime.compose)

    implementation(platform(libs.compose.bom))
    implementation(libs.compose.ui)
    implementation(libs.compose.ui.tooling.preview)
    debugImplementation(libs.compose.ui.tooling)

    implementation(libs.wear.compose.foundation)
    implementation(libs.wear.compose.material)

    implementation(libs.health.services.client)
    implementation(libs.play.services.wearable)
    implementation(libs.okhttp)
    implementation(libs.datastore.preferences)
    implementation(libs.work.runtime.ktx)
}
