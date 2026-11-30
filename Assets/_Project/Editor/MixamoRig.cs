using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DarkCity.EditorTools
{
    /// <summary>
    /// Turns the Mixamo character and clips in Assets/ThirdParty/Mixamo into a ready human prefab:
    /// humanoid avatar, shared clips (idle/walk/run loops, punch, kick, dodge, hit, death), an Animator
    /// controller and URP materials. Returns null when the files are missing so builds fall back to
    /// the procedural humanoid.
    /// </summary>
    public static class MixamoRig
    {
        const string Dir = "Assets/ThirdParty/Mixamo/";
        const string OutDir = "Assets/_Project/Art/Characters/";

        // clip role -> candidate file names (first one found wins)
        static readonly (string role, string[] files, bool loop)[] Clips =
        {
            ("Idle",  new[] { "Breathing_Idle", "Idle" }, true),
            ("Walk",  new[] { "Walking", "Walk" }, true),
            ("Run",   new[] { "Running", "Run" }, true),
            ("Punch", new[] { "Hook_Punch", "Punching" }, false),
            ("Punch2", new[] { "Punching_Bag", "Cross_Punch" }, false),
            ("Shoot", new[] { "Shooting_Pistol", "Shooting" }, false),
            ("FightIdle", new[] { "Fighting_Idle" }, true),
            ("Kick",  new[] { "Roll_Kicking", "Kick", "Mma_Kick" }, false),
            ("Dodge", new[] { "Dodging", "Dodge", "Standing_Dodge" }, false),
            ("Hit",   new[] { "Hit_Reaction", "Head_Hit" }, false),
            ("Die",   new[] { "Dying", "Death" }, false),
        };

        /// <summary>Same graph with the guard-up fighting idle, for enemies and police on foot.</summary>
        public static RuntimeAnimatorController FighterController { get; private set; }

        public static GameObject Setup()
        {
            string charPath = Dir + "Character.fbx";
            if (!File.Exists(charPath)) return null;

            var ci = (ModelImporter)AssetImporter.GetAtPath(charPath);
            if (ci.animationType != ModelImporterAnimationType.Human || ci.importAnimation || ci.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                ci.animationType = ModelImporterAnimationType.Human;
                ci.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                ci.importAnimation = false;
                ci.materialImportMode = ModelImporterMaterialImportMode.None;
                ci.SaveAndReimport();
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(charPath).OfType<Avatar>().FirstOrDefault();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(charPath);
            if (!avatar || !avatar.isValid || !model) { Debug.LogWarning("Mixamo avatar invalid, using procedural humanoids."); return null; }

            var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
            foreach (var (role, files, loop) in Clips)
            {
                string path = files.Select(f => Dir + f + ".fbx").FirstOrDefault(File.Exists);
                if (path == null) continue;
                var clip = ImportClip(path, avatar, role, loop);
                if (clip) clips[role] = clip;
            }
            if (!clips.ContainsKey("Idle")) return null;

            var controller = BuildController(clips);
            FighterController = controller;
            if (clips.TryGetValue("FightIdle", out var fight))
            {
                var ov = new AnimatorOverrideController(controller) { name = "HumanFighter" };
                ov[clips["Idle"]] = fight;
                string ovPath = OutDir + "HumanFighter.overrideController";
                AssetDatabase.DeleteAsset(ovPath);
                AssetDatabase.CreateAsset(ov, ovPath);
                FighterController = ov;
            }
            var materials = BuildMaterials();
            return BuildPrefab(model, avatar, controller, materials);
        }

        static AnimationClip ImportClip(string path, Avatar avatar, string role, bool loop)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = avatar;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = true;
            var defs = imp.defaultClipAnimations;
            if (defs.Length > 0)
            {
                var c = defs[0];
                c.name = role;
                c.loopTime = loop;
                // Keep the body over the character controller: bake root motion into the pose.
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true;
                imp.clipAnimations = new[] { c };
            }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__preview__"));
        }

        static AnimatorController BuildController(System.Collections.Generic.Dictionary<string, AnimationClip> clips)
        {
            Directory.CreateDirectory(OutDir);
            string path = OutDir + "Human.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            foreach (var t in new[] { "Punch", "Punch2", "Kick", "Dodge", "Shoot", "Hit" }) ac.AddParameter(t, AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;

            AnimatorState loco;
            if (clips.ContainsKey("Walk") || clips.ContainsKey("Run"))
            {
                loco = ac.CreateBlendTreeInController("Locomotion", out var tree, 0);
                tree.blendParameter = "Speed";
                tree.useAutomaticThresholds = false;
                tree.AddChild(clips["Idle"], 0f);
                if (clips.TryGetValue("Walk", out var w)) tree.AddChild(w, 1.6f);
                if (clips.TryGetValue("Run", out var r)) tree.AddChild(r, 5.5f);
            }
            else
            {
                loco = sm.AddState("Locomotion");
                loco.motion = clips["Idle"];
            }
            sm.defaultState = loco;

            foreach (var role in new[] { "Punch", "Punch2", "Kick", "Dodge", "Shoot", "Hit" })
            {
                if (!clips.TryGetValue(role, out var clip)) continue;
                var st = sm.AddState(role);
                st.motion = clip;
                st.speed = role == "Hit" ? 1.4f : 1.25f;   // snappier, 2000s action game timing
                var to = sm.AddAnyStateTransition(st);
                to.AddCondition(AnimatorConditionMode.If, 0f, role);
                to.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                to.duration = 0.06f; to.canTransitionToSelf = true;
                var back = st.AddTransition(loco);
                back.hasExitTime = true; back.exitTime = 0.85f; back.duration = 0.15f;
            }
            if (clips.TryGetValue("Die", out var die))
            {
                var st = sm.AddState("Die");
                st.motion = die;
                var to = sm.AddAnyStateTransition(st);
                to.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
                to.duration = 0.1f; to.canTransitionToSelf = false;
                var back = st.AddTransition(loco);   // revive
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                back.duration = 0.2f;
            }
            AssetDatabase.SaveAssets();
            return ac;
        }

        static (Material body, Material hair) BuildMaterials()
        {
            Material Make(string name, string albedo, string normal, bool cutout)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                var a = Tex(Dir + albedo, false);
                if (a) m.SetTexture("_BaseMap", a);
                var n = Tex(Dir + normal, true);
                if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", 0.35f);
                if (cutout)
                {
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0f);   // hair cards are single-sided
                }
                string p = OutDir + name + ".mat";
                AssetDatabase.DeleteAsset(p);
                AssetDatabase.CreateAsset(m, p);
                return m;
            }
            return (Make("HumanBody", "Ch33_body_albedo.png", "Ch33_body_normal.png", false),
                    Make("HumanHair", "Ch33_hair_albedo.png", "Ch33_hair_normal.png", true));
        }

        static Texture2D Tex(string path, bool normal)
        {
            if (!File.Exists(path)) return null;
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type || imp.maxTextureSize != 2048)
            {
                imp.textureType = type; imp.maxTextureSize = 2048;
                imp.alphaIsTransparency = !normal;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static GameObject BuildPrefab(GameObject model, Avatar avatar, RuntimeAnimatorController controller, (Material body, Material hair) mats)
        {
            var go = (GameObject)Object.Instantiate(model);
            go.name = "Human";
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                bool hair = r.name.Contains("Hair") || r.name.Contains("Eyelash");
                r.sharedMaterials = Enumerable.Repeat(hair ? mats.hair : mats.body, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Directory.CreateDirectory("Assets/_Project/Prefabs");
            const string path = "Assets/_Project/Prefabs/Human.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
