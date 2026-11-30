using System.IO;
using UnityEditor;
using UnityEngine;

namespace DarkCity.EditorTools
{
    /// <summary>
    /// Loads the CC0 photo-scanned textures (ambientCG) and night HDRIs (Poly Haven) from Assets/ThirdParty
    /// and turns them into URP materials. Every method returns null when the files are missing,
    /// so the build falls back to the procedural greybox materials.
    /// </summary>
    public static class RealAssets
    {
        const string AcgRoot = "Assets/ThirdParty/AmbientCG/";
        const string HdriRoot = "Assets/ThirdParty/PolyHaven/";
        const string MatDir = "Assets/_Project/Art/Materials/";

        /// <summary>URP Lit material from ambientCG maps: Color, NormalGL and optional Emission (lit windows).</summary>
        public static Material Pbr(string id, float smoothness, float emissionBoost = 0f, float normalStrength = 1f)
        {
            string dir = AcgRoot + id + "/";
            var color = LoadTex(dir + id + "_Color.jpg", false);
            if (!color) return null;
            var normal = LoadTex(dir + id + "_NormalGL.jpg", true);
            var emission = emissionBoost > 0f ? LoadTex(dir + id + "_Emission.jpg", false) : null;

            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = id };
            m.SetTexture("_BaseMap", color);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            if (normal)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalStrength);
                m.EnableKeyword("_NORMALMAP");
            }
            if (emission)
            {
                m.SetTexture("_EmissionMap", emission);
                m.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.65f) * emissionBoost);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return Save(m, MatDir + "Scan_" + id + ".mat");
        }

        /// <summary>Panoramic skybox from a Poly Haven .hdr; it also feeds reflections on wet asphalt and car paint.</summary>
        public static Material Sky(string hdrName, float exposure, float rotation = 0f)
        {
            string path = HdriRoot + hdrName + ".hdr";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tex) return null;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp && (imp.wrapModeU != TextureWrapMode.Repeat || imp.mipmapEnabled))
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var shader = Shader.Find("Skybox/Panoramic");
            if (!shader) return null;
            var m = new Material(shader) { name = "Sky_" + hdrName };
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_Rotation", rotation);
            m.SetFloat("_Mapping", 1f);       // latitude-longitude
            m.SetFloat("_ImageType", 0f);     // 360 degrees
            return Save(m, MatDir + "Sky_" + hdrName + ".mat");
        }

        static Texture2D LoadTex(string path, bool isNormal)
        {
            if (!File.Exists(path)) return null;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp)
            {
                bool dirty = false;
                var type = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != type) { imp.textureType = type; dirty = true; }
                if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; dirty = true; }
                if (imp.anisoLevel != 8) { imp.anisoLevel = 8; dirty = true; }  // sharp roads at grazing angles
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Save(Material m, string path)
        {
            Directory.CreateDirectory(MatDir);
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
