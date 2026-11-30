using System;
using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>
    /// Gives a character its body: the skinned, animated human when available, otherwise the procedural
    /// primitive humanoid. The skinned body is scaled to a real height and stood on the character's feet.
    /// </summary>
    public static class HumanoidVisuals
    {
        public const float TargetHeight = 1.8f;

        public static void Attach(GameObject go, GameObject prefab = null, Action<ProceduralHumanoid> configureFallback = null, float heightScale = 1f, bool fighter = false, RuntimeAnimatorController controllerOverride = null)
        {
            if (!prefab && HumanoidLibrary.Instance) prefab = HumanoidLibrary.Instance.humanPrefab;
            if (!prefab)
            {
                var h = go.AddComponent<ProceduralHumanoid>();
                configureFallback?.Invoke(h);
                go.AddComponent<ProceduralAnimator>();
                return;
            }

            var body = UnityEngine.Object.Instantiate(prefab, go.transform);
            body.name = "Body";
            if (fighter && !controllerOverride && HumanoidLibrary.Instance) controllerOverride = HumanoidLibrary.Instance.fighterController;
            if (controllerOverride)
            {
                var a = body.GetComponent<Animator>();
                if (a) a.runtimeAnimatorController = controllerOverride;
            }
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one;

            // Normalise height (guards against unit differences between exporters).
            var renderers = body.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f) body.transform.localScale *= TargetHeight * heightScale / b.size.y;
                b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                var cc = go.GetComponent<CharacterController>();
                float feetLocal = cc ? cc.center.y - cc.height / 2f : -1f;
                float feetWorld = go.transform.TransformPoint(new Vector3(0f, feetLocal, 0f)).y;
                body.transform.position += Vector3.up * (feetWorld - b.min.y);
            }

            // Crowd variety: everyone but the player gets their own shade of suit and hair.
            bool isPlayer = go.CompareTag("Player") || go.name.Contains("Driver") || go.name.Contains("Player") || go.name.Contains("Operative");
            if (!isPlayer)
            {
                var mpb = new MaterialPropertyBlock();
                float v = UnityEngine.Random.Range(0.62f, 1.08f);
                var tint = new Color(v * UnityEngine.Random.Range(0.94f, 1.04f), v, v * UnityEngine.Random.Range(0.94f, 1.06f));
                float hv = UnityEngine.Random.Range(0.35f, 1.1f);
                foreach (var r in renderers)
                {
                    bool hair = r.name.Contains("Hair") || r.name.Contains("Eyelash");
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", hair ? new Color(hv, hv * 0.92f, hv * 0.85f) : tint);
                    r.SetPropertyBlock(mpb);
                }
            }

            // The placeholder capsule renderer is no longer needed.
            var own = go.GetComponent<MeshRenderer>();
            if (own) own.enabled = false;
            go.AddComponent<MixamoAnimator>();
        }

        /// <summary>Head bone of the skinned body (for eyes, hats, glasses), or null on procedural bodies.</summary>
        public static Transform Head(GameObject go)
        {
            var anim = go.GetComponentInChildren<Animator>();
            return anim && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
        }
    }
}
