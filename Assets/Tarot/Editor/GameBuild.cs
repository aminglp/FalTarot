using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using Tarot.Game;

namespace Tarot.Editor
{
    public static class GameBuild
    {
        public const string ScenePath = ContentFactory.Root + "Scenes/ReadingRoom.unity";
        public static void PrepareProject()
        {
            string folder = ContentFactory.Root + "Data/";
            AssetDatabase.ForceReserializeAssets(
                AssetDatabase.FindAssets("t:ScriptableObject", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .ToArray());
            AssetDatabase.SaveAssets();
            var cfg = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config);
            if (cfg.style.profile.Length < 3 || cfg.CreateCatalog().Cards.Count != 78)
                throw new System.Exception("Incomplete catalog or theme");
            Debug.Log("TAROT_SETTINGS_VERIFIED");
        }
        public static void MakeScene()
        {
            if (System.IO.File.Exists(ScenePath))
                throw new System.Exception("Authored scene already exists.");
            var config = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Table Camera", typeof(Camera), typeof(AudioListener),
                                        typeof(PhysicsRaycaster))
                             .GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f, .01f, .06f);
            camera.allowHDR = false;
            camera.transform.position = Vector3.back * config.style.tableDepth;
            var root = new GameObject("Reading Room", typeof(GameRoot), typeof(AudioSource));
            var table = new GameObject("Table and cards");
            var canvas =
                new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster))
                    .GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            new GameObject("Player input", typeof(EventSystem), typeof(StandaloneInputModule));
            var source = root.GetComponent<AudioSource>();
            source.playOnAwake = false;
            root.GetComponent<GameRoot>().Configure(config, camera, table.transform, canvas, source);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.Exception("Scene save failed");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Tarot/Build Windows")]
        public static void Windows() => WindowsV5();
        public static void WindowsV5() => Build(false, "Delivery/Windows-v5/FalTarot.exe");
        public static void WindowsV4() => Build(false, "Delivery/Windows-v4/FalTarot.exe");
        public static void ValidationBuild() => Build(true);
        public static void WindowsV3() => Build(false, "Delivery/Windows-v3/FalTarot.exe");
        [System.Serializable] sealed class ModelFile { public string model; }
        static void Build(bool validation, string output = "Delivery/Windows/FalTarot.exe")
        {
            const string runtime = "Delivery/LocalAI";
            var cfg = AssetDatabase.LoadAssetAtPath<TarotSettings>(ContentFactory.Config);
            var active = JsonUtility.FromJson<ModelFile>(cfg.synthesis.text).model;
            foreach (string required in new[] { active, "llama-completion.exe", "llama-completion-impl.dll" })
                if (!File.Exists(Path.Combine(runtime, required)))
                    throw new FileNotFoundException("Install the offline runtime before building: " + required);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath },
                locationPathName =
                    validation ? "Delivery/Reports/QAPlayerV5/FalTarot.exe" : output,
                extraScriptingDefines = validation ? new[] { "TAROT_QA" } : System.Array.Empty<string>(),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
            });
            Debug.Log("TAROT_WINDOWS " + report.summary.result + " bytes=" + report.summary.totalSize);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows player failed");
            var dest = Path.Combine(Path.GetDirectoryName(report.summary.outputPath), "LocalAI");
            Directory.CreateDirectory(dest);
            foreach (var source in Directory.EnumerateFiles(runtime))
            {
                var name = Path.GetFileName(source);
                if (name.StartsWith("LICENSE") ||
                    name == "llama-completion.exe" || name.EndsWith(".dll") || name == active)
                    File.Copy(source, Path.Combine(dest, name), true);
            }
        }
    }
}
