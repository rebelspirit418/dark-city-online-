using System.IO;
using DarkCity.World;
using UnityEditor;
using UnityEngine;

namespace DarkCity.EditorTools
{
    /// <summary>
    /// The Lantern District: an original East-Asian quarter north of downtown. Gate arch, shop-houses with
    /// swept roofs and vertical neon signs, lantern strings over the street, market stalls, a five-tier pagoda.
    /// Also builds three in-scene interiors (noodle bar, tea house, apartment lobby) reached through doors.
    /// </summary>
    public static class LanternDistrict
    {
        const float Z0 = 150f, Z1 = 330f, StreetHalf = 7f;
        static System.Random _rng;
        static Transform _root;
        static Material _red, _gold, _roof, _wood, _paper, _stone, _dark, _floor;
        static Material[] _neon, _walls;

        public static void Build(Material[] scannedFacades)
        {
            _rng = new System.Random(808);
            _root = new GameObject("Lantern District").transform;
            _red = Mat("LD_Red", new Color(0.55f, 0.04f, 0.04f), 0.2f, 0.55f);
            _gold = Mat("LD_Gold", new Color(0.8f, 0.6f, 0.2f), 0.9f, 0.7f);
            _roof = Mat("LD_RoofTile", new Color(0.06f, 0.12f, 0.1f), 0.1f, 0.6f);
            _wood = Mat("LD_Wood", new Color(0.18f, 0.08f, 0.05f), 0f, 0.4f);
            _paper = Mat("LD_Lantern", new Color(1f, 0.25f, 0.12f), 0f, 0.5f, new Color(1f, 0.22f, 0.08f) * 4f);
            _stone = Mat("LD_Stone", new Color(0.12f, 0.12f, 0.13f), 0f, 0.7f);
            _dark = Mat("LD_Dark", new Color(0.03f, 0.03f, 0.035f), 0.1f, 0.5f);
            _floor = Mat("LD_Floor", new Color(0.2f, 0.12f, 0.08f), 0f, 0.65f);
            _neon = new[]
            {
                Mat("LD_NeonRed", new Color(1f, 0.1f, 0.15f), 0f, 0.5f, new Color(1f, 0.1f, 0.15f) * 6f),
                Mat("LD_NeonGold", new Color(1f, 0.7f, 0.2f), 0f, 0.5f, new Color(1f, 0.65f, 0.15f) * 5f),
                Mat("LD_NeonJade", new Color(0.2f, 1f, 0.6f), 0f, 0.5f, new Color(0.15f, 1f, 0.5f) * 5f),
                Mat("LD_NeonPink", new Color(1f, 0.3f, 0.7f), 0f, 0.5f, new Color(1f, 0.25f, 0.65f) * 5f),
            };
            _walls = scannedFacades != null && scannedFacades.Length > 0 ? scannedFacades
                : new[] { Mat("LD_Plaster", new Color(0.25f, 0.2f, 0.17f), 0f, 0.4f) };

            // Ground: wet stone street over the district footprint.
            Box("District Ground", new Vector3(0f, -0.07f, (Z0 + Z1) / 2f), new Vector3(220f, 0.1f, Z1 - Z0 + 20f), _stone);

            Gate(new Vector3(0f, 0f, Z0 + 4f));
            // Shop-houses on both sides of the main street, broken by two cross alleys.
            foreach (float side in new[] { -1f, 1f })
                for (float z = Z0 + 14f; z < Z1 - 40f; )
                {
                    float w = 8f + (float)_rng.NextDouble() * 5f;
                    if (Mathf.Abs(z - 210f) < 6f || Mathf.Abs(z - 265f) < 6f) { z += 12f; continue; }   // alleys
                    ShopHouse(new Vector3(side * (StreetHalf + 6f), 0f, z + w / 2f), w, side);
                    z += w + 0.4f;
                }
            for (float z = Z0 + 20f; z < Z1 - 40f; z += 11f) LanternString(z);
            for (int i = 0; i < 6; i++)
                Stall(new Vector3((i % 2 == 0 ? -1f : 1f) * (StreetHalf - 1.6f), 0f, Z0 + 30f + i * 22f));
            Pagoda(new Vector3(0f, 0f, Z1 - 18f));
            // Street from downtown to the gate.
            Box("Gate Road", new Vector3(0f, -0.04f, Z0 - 10f), new Vector3(StreetHalf * 2f, 0.1f, 40f), _stone);
        }

