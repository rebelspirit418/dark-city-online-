using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DarkCity.EditorTools
{
    /// <summary>
    /// Original CC0 car models (zuujis-cc0/free-game-assets-cars), converted to one OBJ per part and material.
    /// Builds the visual body and per-wheel meshes under a car root and maps each source material
    /// (paint, glass, trim, chrome, lights, tyre, rim) onto the project's URP materials.
    /// </summary>
    public static class CarModels
    {
        const string Root = "Assets/ThirdParty/ZuujisCars/";

        [System.Serializable] class Vec { public float x, y, z; }
        [System.Serializable] class Meta { public Vec[] wheels; public string[] parts; }

        public class Result
        {
            public Vector3[] wheelPositions;   // fl, fr, rl, rr in car space
            public Bounds bounds;              // painted body bounds for the collider
            public Transform[] wheelVisualParents = new Transform[4];
        }

        public static bool Exists(string id) => File.Exists(Root + id + "/meta.json");

        /// <summary>Material lookup by source material name (paint, glass, trim, ...).</summary>
        public static Result Build(string id, Transform car, Dictionary<string, Material> mats)
        {
            if (!Exists(id)) return null;
            var meta = JsonUtility.FromJson<Meta>(File.ReadAllText(Root + id + "/meta.json"));
            var res = new Result { wheelPositions = meta.wheels.Select(w => new Vector3(w.x, w.y, w.z)).ToArray() };

            var bodyRoot = new GameObject("Body").transform;
            bodyRoot.SetParent(car, false);
            bool haveBounds = false;
            foreach (var part in meta.parts.Where(p => p.StartsWith("body_")))
            {
                var mesh = LoadMesh(Root + id + "/" + part);
                if (!mesh) continue;
                string mat = MatName(part);
                var go = MakeRenderer(bodyRoot, "Body_" + mat, mesh, Pick(mats, mat));
                if (mat == "paint")
                {
                    if (!haveBounds) { res.bounds = mesh.bounds; haveBounds = true; }
                    else res.bounds.Encapsulate(mesh.bounds);
                }
            }
            if (!haveBounds) res.bounds = new Bounds(new Vector3(0, 0.6f, 0), new Vector3(1.9f, 1.2f, 4.4f));

            // Wheel visuals: left wheels use the left mesh, right wheels the mirrored right mesh.
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject($"WheelVisual_{i}").transform;
                pivot.SetParent(car, false);
                pivot.localPosition = res.wheelPositions[i];
                string side = (i % 2 == 0) ? "wheelL_" : "wheelR_";
                foreach (var part in meta.parts.Where(p => p.StartsWith(side)))
                {
                    var mesh = LoadMesh(Root + id + "/" + part);
                    if (mesh) MakeRenderer(pivot, "Wheel_" + MatName(part), mesh, Pick(mats, MatName(part)));
                }
                res.wheelVisualParents[i] = pivot;
            }
            return res;
        }

        static string MatName(string file) => Path.GetFileNameWithoutExtension(file).Split('_').Last();

        static Material Pick(Dictionary<string, Material> mats, string name)
        {
            if (mats.TryGetValue(name, out var m)) return m;
            return mats.TryGetValue("trim", out var t) ? t : null;
        }

        static GameObject MakeRenderer(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Mesh LoadMesh(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp && (imp.globalScale != 1f || imp.materialImportMode != ModelImporterMaterialImportMode.None))
            {
                imp.globalScale = 1f;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
        }
    }
}
