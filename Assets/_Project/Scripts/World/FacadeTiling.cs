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

        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        void Awake()
        {
            var r = GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            Vector3 sc = transform.lossyScale;
            r.GetPropertyBlock(mpb);
            mpb.SetVector(BaseMapSt, new Vector4(
                Mathf.Max(1f, sc.x / (bayWidth * windowsPerTexture)),
                Mathf.Max(1f, sc.y / (floorHeight * windowsPerTexture)),
                Random.value, Random.value));
            r.SetPropertyBlock(mpb);
        }
    }
}
