using System;
using System.IO;
using System.Linq;
using DarkCity.Combat;
using DarkCity.Player;
using DarkCity.World;
using DarkCity.Npc;
using DarkCity.Progression;
using DarkCity.UI;
using DarkCity.Net;
using DarkCity.Missions;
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
        static GameObject HumanPrefab;

        const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";

        [MenuItem("Dark City/Generate Prototype Scene")]
        public static void GenerateScene()
        {
            EnsureUrp();
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Skinned Mixamo human (or null -> procedural humanoids) shared by every character in the scene.
            HumanPrefab = MixamoRig.Setup();
            var library = new GameObject("Humanoid Library").AddComponent<DarkCity.Animation.HumanoidLibrary>();
            library.humanPrefab = HumanPrefab;
            library.fighterController = MixamoRig.FighterController;

            var moonGo = new GameObject("Moon");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.Soft;
            var sky = new GameObject("Night Sky").AddComponent<NightSky>();
            sky.moon = moon;
            sky.rain = 0.5f;

            var asphalt = MakeMat("Asphalt", new Color(0.04f, 0.05f, 0.05f), 0.1f, 0.85f);
            var concrete = MakeMat("Concrete", new Color(0.1f, 0.12f, 0.11f), 0f, 0.35f);
            var facade = MakeWindowMaterial();

            // Photo-scanned CC0 materials (ambientCG) and a night city HDRI (Poly Haven); greybox fallback if missing.
            var scanAsphalt = RealAssets.Pbr("Asphalt031", 0.8f, 0f, 0.8f);
            if (scanAsphalt)
            {
                scanAsphalt.SetTextureScale("_BaseMap", new Vector2(100f, 100f));   // 400 m street plane, 4 m per tile
                asphalt = scanAsphalt;
            }
            var scanConcrete = RealAssets.Pbr("Concrete049", 0.4f);
            if (scanConcrete) { scanConcrete.SetTextureScale("_BaseMap", new Vector2(15f, 2f)); concrete = scanConcrete; }
            var scannedFacades = new[]
            {
                RealAssets.Pbr("Facade009", 0.6f, 3f), RealAssets.Pbr("Facade017", 0.6f, 3f),
                RealAssets.Pbr("Facade018A", 0.6f, 3f), RealAssets.Pbr("Facade001", 0.5f),
                RealAssets.Pbr("Facade006", 0.5f),
            }.Where(m => m).ToArray();
            var skyMat = RealAssets.Sky("shanghai_bund", 0.5f);
            if (skyMat) { sky.nightSkybox = skyMat; RenderSettings.skybox = skyMat; }
            var lampPole = MakeMat("LampPole", new Color(0.04f, 0.05f, 0.05f), 0.8f, 0.5f);
            var lampHead = MakeMat("LampHead", new Color(1f, 0.8f, 0.5f), 0f, 0.5f, new Color(1f, 0.7f, 0.4f) * 6f);
            var glow = MakeMat("CodeGreen", new Color(0.1f, 1f, 0.35f), 0f, 0.5f, new Color(0.1f, 1f, 0.35f) * 3f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Streets";
            ground.transform.localScale = new Vector3(40, 1, 40);
            ground.GetComponent<Renderer>().sharedMaterial = asphalt;

            var rng = new System.Random(7);
            var blocks = new GameObject("Blocks").transform;
            blocks.gameObject.AddComponent<BeaconBlinker>();
            var roofGear = MakeMat("RoofGear", new Color(0.08f, 0.09f, 0.085f), 0.4f, 0.4f);
            var beacon = MakeMat("RoofBeacon", new Color(1f, 0.05f, 0.05f), 0f, 0.5f, new Color(1f, 0.05f, 0.05f) * 12f);
            var billboardMats = new[]
            {
                MakeMat("BillboardJade", new Color(0.2f, 1f, 0.5f), 0f, 0.5f, new Color(0.15f, 1f, 0.45f) * 4f),
                MakeMat("BillboardAmber", new Color(1f, 0.7f, 0.25f), 0f, 0.5f, new Color(1f, 0.6f, 0.2f) * 4f),
                MakeMat("BillboardCold", new Color(0.6f, 0.85f, 1f), 0f, 0.5f, new Color(0.5f, 0.8f, 1f) * 3.5f),
            };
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
                    b.isStatic = true;
                    var tiling = b.AddComponent<FacadeTiling>();
                    if (scannedFacades.Length > 0 && rng.NextDouble() < 0.7)
                    {
                        // Scanned facade textures cover about 10 x 10 m; whole tiles keep the windows aligned.
                        b.GetComponent<Renderer>().sharedMaterial = scannedFacades[rng.Next(scannedFacades.Length)];
                        tiling.bayWidth = 10f; tiling.floorHeight = 10f; tiling.windowsPerTexture = 1;
                        tiling.wholeTiles = true;
                    }
                    else b.GetComponent<Renderer>().sharedMaterial = facade;

                    // Green window strips for the city glow.
                    var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
                    strip.transform.SetParent(b.transform, false);
                    strip.transform.localPosition = new Vector3(0f, 0.2f, 0.505f);
                    strip.transform.localScale = new Vector3(0.6f, 0.02f, 0.01f);
                    strip.GetComponent<Renderer>().sharedMaterial = glow;

                    // Skyline detail: roof units, masts with blinking beacons, the odd neon billboard.
                    Vector3 roof = new Vector3(x * 40f, h, z * 40f);
                    GameObject Roof(string n, Vector3 off, Vector3 sc, Material m)
                    {
                        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        g.name = n; UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
                        g.transform.SetParent(blocks); g.transform.position = roof + off; g.transform.localScale = sc;
                        g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true;
                        return g;
                    }
                    for (int u = 0; u < 2; u++)
                        Roof("Roof Unit", new Vector3((float)rng.NextDouble() * 14f - 7f, 0.9f, (float)rng.NextDouble() * 14f - 7f), new Vector3(3f, 1.8f, 2.5f), roofGear);
                    if (h > 45f)
                    {
                        float mast = 6f + (float)rng.NextDouble() * 10f;
                        Roof("Mast", new Vector3(0f, mast / 2f, 0f), new Vector3(0.35f, mast, 0.35f), roofGear);
                        var bc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        bc.name = "Beacon"; UnityEngine.Object.DestroyImmediate(bc.GetComponent<Collider>());
                        bc.transform.SetParent(blocks); bc.transform.position = roof + Vector3.up * (mast + 0.3f); bc.transform.localScale = Vector3.one * 0.7f;
                        bc.GetComponent<Renderer>().sharedMaterial = beacon;
                    }
                    if (h > 30f && rng.NextDouble() < 0.3)
                    {
                        var face = rng.Next(2) == 0 ? Vector3.forward : Vector3.right;
                        var panel = Roof("Billboard", face * 10.5f + Vector3.up * 6.5f, Vector3.one, billboardMats[rng.Next(billboardMats.Length)]);
                        panel.transform.rotation = Quaternion.LookRotation(face);
                        panel.transform.localScale = new Vector3(16f, 7f, 0.3f);
                        foreach (float s2 in new[] { -5f, 5f })
                            Roof("Billboard Leg", face * 10.5f + Vector3.Cross(Vector3.up, face) * s2 + Vector3.up * 1.5f, new Vector3(0.4f, 3f, 0.4f), roofGear);
                    }

                    var lamp = new GameObject("Street Lamp").AddComponent<Light>();
                    lamp.type = LightType.Point;
                    lamp.color = new Color(1f, 0.75f, 0.45f);
                    lamp.range = 20f; lamp.intensity = 3f;
                    lamp.transform.position = new Vector3(x * 40f + 16f, 6f, z * 40f + 16f);
                    var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pole.name = "Lamp Pole";
                    pole.transform.position = new Vector3(x * 40f + 16f, 3f, z * 40f + 16f);
                    pole.transform.localScale = new Vector3(0.2f, 6f, 0.2f);
                    pole.GetComponent<Renderer>().sharedMaterial = lampPole;
                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    UnityEngine.Object.DestroyImmediate(bulb.GetComponent<Collider>());
                    bulb.name = "Lamp Head";
                    bulb.transform.position = new Vector3(x * 40f + 16f, 6.1f, z * 40f + 16f);
                    bulb.transform.localScale = new Vector3(0.6f, 0.15f, 0.6f);
                    bulb.GetComponent<Renderer>().sharedMaterial = lampHead;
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
            DarkCity.Animation.HumanoidVisuals.Attach(player, HumanPrefab);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            BuildPostFx();
            var orbit = camGo.AddComponent<OrbitCamera>();
            orbit.target = player.transform;
            op.cameraTransform = camGo.transform;

            // Rules of the simulation: alert level, enemies by alert, respawn at hardlines, HUD.
            var systems = new GameObject("Systems");
            systems.AddComponent<SystemAlert>();
            var spawner = systems.AddComponent<EnemySpawner>();
            spawner.player = player.transform;
            spawner.rankMaterials = new[]
            {
                MakeMat("RankThug", new Color(0.3f, 0.2f, 0.12f), 0f, 0.4f),
                MakeMat("RankSecurity", new Color(0.1f, 0.12f, 0.25f), 0.2f, 0.5f),
                MakeMat("RankOperative", new Color(0.2f, 0.2f, 0.22f), 0.4f, 0.7f),
                MakeMat("RankAgent", new Color(0.05f, 0.08f, 0.06f), 0.6f, 0.9f, new Color(0.05f, 0.4f, 0.12f)),
            };
            var life = player.AddComponent<OperativeLife>();
            var hardlineGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hardlineGo.name = "Hardline Phone";
            hardlineGo.transform.position = new Vector3(3f, 1.1f, -3f);
            hardlineGo.transform.localScale = new Vector3(0.6f, 2.2f, 0.6f);
            hardlineGo.GetComponent<Renderer>().sharedMaterial = glow;
            UnityEngine.Object.DestroyImmediate(hardlineGo.GetComponent<BoxCollider>());
            var hlTrigger = hardlineGo.AddComponent<SphereCollider>();
            hlTrigger.isTrigger = true; hlTrigger.radius = 1.5f;
            var hardline = hardlineGo.AddComponent<Hardline>();
            hardline.hardlineId = "start";
            var spawnMarker = new GameObject("Fallback Spawn").transform;
            spawnMarker.position = player.transform.position;
            life.fallbackSpawn = spawnMarker;
            hardline.spawnPoint = spawnMarker;

            // Pedestrians; a few will be taken over by the system.
            var pedMat = MakeMat("Pedestrian", new Color(0.35f, 0.35f, 0.33f), 0f, 0.4f);
            var eyeMat = MakeMat("Eyes", Color.black, 0f, 0.8f, Color.black);
            var rngPed = new System.Random(99);
            // Lantern District (East-Asian quarter) and enterable interiors.
            LanternDistrict.Build(scannedFacades);
            LanternDistrict.Interior("noodle_bar", "Noodle Bar", new Vector3(-7.9f, 0f, 182f), 90f, new Vector3(1000f, -200f, 0f), "noodle");
            LanternDistrict.Interior("tea_house", "Tea House", new Vector3(7.9f, 0f, 238f), -90f, new Vector3(1040f, -200f, 0f), "tea");
            LanternDistrict.Interior("lobby_28", "Apartment Lobby", new Vector3(-27.9f, 0f, 0f), 90f, new Vector3(1080f, -200f, 0f), "lobby");

            for (int i = 0; i < 24; i++)
            {
                var ped = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                ped.name = "Pedestrian";
                UnityEngine.Object.DestroyImmediate(ped.GetComponent<CapsuleCollider>());
                ped.transform.position = i < 14
                    ? new Vector3((float)(rngPed.NextDouble() * 120 - 60), 1.1f, (float)(rngPed.NextDouble() * 120 - 60))
                    : LanternDistrict.RandomStreetPoint(rngPed);
                ped.GetComponent<Renderer>().sharedMaterial = pedMat;
                var pcc = ped.AddComponent<CharacterController>();
                pcc.height = 1.85f; pcc.radius = 0.33f;
                ped.AddComponent<Health>().maxHealth = 40f;
                var eyes = GameObject.CreatePrimitive(PrimitiveType.Cube);
                UnityEngine.Object.DestroyImmediate(eyes.GetComponent<BoxCollider>());
                eyes.name = "Eyes";
                eyes.transform.SetParent(ped.transform, false);
                eyes.transform.localPosition = new Vector3(0f, 0.78f, 0.12f);
                eyes.transform.localScale = new Vector3(0.14f, 0.03f, 0.02f);
                eyes.GetComponent<Renderer>().sharedMaterial = eyeMat;
                DarkCity.Animation.HumanoidVisuals.Attach(ped, HumanPrefab, h => h.skinColor = new Color((float)(0.4 + rngPed.NextDouble() * 0.4), (float)(0.3 + rngPed.NextDouble() * 0.3), (float)(0.25 + rngPed.NextDouble() * 0.25)), (float)(0.94 + rngPed.NextDouble() * 0.1));
                var head = DarkCity.Animation.HumanoidVisuals.Head(ped);
                if (head)
                {
                    // Glowing eyes ride on the head bone so they follow the animation.
                    eyes.transform.SetParent(head, true);
                    eyes.transform.position = head.position + ped.transform.forward * 0.1f + Vector3.up * 0.07f;
                    eyes.transform.rotation = ped.transform.rotation;
                    eyes.transform.localScale = Vector3.one;
                    eyes.transform.localScale = new Vector3(0.12f / eyes.transform.lossyScale.x, 0.02f / eyes.transform.lossyScale.y, 0.02f / eyes.transform.lossyScale.z);
                }
                var npc = ped.AddComponent<PossessedNpc>();
                npc.eyeRenderers = new[] { eyes.GetComponent<Renderer>() };
            }

            hardlineGo.AddComponent<HardlineTravelMenu>().displayName = "Travel  (hardline)";

            // Network + mission framework + menus.
            var netGo = new GameObject("Network");
            netGo.AddComponent<NetClient>().localPlayer = player.transform;
            systems.AddComponent<MissionSystem>();
            var bridge = systems.AddComponent<NetGameBridge>();
            bridge.player = op;
            bridge.playerHealth = player.GetComponent<Health>();
            systems.AddComponent<ChatUi>();
            systems.AddComponent<InventoryMenu>().playerHealth = player.GetComponent<Health>();
            systems.AddComponent<SocialPrompts>();
            var creator = systems.AddComponent<CharacterCreator>();
            creator.enabled = false;
            var connect = systems.AddComponent<ConnectScreen>();
            connect.creator = creator;

            var vendorMat = MakeMat("Vendor", new Color(0.2f, 0.25f, 0.2f), 0.2f, 0.6f, new Color(0.1f, 0.5f, 0.2f));
            Contact<VendorMenu>("Arms Dealer", new Vector3(-6f, 1f, 10f), vendorMat).vendorId = "arms_dealer";
            Contact<VendorMenu>("Tailor", new Vector3(-6f, 1f, 14f), vendorMat).vendorId = "tailor";
            Contact<VendorMenu>("Code Broker", new Vector3(-6f, 1f, 18f), vendorMat).vendorId = "code_broker";
            Contact<AbilityTrainer>("Dojo Master", new Vector3(10f, 1f, -8f), vendorMat);

            // First mission: walk to the marker, defeat two hostiles, return to the plaza.
            Directory.CreateDirectory("Assets/_Project/Data/Missions");
            const string mPath = "Assets/_Project/Data/Missions/TutorialWake.asset";
            AssetDatabase.DeleteAsset(mPath);
            var wake = ScriptableObject.CreateInstance<MissionDefinition>();
            wake.missionId = "tutorial_wake"; wake.title = "Wake Up Call";
            wake.briefing = "Someone left a message for you under the overpass. Read it. Then make sure nobody followed you.";
            wake.rewardXp = 150; wake.rewardMoney = 200;
            wake.objectives = new[]
            {
                new Objective { type = ObjectiveType.GoTo, description = "Find the message under the overpass", targetId = "overpass" },
                new Objective { type = ObjectiveType.Defeat, description = "Deal with the two hostiles", count = 2 },
                new Objective { type = ObjectiveType.GoTo, description = "Get back to the plaza payphone", targetId = "plaza" },
            };
            AssetDatabase.CreateAsset(wake, mPath);
            var contact = Contact<MissionContact>("Stranger in a grey coat", new Vector3(6f, 1f, 6f), vendorMat);
            contact.mission = wake;
            contact.dialogue = new[]
            {
                "You hear it too, don't you. The hum behind the rain.",
                "There's a message waiting for you under the overpass. It isn't safe to say it out loud.",
            };
            Marker("overpass", new Vector3(40f, 1f, 40f));
            Marker("plaza", new Vector3(3f, 1f, -3f));

            BuildStoryMissions(vendorMat);
            BuildTraffic();

            var hud = systems.AddComponent<OperativeHud>();
            hud.health = player.GetComponent<Health>();
            hud.focus = player.GetComponent<FocusMeter>();
            hud.guns = player.GetComponent<Gunplay>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>Simulated-city grading: green tint, desaturated, high contrast, bloom on lights, vignette.</summary>
        static void BuildPostFx()
        {
            const string path = "Assets/_Project/Settings/PostFx.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.6f); bloom.threshold.Override(0.85f); bloom.scatter.Override(0.78f);
            bloom.tint.Override(new Color(0.8f, 1f, 0.85f));
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.35f); ca.contrast.Override(30f); ca.saturation.Override(-35f);
            ca.colorFilter.Override(new Color(0.8f, 1f, 0.84f));
            // The simulated city's grade: green shadows, pale green-gold highlights.
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.2f, 0.58f, 0.32f)); split.highlights.Override(new Color(0.82f, 1f, 0.7f)); split.balance.Override(-25f);
            var lgg = profile.Add<LiftGammaGain>(true);
            lgg.lift.Override(new Vector4(0.95f, 1.05f, 0.95f, -0.03f)); lgg.gain.Override(new Vector4(0.97f, 1.04f, 0.97f, 0.03f));
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.4f); vig.smoothness.Override(0.5f);
            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.16f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium3); grain.intensity.Override(0.3f); grain.response.Override(0.8f);
            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            AssetDatabase.SaveAssets();
            var vol = new GameObject("Post FX").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            new GameObject("Wet Reflections").AddComponent<DarkCity.World.WetReflections>();
        }

        /// <summary>Procedural skyscraper facade: dark wall, glass windows, about a third lit warm or cool.</summary>
        static Material MakeWindowMaterial()
        {
            const int cells = 8, cellPx = 32, size = cells * cellPx;
            var baseTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var emiTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(1234);
            Color wall = new Color(0.07f, 0.075f, 0.09f), glass = new Color(0.03f, 0.04f, 0.06f);
            Color[] litColors = { new Color(0.55f, 1f, 0.6f), new Color(0.75f, 0.95f, 0.7f), new Color(1f, 0.85f, 0.6f), new Color(0.4f, 0.9f, 0.5f) };
            for (int cy = 0; cy < cells; cy++)
                for (int cx = 0; cx < cells; cx++)
                {
                    bool lit = rng.NextDouble() < 0.28;
                    Color lc = litColors[rng.Next(litColors.Length)] * (float)(0.5 + rng.NextDouble() * 0.5);
                    for (int y = 0; y < cellPx; y++)
                        for (int x = 0; x < cellPx; x++)
                        {
                            bool isWindow = x >= 5 && x < cellPx - 5 && y >= 7 && y < cellPx - 4;
                            int px = cx * cellPx + x, py = cy * cellPx + y;
                            baseTex.SetPixel(px, py, isWindow ? (lit ? lc : glass) : wall);
                            emiTex.SetPixel(px, py, isWindow && lit ? lc : Color.black);
                        }
                }
            var baseT = SaveTexture(baseTex, "FacadeBase");
            var emiT = SaveTexture(emiTex, "FacadeEmission");
            var m = MakeMat("Building", Color.white, 0.4f, 0.75f, Color.white * 1.8f);
            m.SetTexture("_BaseMap", baseT);
            m.SetTexture("_EmissionMap", emiT);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D SaveTexture(Texture2D tex, string name)
        {
            Directory.CreateDirectory("Assets/_Project/Art/Textures");
            string path = $"Assets/_Project/Art/Textures/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static T Contact<T>(string name, Vector3 pos, Material mat) where T : Component
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.position = pos;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var zone = go.AddComponent<SphereCollider>();
            zone.isTrigger = true; zone.radius = 1.8f;
            DarkCity.Animation.HumanoidVisuals.Attach(go, HumanPrefab);
            var c = go.AddComponent<T>();
            if (c is ProximityMenu pm) pm.displayName = name;
            return c;
        }


        // ---------- Story missions (ids, factions and objective counts match Server/missions.json) ----------

        static void BuildStoryMissions(Material contactMat)
        {
            MissionDefinition Def(string id, string title, string faction, int level, int xp, int money, string briefing, params Objective[] objectives)
            {
                string path = $"Assets/_Project/Data/Missions/{id}.asset";
                AssetDatabase.DeleteAsset(path);
                var m = ScriptableObject.CreateInstance<MissionDefinition>();
                m.missionId = id; m.title = title; m.faction = faction; m.levelRequired = level;
                m.rewardXp = xp; m.rewardMoney = money; m.briefing = briefing; m.objectives = objectives;
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
            Objective Go(string marker, string text) => new Objective { type = ObjectiveType.GoTo, targetId = marker, description = text };
            Objective Fight(int n, string text) => new Objective { type = ObjectiveType.Defeat, count = n, description = text };
            Objective Hold(float sec, string text) => new Objective { type = ObjectiveType.Survive, seconds = sec, description = text };
            void Give(string who, Vector3 at, MissionDefinition m, params string[] lines)
            {
                var c = Contact<MissionContact>(who, at, contactMat);
                c.mission = m; c.dialogue = lines;
            }

            Marker("lantern_gate", new Vector3(0f, 1f, 156f));
            Marker("lantern_market", new Vector3(4f, 1f, 222f));
            Marker("pagoda", new Vector3(0f, 1f, 296f));
            Marker("noodle_door", new Vector3(-4.5f, 1f, 182f));
            Marker("tea_door", new Vector3(4.5f, 1f, 238f));
            Marker("subway_stair", new Vector3(-60f, 1f, -20f));
            Marker("dojo", new Vector3(10f, 1f, -11f));

            // Wardens: keep the streets quiet, whatever is behind the hum.
            Give("Warden Sergeant Adair", new Vector3(14f, 1f, -14f),
                Def("ward_patrol_01", "Quiet Streets", "wardens", 2, 220, 300,
                    "Possessed citizens are gathering at the Lantern Gate. Disperse them before the alert climbs.",
                    Go("lantern_gate", "Reach the Lantern Gate"), Fight(3, "Put down three hostiles")),
                "The city is a machine. Machines need maintenance.",
                "Go to the Lantern Gate. Bring them down, quietly.");
            Give("Warden Lieutenant Brask", new Vector3(18f, 1f, -14f),
                Def("ward_patrol_02", "Sweep The Subway", "wardens", 4, 420, 600,
                    "Something is nesting under the west stairs. Sweep it, then report back at the plaza.",
                    Go("subway_stair", "Go down to the west subway stair"), Fight(4, "Clear four hostiles"), Go("plaza", "Report at the plaza")),
                "The tunnels hum louder every night.",
                "Sweep the west stair. Don't let anything follow you up.");

            // Free Signal: wake the sleepers, whatever it costs.
            Give("Free Signal runner Echo", new Vector3(-4f, 1f, 162f),
                Def("signal_tag_01", "Paint The Wall", "free_signal", 2, 220, 250,
                    "Climb the run wall by the plaza and leave our mark. Then show the Lantern District you were there.",
                    Go("dojo", "Tag the wall by the dojo"), Go("lantern_market", "Be seen at the night market")),
                "You felt it too. The rain falls a frame too late.",
                "Leave a mark where they can see it. Then disappear into the market.");
            Give("Free Signal elder Mother Rook", new Vector3(-4f, 1f, 170f),
                Def("signal_tag_02", "Wake A Sleeper", "free_signal", 4, 450, 500,
                    "A sleeper eats at the noodle bar every night. Wake them, hold off whatever comes, then walk them to the tea house.",
                    Go("noodle_door", "Find the sleeper at the noodle bar"), Hold(30f, "Hold them off for 30 seconds"), Go("tea_door", "Walk them to the tea house")),
                "Every one we wake makes the hum weaker.",
                "Every one we wake makes the agents angrier. Be quick.");

            // Brokers: information has a price.
            Give("Broker Lin Sato", new Vector3(5f, 1f, 214f),
                Def("broker_drop_01", "Dead Drop", "brokers", 2, 200, 450,
                    "A package waits under the pagoda. Bring it back to the plaza without opening it.",
                    Go("pagoda", "Collect the drop at the pagoda"), Go("plaza", "Deliver it to the plaza")),
                "Everything in this city is for sale. Even silence.",
                "Pagoda. Package. Plaza. Don't open it.");
            Give("Broker Vex", new Vector3(5f, 1f, 228f),
                Def("broker_drop_02", "Double Ledger", "brokers", 4, 400, 900,
                    "Someone is selling our ledger twice. Meet the buyer at the market, deal with the sellers, then lie low.",
                    Go("lantern_market", "Meet the buyer at the night market"), Fight(2, "Deal with the two sellers"), Hold(20f, "Lie low for 20 seconds")),
                "Two ledgers. One of them is a lie. Both of them are worth killing for.");

            // Everyone: the dojo and the first real chase.
            Give("Dojo Sensei", new Vector3(14f, 1f, -4f),
                Def("dojo_trial", "The Dojo Trial", "none", 3, 300, 150,
                    "Five opponents. No weapons. Show what your body remembers.",
                    Fight(5, "Defeat five opponents with your hands")),
                "Your body knows more than your mind allows.",
                "Five opponents. Hands only.");
            Give("Voice on the payphone", new Vector3(16f, 1f, 4f),
                Def("agent_escape_01", "Run", "none", 5, 600, 400,
                    "They found you. Survive the first wave, then keep moving until the line goes quiet.",
                    Hold(25f, "Survive the first wave"), Hold(30f, "Keep moving until the line goes quiet")),
                "Don't talk. Listen. They know your face now.",
                "When the phone goes dead, run.");
        }


        /// <summary>Ambient cars (CC0 models) for the downtown grid; skipped if the models are missing.</summary>
        static void BuildTraffic()
        {
            var paints = new[] { new Color(0.08f, 0.09f, 0.1f), new Color(0.25f, 0.27f, 0.3f), new Color(0.05f, 0.12f, 0.08f), new Color(0.35f, 0.33f, 0.3f) };
            var prefabs = new System.Collections.Generic.List<GameObject>();
            string[] ids = { "skipjack", "broadside", "longnote", "quickstep" };
            Directory.CreateDirectory("Assets/_Project/Prefabs");
            // MakeMat recreates assets by name, so shared materials are made exactly once.
            var trim = MakeMat("TrafficTrim", new Color(0.015f, 0.015f, 0.018f), 0.2f, 0.5f);
            var shared = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["glass"] = MakeMat("TrafficGlass", new Color(0.02f, 0.03f, 0.03f), 0.9f, 0.97f),
                ["trim"] = trim, ["interior"] = trim,
                ["chrome"] = MakeMat("TrafficChrome", new Color(0.55f, 0.58f, 0.62f), 1f, 0.9f),
                ["headlight"] = MakeMat("TrafficHeadlight", Color.white, 0f, 0.9f, new Color(0.9f, 1f, 0.9f) * 6f),
                ["taillight"] = MakeMat("TrafficTaillight", new Color(0.6f, 0f, 0f), 0f, 0.9f, new Color(1f, 0.05f, 0.05f) * 5f),
                ["signal"] = MakeMat("TrafficSignal", new Color(1f, 0.4f, 0.05f), 0f, 0.8f, new Color(1f, 0.35f, 0.02f) * 2f),
                ["tyre"] = MakeMat("TrafficTyre", new Color(0.02f, 0.02f, 0.022f), 0f, 0.3f),
                ["rim"] = MakeMat("TrafficRim", new Color(0.6f, 0.62f, 0.66f), 1f, 0.8f),
            };
            for (int i = 0; i < ids.Length; i++)
            {
                if (!CarModels.Exists(ids[i])) continue;
                var root = new GameObject("Car " + ids[i]);
                var mats = new System.Collections.Generic.Dictionary<string, Material>(shared) { ["paint"] = MakeMat("TrafficPaint" + i, paints[i], 0.8f, 0.9f) };
                var model = CarModels.Build(ids[i], root.transform, mats);
                var bb = model.bounds;
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(bb.center.x, Mathf.Max(bb.center.y, 0.7f), bb.center.z);
                col.size = new Vector3(bb.size.x, Mathf.Max(bb.size.y - 0.3f, 1f), bb.size.z);
                var beam = new GameObject("Headlight Beam").AddComponent<Light>();
                beam.transform.SetParent(root.transform, false);
                beam.transform.localPosition = new Vector3(0f, 0.7f, bb.max.z + 0.3f);
                beam.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                beam.type = LightType.Spot; beam.range = 22f; beam.spotAngle = 70f; beam.intensity = 3f;
                beam.color = new Color(0.85f, 1f, 0.9f); beam.shadows = LightShadows.None;
                string path = $"Assets/_Project/Prefabs/Traffic_{ids[i]}.prefab";
                AssetDatabase.DeleteAsset(path);
                prefabs.Add(PrefabUtility.SaveAsPrefabAsset(root, path));
                UnityEngine.Object.DestroyImmediate(root);
            }
            if (prefabs.Count == 0) return;
            new GameObject("City Traffic").AddComponent<CityTraffic>().carPrefabs = prefabs.ToArray();
        }

        static void Marker(string id, Vector3 pos)
        {
            var go = new GameObject($"Marker {id}");
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 3f;
            go.AddComponent<MissionMarker>().markerId = id;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 8f; l.intensity = 5f; l.color = new Color(0.2f, 1f, 0.4f);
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
