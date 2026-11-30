using UnityEngine;

namespace DarkCity.World
{
    /// <summary>Tiles the procedural window texture to real floor/bay size for this building at runtime.</summary>
    [RequireComponent(typeof(Renderer))]
    public class FacadeTiling : MonoBehaviour
    {
        public float bayWidth = 4f;
        public float floorHeight = 3.5f;
        public int windowsPerTexture = 8;
        public bool wholeTiles;   // scanned facades: integer tiling, no random offset


        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        void Awake()
        {
            var r = GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            Vector3 sc = transform.lossyScale;
            r.GetPropertyBlock(mpb);
            float tx = Mathf.Max(1f, sc.x / (bayWidth * windowsPerTexture));
            float ty = Mathf.Max(1f, sc.y / (floorHeight * windowsPerTexture));
            if (wholeTiles) mpb.SetVector(BaseMapSt, new Vector4(Mathf.Round(tx), Mathf.Round(ty), 0f, 0f));
            else mpb.SetVector(BaseMapSt, new Vector4(tx, ty, Random.value, Random.value));
            r.SetPropertyBlock(mpb);
        }
    }
}
