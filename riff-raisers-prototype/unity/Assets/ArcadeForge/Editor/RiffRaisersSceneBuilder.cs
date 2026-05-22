/*
 * RiffRaisersSceneBuilder — Editor menu that scaffolds a runnable scene.
 *
 *   Tools / ArcadeForge / Build Riff Raisers Scene   builds + opens the scene
 *   Tools / ArcadeForge / Clear Saved Progress       deletes the progress file
 *   Tools / ArcadeForge / Reveal Persistent Path     opens Application.persistentDataPath
 *
 * --------------------------------------------------------------------------
 *  TEMPLATE — cloning this for a NEW 2D-to-Unity prototype
 * --------------------------------------------------------------------------
 *  1. Copy this file to Assets/ArcadeForge/Editor/MyPrototypeSceneBuilder.cs
 *  2. Rename the class + menu paths.
 *  3. Drop your prototype's envelope JSON next to RiffRaisersEnvelopes.json
 *     in Assets/ArcadeForge/Runtime/Resources/.
 *  4. Point EnvelopesResource at it on the Bootstrap component (either by
 *     editing the constant below, or by setting it in the Inspector after
 *     this script spawns the Bootstrap GameObject).
 *  5. The Bootstrap MonoBehaviour is intentionally GAME-AGNOSTIC about which
 *     envelopes drive it — it just reads what's in the registry. If your
 *     new prototype needs different runtime behavior, copy + rename
 *     Bootstrap.cs too; keep the data-layer files shared.
 * --------------------------------------------------------------------------
 *
 * The build is deliberately minimal: Camera + Light + a single GameObject
 * with Bootstrap. Bootstrap.Start() builds tiles, entities, HUD, etc. at
 * runtime — so the scene file stays tiny and you can iterate on envelopes
 * without re-running the builder. Click the menu when you've changed the
 * Bootstrap public API or you want a clean slate.
 */
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcadeForge.EditorTools
{
    public static class RiffRaisersSceneBuilder
    {
        const string SceneDir = "Assets/Scenes";
        const string ScenePath = "Assets/Scenes/RiffRaisers.unity";
        const string EnvelopesResource = "RiffRaisersEnvelopes";

        [MenuItem("Tools/ArcadeForge/Build Riff Raisers Scene")]
        public static void BuildScene()
        {
            // Ensure the new Input System is installed + Active Input Handling
            // is set to "Both" before building. Required per CLAUDE.md.
            // If this triggers a package install, Unity will recompile — the
            // user may need to re-run this menu after the editor reloads.
            if (InputSystemSetup.Ensure(verbose: false))
            {
                EditorUtility.DisplayDialog(
                    "Input System Updated",
                    "The new Input System package and/or Active Input Handling " +
                    "was just configured. Unity is recompiling now.\n\n" +
                    "After the recompile finishes, re-run " +
                    "Tools → ArcadeForge → Build Riff Raisers Scene.",
                    "OK");
                return;
            }

            // Confirm before nuking unsaved work.
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.Log("[ArcadeForge] Build cancelled — unsaved scene.");
                    return;
                }
            }

            // Verify the envelope resource exists.
            var ta = Resources.Load<TextAsset>(EnvelopesResource);
            if (ta == null)
            {
                EditorUtility.DisplayDialog(
                    "Envelopes Missing",
                    $"Couldn't find Resources/{EnvelopesResource}.json under Assets/.\n\n" +
                    "Expected at:\n  Assets/ArcadeForge/Runtime/Resources/RiffRaisersEnvelopes.json",
                    "OK");
                return;
            }

            // Fresh empty scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "RiffRaisers";

            // Camera — top-down orthographic, positioned over the 4×4 play area.
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            camGo.AddComponent<AudioListener>();
            // Position is set again at runtime once tile-size is known; this
            // is just to give the editor preview something sensible.
            camGo.transform.position = new Vector3(3f, 12f, 3f);
            camGo.transform.rotation = Quaternion.Euler(75f, 0f, 0f);

            // One directional light so primitives don't render pitch-black.
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;
            light.color = new Color(1f, 0.95f, 0.85f);
            lightGo.transform.rotation = Quaternion.Euler(50f, 30f, 0f);

            // Bootstrap GameObject — owns Bootstrap.cs which constructs
            // everything else (HUD canvas, world tiles, player, enemies).
            var bootGo = new GameObject("Bootstrap");
            var boot = bootGo.AddComponent<ArcadeForge.Runtime.Bootstrap>();
            boot.EnvelopesResource = EnvelopesResource;

            // Save.
            if (!Directory.Exists(SceneDir)) Directory.CreateDirectory(SceneDir);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            // Add to Build Settings if not already there.
            AddSceneToBuildSettings(ScenePath);

            // Reopen so the user lands on a freshly-saved scene.
            EditorSceneManager.OpenScene(ScenePath);

            Debug.Log($"[ArcadeForge] Built {ScenePath}. Press Play to run.");
            EditorUtility.DisplayDialog(
                "Riff Raisers Scene Built",
                $"Saved to: {ScenePath}\n\nPress Play to run.\n\n" +
                "Bootstrap.Start() builds tiles, entities, HUD, and rhythm panel " +
                "from the envelope JSON. If you change the JSON you do NOT need " +
                "to rebuild the scene — just press Play again.",
                "OK");
        }

        [MenuItem("Tools/ArcadeForge/Clear Saved Progress")]
        public static void ClearSavedProgress()
        {
            var path = Path.Combine(Application.persistentDataPath, "riff-raisers.progress.v1.json");
            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log($"[ArcadeForge] Deleted {path}");
            }
            else
            {
                Debug.Log($"[ArcadeForge] No saved progress to delete at {path}");
            }
        }

        [MenuItem("Tools/ArcadeForge/Reveal Persistent Path")]
        public static void RevealPersistentPath()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        [MenuItem("Tools/ArcadeForge/Open Riff Raisers Scene")]
        public static void OpenScene()
        {
            if (File.Exists(ScenePath))
            {
                if (EditorSceneManager.GetActiveScene().isDirty &&
                    !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            else
            {
                Debug.LogWarning($"[ArcadeForge] Scene not built yet. Use 'Build Riff Raisers Scene' first.");
            }
        }

        static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == scenePath) return;
            var grown = new EditorBuildSettingsScene[scenes.Length + 1];
            System.Array.Copy(scenes, grown, scenes.Length);
            grown[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = grown;
        }
    }
}
