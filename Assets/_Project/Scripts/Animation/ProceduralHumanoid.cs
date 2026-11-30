using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>
    /// Builds a jointed humanoid (pelvis, torso, head, two-segment arms and legs) from primitives at runtime,
    /// replacing the capsule placeholder. Clothes use the object's own material; skin and shoes get their own.
    /// Proportions assume a CharacterController/capsule of height ~1.9 centered on the transform.
    /// </summary>
    public class ProceduralHumanoid : MonoBehaviour
    {
        public Color skinColor = new Color(0.72f, 0.55f, 0.45f);
        public Color pantsColor = new Color(0.06f, 0.06f, 0.07f);
        public float scale = 1f;
        public bool hideOriginalRenderer = true;

        public Transform Pelvis, Torso, Head, ShoulderL, ShoulderR, ElbowL, ElbowR, HipL, HipR, KneeL, KneeR;
        public Renderer[] ClothRenderers { get; private set; }
        public bool Built { get; private set; }

        static Material _shoe;
        Material _pants, _skin;

        void Start() => Build();   // Start, so colors set right after AddComponent are respected

        public void Build()
        {
            if (Built) return;
            Built = true;
            var own = GetComponent<Renderer>();
            Material cloth = own ? own.sharedMaterial : null;
            if (own && hideOriginalRenderer) own.enabled = false;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _skin = MakeMat(shader, skinColor, 0.35f);
            if (!_shoe) _shoe = MakeMat(shader, new Color(0.03f, 0.03f, 0.03f), 0.6f);
            _pants = MakeMat(shader, pantsColor, 0.25f);
            if (!cloth) cloth = MakeMat(shader, new Color(0.15f, 0.15f, 0.17f), 0.3f);

            float s = scale;
            var rig = new GameObject("Rig").transform;
            rig.SetParent(transform, false);
            rig.localPosition = new Vector3(0f, -0.95f * s, 0f);   // feet at capsule bottom

            Pelvis = Joint("Pelvis", rig, new Vector3(0f, 0.95f * s, 0f));
            Part(Pelvis, new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.18f, 0.2f) * s, _pants, PrimitiveType.Cube);
            Torso = Joint("Torso", Pelvis, new Vector3(0f, 0.08f * s, 0f));
            var chest = Part(Torso, new Vector3(0f, 0.27f * s, 0f), new Vector3(0.42f, 0.5f, 0.24f) * s, cloth, PrimitiveType.Cube);
            Head = Joint("Neck", Torso, new Vector3(0f, 0.55f * s, 0f));
            Part(Head, new Vector3(0f, 0.04f * s, 0f), new Vector3(0.07f, 0.06f, 0.07f) * s, _skin, PrimitiveType.Cylinder);
            Part(Head, new Vector3(0f, 0.17f * s, 0.01f), new Vector3(0.21f, 0.25f, 0.23f) * s, _skin, PrimitiveType.Sphere);

            var armRends = new System.Collections.Generic.List<Renderer> { chest };
            ShoulderL = Arm("L", -1f, cloth, armRends, out ElbowL);
            ShoulderR = Arm("R", 1f, cloth, armRends, out ElbowR);
            HipL = Leg("L", -1f, out KneeL);
            HipR = Leg("R", 1f, out KneeR);
            ClothRenderers = armRends.ToArray();
        }

        Transform Arm(string side, float sign, Material cloth, System.Collections.Generic.List<Renderer> rends, out Transform elbow)
        {
            float s = scale;
            var shoulder = Joint("Shoulder" + side, Torso, new Vector3(0.26f * sign * s, 0.48f * s, 0f));
            rends.Add(Part(shoulder, new Vector3(0f, -0.15f * s, 0f), new Vector3(0.12f, 0.16f, 0.12f) * s, cloth, PrimitiveType.Capsule));
            elbow = Joint("Elbow" + side, shoulder, new Vector3(0f, -0.3f * s, 0f));
            rends.Add(Part(elbow, new Vector3(0f, -0.13f * s, 0f), new Vector3(0.1f, 0.14f, 0.1f) * s, cloth, PrimitiveType.Capsule));
            Part(elbow, new Vector3(0f, -0.3f * s, 0f), new Vector3(0.09f, 0.1f, 0.09f) * s, _skin, PrimitiveType.Sphere);
            return shoulder;
        }

        Transform Leg(string side, float sign, out Transform knee)
        {
            float s = scale;
            var hip = Joint("Hip" + side, Pelvis, new Vector3(0.11f * sign * s, -0.06f * s, 0f));
            Part(hip, new Vector3(0f, -0.21f * s, 0f), new Vector3(0.15f, 0.22f, 0.15f) * s, _pants, PrimitiveType.Capsule);
            knee = Joint("Knee" + side, hip, new Vector3(0f, -0.43f * s, 0f));
            Part(knee, new Vector3(0f, -0.2f * s, 0f), new Vector3(0.12f, 0.2f, 0.12f) * s, _pants, PrimitiveType.Capsule);
            Part(knee, new Vector3(0f, -0.42f * s, 0.05f), new Vector3(0.12f, 0.08f, 0.26f) * s, _shoe, PrimitiveType.Cube);
            return hip;
        }

        static Transform Joint(string name, Transform parent, Vector3 localPos)
        {
            var j = new GameObject(name).transform;
            j.SetParent(parent, false);
            j.localPosition = localPos;
            return j;
        }

        static Renderer Part(Transform parent, Vector3 localPos, Vector3 size, Material mat, PrimitiveType type)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.name = "Mesh";
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = size;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        static Material MakeMat(Shader sh, Color c, float smooth)
        {
            var m = new Material(sh);
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smooth);
            return m;
        }
    }
}
