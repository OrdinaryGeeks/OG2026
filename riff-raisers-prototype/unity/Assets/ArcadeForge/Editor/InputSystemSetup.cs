/*
 * InputSystemSetup — guarantees the new Input System package is installed
 * and Active Input Handling is set to "Both" (covers ENABLE_INPUT_SYSTEM
 * while still letting Input.legacy work in third-party scripts).
 *
 * Runs automatically on Editor load via [InitializeOnLoadMethod] so users
 * don't have to remember to invoke a menu — but Tools/ArcadeForge/Setup
 * also exists for manual re-run.
 *
 * This file deliberately does NOT reference UnityEngine.InputSystem types
 * (no `using UnityEngine.InputSystem;`) so it compiles cleanly even when
 * the package isn't installed yet — exactly the state it needs to recover
 * from. Once it adds the package and Unity recompiles, the runtime
 * InputBindings code (gated on ENABLE_INPUT_SYSTEM) becomes active.
 */
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcadeForge.EditorTools
{
    [InitializeOnLoad]
    public static class InputSystemSetup
    {
        const string PackageId = "com.unity.inputsystem";
        const string PackageVersion = "1.11.2"; // safe Unity 6 default
        const string ManifestPath = "Packages/manifest.json";

        static InputSystemSetup() { EditorApplication.delayCall += () => EnsureSilent(); }

        [MenuItem("Tools/ArcadeForge/Setup Input System")]
        public static void Setup()
        {
            bool changed = Ensure(verbose: true);
            EditorUtility.DisplayDialog(
                "Input System Setup",
                changed
                    ? "Project updated. Unity will reload — if a restart prompt appears, accept it.\n\n" +
                      "Verify: Project Settings → Player → Active Input Handling is now 'Both' or 'Input System Package'."
                    : "Already set up. Active Input Handling and com.unity.inputsystem are in place.",
                "OK");
        }

        /// <summary>Called from the scene-builder menu before a build run.</summary>
        public static bool Ensure(bool verbose = false)
        {
            bool a = EnsurePackage(verbose);
            bool b = EnsureActiveInputHandling(verbose);
            return a || b;
        }

        static void EnsureSilent()
        {
            // Auto-run once at editor load. Silent unless something changed.
            if (Ensure(verbose: false))
                Debug.Log("[ArcadeForge] Input System set up. Recompile expected.");
        }

        // -------------------------------------------------------------- //
        //   Packages/manifest.json                                       //
        // -------------------------------------------------------------- //
        static bool EnsurePackage(bool verbose)
        {
            if (!File.Exists(ManifestPath))
            {
                if (verbose) Debug.LogWarning($"[ArcadeForge] Missing {ManifestPath}");
                return false;
            }
            string text = File.ReadAllText(ManifestPath);
            if (text.Contains($"\"{PackageId}\""))
            {
                if (verbose) Debug.Log($"[ArcadeForge] {PackageId} already in manifest");
                return false;
            }

            // Insert into the "dependencies" object. Naive but deterministic
            // string-edit — avoids pulling in a full JSON dependency just for
            // this single mutation. If the project uses an unusual manifest
            // format, fall back to: Window → Package Manager → Add → input.
            int depsIdx = text.IndexOf("\"dependencies\"");
            if (depsIdx < 0)
            {
                if (verbose) Debug.LogWarning("[ArcadeForge] manifest.json has no 'dependencies' key");
                return false;
            }
            int braceIdx = text.IndexOf('{', depsIdx);
            if (braceIdx < 0) return false;

            string insertion = $"\n    \"{PackageId}\": \"{PackageVersion}\",";
            string updated = text.Insert(braceIdx + 1, insertion);
            File.WriteAllText(ManifestPath, updated);
            Debug.Log($"[ArcadeForge] Added {PackageId}@{PackageVersion} to manifest. Unity will resolve packages.");
            AssetDatabase.Refresh();
            return true;
        }

        // -------------------------------------------------------------- //
        //   PlayerSettings → Active Input Handling                       //
        // -------------------------------------------------------------- //
        // Values: 0 = Input Manager (Old), 1 = Input System Package (New),
        //         2 = Both.
        // The field is internal on PlayerSettings; we reach it via the
        // serialized representation of ProjectSettings.asset.
        const int TargetHandler = 2;

        static bool EnsureActiveInputHandling(bool verbose)
        {
            var settings = Resources.FindObjectsOfTypeAll<PlayerSettings>();
            if (settings == null || settings.Length == 0)
            {
                if (verbose) Debug.LogWarning("[ArcadeForge] Couldn't find PlayerSettings");
                return false;
            }
            var so = new SerializedObject(settings[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null)
            {
                if (verbose) Debug.LogWarning("[ArcadeForge] activeInputHandler property missing (Unity version mismatch?)");
                return false;
            }
            if (prop.intValue == TargetHandler)
            {
                if (verbose) Debug.Log("[ArcadeForge] activeInputHandler already set");
                return false;
            }
            prop.intValue = TargetHandler;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[ArcadeForge] Set Active Input Handling = Both. Restart Unity if controls misbehave.");
            return true;
        }
    }
}
