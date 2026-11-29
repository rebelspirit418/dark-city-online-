using System;
using System.IO;
using System.Linq;
using DarkCity.Combat;
using DarkCity.Player;
using DarkCity.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DarkCity.EditorTools
{
    /// <summary>
    /// Cloud build entry point (GitHub Actions / game-ci). Builds a night-city prototype scene from code:
    /// street grid with towers, wall-runnable walls, an operative with martial arts / focus / guns,
    /// orbit camera, punchable training dummies. Menu: Dark City > Build Windows.
    /// </summary>
    public static class CiBuild
    {
        const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";

        [MenuItem("Dark City/Generate Prototype Scene")]
        public static void GenerateScene()
        {
            EnsureUrp();
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.Soft;
            var sky = new GameObject("Night Sky").AddComponent<NightSky>();
            sky.moon = moon;
            sky.rain = 0.5f;

            var asphalt = MakeMat("Asphalt", new Color(0.04f, 0.05f, 0.05f), 0.1f, 0.85f);
            var concrete = MakeMat("Concrete", new Color(0.1f, 0.12f, 0.11f), 0f, 0.35f);
            var glow = MakeMat("CodeGreen", new Color(0.1f, 1f, 0.35f), 0f, 0.5f, new Color(0.1f, 1f, 0.35f) * 3f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Streets";
            ground.transform.localScale = new Vector3(40, 1, 40);
            ground.GetComponent<Renderer>().sharedMaterial = asphalt;

            var rng = new System.Random(7);
            var blocks = new GameObject("Blocks").transform;
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                {
                    if (x == 0 && z == 0) continue; // open plaza at spawn
                    float h = 15f + (float)rng.NextDouble() * 70f;
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = "Tower";
                    b.transform.SetParent(blocks);
                    b.transform.position = new Vector3(x * 40f, h / 2f, z * 40f);
                    b.transform.localScale = new Vector3(24f, h, 24f);
                    b.GetComponent<Renderer>().sharedMaterial = concrete;
                    b.isStatic = true;

                    // Green window strips for the city glow.
                    var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
                    strip.transform.SetParent(b.transform, false);
                    strip.transform.localPosition = new Vector3(0f, 0.2f, 0.505f);
                    strip.transform.localScale = new Vector3(0.6f, 0.02f, 0.01f);
                    strip.GetComponent<Renderer>().sharedMaterial = glow;

                    var lamp = new GameObject("Street Lamp").AddComponent<Light>();
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1f, 0.75f, 0.45f);
                    lamp.range = 20f; lamp.intensity = 3f;
                    lamp.transform.position = new Vector3(x * 40f + 16f, 6f, z * 40f + 16f);
                }

            // Long wall for practising wall runs.
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall Run Wall";
            wall.transform.position = new Vector3(-8f, 4f, 6f);
            wall.transform.localScale = new Vector3(0.6f, 8f, 30f);
            wall.GetComponent<Renderer>().sharedMaterial = concrete;

            // Training dummies.
            for (int i = 0; i < 4; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                d.name = "Training Dummy";
                d.transform.position = new Vector3(4f + i * 2.5f, 1f, 8f);
                d.AddComponent<Rigidbody>().mass = 60f;
                d.AddComponent<Health>().maxHealth = 80f;
            }

            // Operative.
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Operative";
            player.tag = "Player";
            UnityEngine.Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            player.transform.position = new Vector3(0f, 1.1f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.9f; cc.radius = 0.35f; cc.center = Vector3.zero;
            player.GetComponent<Renderer>().sharedMaterial = MakeMat("Coat", new Color(0.02f, 0.02f, 0.02f), 0.3f, 0.9f);
            player.AddComponent<Health>().isPlayer = true;
            var op = player.AddComponent<OperativeController>();
            player.AddComponent<FocusMeter>();
            player.AddComponent<MartialCombat>();
            player.AddComponent<Gunplay>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            camGo.AddComponent<AudioListener>();
            var orbit = camGo.AddComponent<OrbitCamera>();
            orbit.target = player.transform;
            op.cameraTransform = camGo.transform;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static Material MakeMat(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            Directory.CreateDirectory("Assets/_Project/Art/Materials");
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { name = name, color = color };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        public static void EnsureUrp()
        {
            if (GraphicsSettings.defaultRenderPipeline != null) return;
            Directory.CreateDirectory("Assets/_Project/Settings");
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, "Assets/_Project/Settings/URP_Renderer.asset");
            var asset = UniversalRenderPipelineAsset.Create(data);
            asset.supportsHDR = true;
            asset.msaaSampleCount = 4;
            asset.shadowDistance = 120f;
            AssetDatabase.CreateAsset(asset, "Assets/_Project/Settings/URP_Pipeline.asset");
            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        static void EnableInputSystem()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null) { prop.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        [MenuItem("Dark City/Build Windows")]
        public static void BuildWindows()
        {
            EnableInputSystem();
            PlayerSettings.companyName = "DarkCity";
            PlayerSettings.productName = "Dark City Online";
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            GenerateScene();

            string path = GetArg("-customBuildPath") ?? "Builds/Windows/DarkCityOnline.exe";
            if (!path.EndsWith(".exe")) path = Path.Combine(path, "DarkCityOnline.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? ".");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            Debug.Log($"Build result: {report.summary.result}, path {path}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
