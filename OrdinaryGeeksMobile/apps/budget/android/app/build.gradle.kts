// android/app/build.gradle.kts — Budget section app
//
// Key values dictated by the architecture doc:
//   applicationId = "com.ordinarygeeks.budget"
//
// minSdk follows the OG monorepo default (24 = Android 7.0); compileSdk and
// targetSdk pick up Flutter's current recommendations via flutter.compileSdkVersion.

plugins {
    id("com.android.application")
    id("kotlin-android")
    id("dev.flutter.flutter-gradle-plugin")
}

android {
    namespace = "com.ordinarygeeks.budget"
    compileSdk = flutter.compileSdkVersion
    ndkVersion = flutter.ndkVersion

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    kotlinOptions {
        jvmTarget = JavaVersion.VERSION_17.toString()
    }

    defaultConfig {
        applicationId = "com.ordinarygeeks.budget"   // ← architecture-required value
        minSdk        = 24
        targetSdk     = flutter.targetSdkVersion
        versionCode   = flutter.versionCode
        versionName   = flutter.versionName
    }

    buildTypes {
        release {
            // Replace with your release signing config before shipping.
            signingConfig = signingConfigs.getByName("debug")
        }
    }
}

flutter {
    source = "../.."
}