        /// <summary>Pedestrian spawn area inside the district.</summary>
        public static Vector3 RandomStreetPoint(System.Random rng) =>
            new Vector3((float)(rng.NextDouble() * 2 - 1) * (StreetHalf - 2f), 1.1f, Z0 + 15f + (float)rng.NextDouble() * (Z1 - Z0 - 60f));

        // ---------- pieces ----------

        static void Gate(Vector3 p)
        {
            var g = Group("Gate", p);
            foreach (float x in new[] { -StreetHalf - 1f, StreetHalf + 1f, -3.2f, 3.2f })
            {
                bool outer = Mathf.Abs(x) > 4f;
                Box("Pillar", new Vector3(x, (outer ? 7f : 5.5f) / 2f, 0f), new Vector3(0.9f, outer ? 7f : 5.5f, 0.9f), _red, g);
            }
            Box("Beam", new Vector3(0f, 7.6f, 0f), new Vector3(StreetHalf * 2f + 5f, 0.6f, 1.2f), _red, g);
            Box("Beam Gold", new Vector3(0f, 6.9f, 0f), new Vector3(StreetHalf * 2f + 3f, 0.35f, 1.0f), _gold, g);
            Box("Name Board", new Vector3(0f, 6.2f, -0.55f), new Vector3(4f, 1.1f, 0.15f), _neon[1], g);
            SweptRoof(g, new Vector3(0f, 8f, 0f), StreetHalf * 2f + 7f, 3f, 1.3f);
            Light(g, new Vector3(0f, 5.8f, -1.5f), new Color(1f, 0.4f, 0.15f), 12f, 4f);
        }

        static void ShopHouse(Vector3 p, float width, float side)
        {
            var g = Group("Shop House", p);
            float floors = 2 + _rng.Next(4);
            float h = floors * 3.4f;
            float depth = 10f;
            var wall = Box("Building", new Vector3(0f, h / 2f, 0f), new Vector3(10f, h, width), _walls[_rng.Next(_walls.Length)], g);
            var tiling = wall.AddComponent<FacadeTiling>();
            tiling.bayWidth = 10f; tiling.floorHeight = 10f; tiling.windowsPerTexture = 1; tiling.wholeTiles = true;
            float front = -side * depth / 2f;   // street-facing x (local)
            // Ground-floor shop front: dark glass and a lit counter.
            Box("Shop Front", new Vector3(front - side * 0.05f, 1.5f, 0f), new Vector3(0.1f, 2.6f, width - 1.2f), _dark, g);
            Box("Shop Glow", new Vector3(front - side * 0.08f, 0.6f, 0f), new Vector3(0.05f, 0.25f, width - 1.6f), _neon[0], g);
            // Awning and a floor ledge.
            var awning = Box("Awning", new Vector3(front - side * 1.1f, 3.0f, 0f), new Vector3(2.4f, 0.08f, width - 0.6f), _red, g);
            awning.transform.localRotation = Quaternion.Euler(0f, 0f, side * 14f);
            for (int f = 1; f < floors; f++)
                Box("Ledge", new Vector3(front - side * 0.3f, f * 3.4f, 0f), new Vector3(0.6f, 0.15f, width), _wood, g);
            // Swept roof cap.
            SweptRoof(g, new Vector3(0f, h, 0f), width + 1.5f, depth + 1.5f, 1.2f, true);
            // Vertical neon sign hanging off the facade.
            var neon = _neon[_rng.Next(_neon.Length)];
            float sh = Mathf.Min(h - 4f, 4f + (float)_rng.NextDouble() * 4f);
            if (sh > 2f)
            {
                Box("Neon Sign", new Vector3(front - side * 0.9f, 4f + sh / 2f, width * 0.3f), new Vector3(1.4f, sh, 0.18f), neon, g);
                Light(g, new Vector3(front - side * 2f, 4f + sh / 2f, width * 0.3f), neon.GetColor("_BaseColor"), 10f, 2.5f);
            }
        }

