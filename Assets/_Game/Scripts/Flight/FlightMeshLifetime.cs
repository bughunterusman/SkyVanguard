using UnityEngine;

namespace SkyVanguard
{
    public sealed class FlightMeshLifetime : MonoBehaviour
    {
        public Mesh mesh;
        public Texture2D map, secondaryMap;
        public Material material;

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (map != null) Destroy(map);
            if (secondaryMap != null) Destroy(secondaryMap);
            if (material != null) Destroy(material);
        }
    }
}