        // A pitched roof whose eaves sweep up at the edges (two slopes plus upturned corner tips).
        static void SweptRoof(Transform g, Vector3 at, float length, float depth, float rise, bool alongZ = false)
        {
            var r = new GameObject("Swept Roof").transform;
            r.SetParent(g, false);
            r.localPosition = at;
            if (alongZ) r.localRotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                var slope = Box("Roof Slope", new Vector3(0f, rise / 2f, s * depth / 4f), new Vector3(length, 0.25f, depth / 2f + 0.5f), _roof, r);
                slope.transform.localRotation = Quaternion.Euler(s * -Mathf.Atan2(rise, depth / 2f) * Mathf.Rad2Deg, 0f, 0f);
                var eave = Box("Eave", new Vector3(0f, 0.05f, s * (depth / 2f + 0.3f)), new Vector3(length + 0.6f, 0.18f, 0.7f), _roof, r);
                eave.transform.localRotation = Quaternion.Euler(s * 12f, 0f, 0f);
                foreach (float e in new[] { -1f, 1f })
                {
                    var tip = Box("Eave Tip", new Vector3(e * (length / 2f + 0.3f), 0.35f, s * (depth / 2f + 0.5f)), new Vector3(0.9f, 0.18f, 0.4f), _gold, r);
                    tip.transform.localRotation = Quaternion.Euler(0f, 0f, e * -30f);
                }
            }
            Box("Ridge", new Vector3(0f, rise + 0.1f, 0f), new Vector3(length + 0.4f, 0.3f, 0.35f), _roof, r);
        }

        static void LanternString(float z)
        {
            var g = Group("Lantern String", new Vector3(0f, 0f, z));
            float span = (StreetHalf + 1.5f) * 2f;
            int count = 7;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float x = Mathf.Lerp(-span / 2f, span / 2f, t);
                float y = 7.2f - Mathf.Sin(t * Mathf.PI) * 1.1f;   // sagging cable
                var l = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                l.name = "Lantern";
                Object.DestroyImmediate(l.GetComponent<Collider>());
                l.transform.SetParent(g, false);
                l.transform.localPosition = new Vector3(x, y, 0f);
                l.transform.localScale = new Vector3(0.55f, 0.7f, 0.55f);
                l.GetComponent<Renderer>().sharedMaterial = _paper;
            }
            Light(g, new Vector3(0f, 6.2f, 0f), new Color(1f, 0.35f, 0.15f), 11f, 2.2f);
        }

        static void Stall(Vector3 p)
        {
            var g = Group("Market Stall", p);
            Box("Table", new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.9f, 2.6f), _wood, g);
            foreach (float x in new[] { -0.65f, 0.65f })
                foreach (float z in new[] { -1.25f, 1.25f })
                    Box("Post", new Vector3(x, 1.2f, z), new Vector3(0.08f, 2.4f, 0.08f), _wood, g);
            var canopy = Box("Canopy", new Vector3(0f, 2.45f, 0f), new Vector3(1.8f, 0.06f, 3f), _neon[0], g);
            canopy.transform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            for (int i = 0; i < 4; i++)
                Box("Goods", new Vector3(((float)_rng.NextDouble() - 0.5f) * 0.9f, 1.0f, -0.9f + i * 0.6f), Vector3.one * 0.3f, i % 2 == 0 ? _gold : _red, g);
        }

        static void Pagoda(Vector3 p)
        {
            var g = Group("Pagoda", p);
            Box("Plinth", new Vector3(0f, 0.6f, 0f), new Vector3(16f, 1.2f, 16f), _stone, g);
            float y = 1.2f, size = 11f;
            for (int tier = 0; tier < 5; tier++)
            {
                float h = tier == 0 ? 5f : 3.6f;
                Box("Tier", new Vector3(0f, y + h / 2f, 0f), new Vector3(size, h, size), _red, g);
                Box("Tier Band", new Vector3(0f, y + h - 0.3f, 0f), new Vector3(size + 0.1f, 0.25f, size + 0.1f), _gold, g);
                SweptRoof(g, new Vector3(0f, y + h, 0f), size + 3f, size + 3f, 1.4f);
                for (int c = 0; c < 4; c++)
                {
                    var corner = Quaternion.Euler(0f, 45f + c * 90f, 0f) * Vector3.forward * (size * 0.75f);
                    var l = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.DestroyImmediate(l.GetComponent<Collider>());
                    l.name = "Pagoda Lantern";
                    l.transform.SetParent(g, false);
                    l.transform.localPosition = new Vector3(corner.x, y + h - 0.6f, corner.z);
                    l.transform.localScale = Vector3.one * 0.5f;
                    l.GetComponent<Renderer>().sharedMaterial = _paper;
                }
                y += h + 1.4f;
                size *= 0.8f;
            }
            Box("Spire", new Vector3(0f, y + 2.5f, 0f), new Vector3(0.4f, 5f, 0.4f), _gold, g);
            Light(g, new Vector3(0f, 4f, -9f), new Color(1f, 0.3f, 0.1f), 20f, 5f);
        }

        // ---------- interiors: rooms built far below the street, joined by same-scene doors ----------

        /// <summary>Builds an interior and its street door. Returns the room root.</summary>
        public static Transform Interior(string id, string title, Vector3 streetDoor, float streetYaw, Vector3 roomOrigin, string kind)
        {
            var room = new GameObject("Interior - " + title).transform;
            room.position = roomOrigin;
            float w = 14f, d = 18f, h = 4.2f;
            Box("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(w, 0.2f, d), _floor, room);
            Box("Ceiling", new Vector3(0f, h + 0.1f, 0f), new Vector3(w, 0.2f, d), _dark, room);
            Box("Wall N", new Vector3(0f, h / 2f, d / 2f), new Vector3(w, h, 0.3f), _wood, room);
            Box("Wall S", new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, 0.3f), _wood, room);
            Box("Wall E", new Vector3(w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), _wood, room);
            Box("Wall W", new Vector3(-w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), _wood, room);

            switch (kind)
            {
                case "noodle":
                    Box("Counter", new Vector3(0f, 0.55f, 5f), new Vector3(9f, 1.1f, 1.2f), _wood, room);
                    Box("Counter Glow", new Vector3(0f, 1.12f, 4.35f), new Vector3(9f, 0.05f, 0.1f), _neon[1], room);
                    for (int i = -3; i <= 3; i++) Box("Stool", new Vector3(i * 1.25f, 0.4f, 3.6f), new Vector3(0.45f, 0.8f, 0.45f), _red, room);
                    Box("Menu Board", new Vector3(0f, 2.8f, 8.8f), new Vector3(6f, 1.2f, 0.1f), _neon[0], room);
                    for (int i = 0; i < 4; i++) Box("Steam Pot", new Vector3(-3f + i * 2f, 1.35f, 6.6f), new Vector3(0.7f, 0.5f, 0.7f), _gold, room);
                    break;
                case "tea":
                    for (int i = 0; i < 4; i++)
                    {
                        var t = new Vector3(i % 2 == 0 ? -3.5f : 3.5f, 0f, i < 2 ? 3f : -3f);
                        Box("Low Table", t + new Vector3(0f, 0.35f, 0f), new Vector3(1.8f, 0.1f, 1.2f), _wood, room);
                        Box("Cushion", t + new Vector3(0f, 0.08f, 1.1f), new Vector3(0.9f, 0.16f, 0.7f), _red, room);
                        Box("Cushion", t + new Vector3(0f, 0.08f, -1.1f), new Vector3(0.9f, 0.16f, 0.7f), _red, room);
                    }
                    Box("Screen", new Vector3(0f, 1.8f, 8.7f), new Vector3(8f, 3.2f, 0.1f), Mat("LD_Paper", new Color(0.9f, 0.85f, 0.7f), 0f, 0.3f, new Color(0.6f, 0.5f, 0.3f)), room);
                    break;
                default:   // apartment lobby
                    Box("Desk", new Vector3(0f, 0.55f, 4f), new Vector3(4f, 1.1f, 1f), _stone, room);
                    Box("Elevator", new Vector3(-4f, 1.4f, 8.8f), new Vector3(1.6f, 2.8f, 0.2f), _gold, room);
                    Box("Elevator", new Vector3(4f, 1.4f, 8.8f), new Vector3(1.6f, 2.8f, 0.2f), _gold, room);
                    Box("Mail Boxes", new Vector3(6.8f, 1.4f, 0f), new Vector3(0.3f, 1.6f, 5f), _dark, room);
                    Box("Flicker Strip", new Vector3(0f, 4.05f, 0f), new Vector3(0.2f, 0.05f, 12f), _neon[2], room);
                    break;
            }
            Light(room, new Vector3(0f, 3.6f, 3f), kind == "lobby" ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.6f, 0.3f), 14f, 3f);
            Light(room, new Vector3(0f, 3.6f, -4f), new Color(1f, 0.7f, 0.45f), 12f, 2f);

            // Spawn points and doors.
            var inside = new GameObject("Inside Spawn").transform;
            inside.SetParent(room, false);
            inside.localPosition = new Vector3(0f, 1.1f, -6.5f);
            var outside = new GameObject($"Outside Spawn - {id}").transform;
            // streetYaw faces out of the building toward the street.
            outside.position = streetDoor + Quaternion.Euler(0f, streetYaw, 0f) * Vector3.forward * 2.2f + Vector3.up * 1.1f;
            outside.rotation = Quaternion.Euler(0f, streetYaw, 0f);

            var street = Door($"Door - {title}", streetDoor + Vector3.up * 1.2f, streetYaw, inside, "Enter " + title, null);
            Box("Door Frame", streetDoor + Vector3.up * 1.3f, new Vector3(1.8f, 2.6f, 0.2f), _neon[1], null).transform.rotation = Quaternion.Euler(0f, streetYaw, 0f);
            Door("Exit", room.position + new Vector3(0f, 1.2f, -8.6f), 0f, outside, "Leave", room);
            street.transform.SetParent(_root ? _root : null, true);
            return room;
        }

        static GameObject Door(string name, Vector3 pos, float yaw, Transform target, string prompt, Transform parent)
        {
            var go = new GameObject(name);
            if (parent) go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.4f, 2.6f, 2.4f);
            var door = go.AddComponent<BuildingDoor>();
            door.target = target;
            door.prompt = prompt;
            return go;
        }

        // ---------- helpers ----------

        static Transform Group(string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_root, false);
            t.localPosition = pos;
            return t;
        }

        static GameObject Box(string name, Vector3 localPos, Vector3 size, Material mat, Transform parent = null)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.SetParent(parent ? parent : _root, false);
            b.transform.localPosition = localPos;
            b.transform.localScale = size;
            if (mat) b.GetComponent<Renderer>().sharedMaterial = mat;
            b.isStatic = true;
            return b;
        }

        static void Light(Transform parent, Vector3 localPos, Color c, float range, float intensity)
        {
            var l = new GameObject("Light").AddComponent<UnityEngine.Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = localPos;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        static Material Mat(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            Directory.CreateDirectory("Assets/_Project/Art/Materials");
            string path = $"Assets/_Project/Art/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) AssetDatabase.DeleteAsset(path);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
