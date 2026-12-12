using UnityEngine;
namespace SkyVanguard
{
    public sealed class FlightMeshLifetime : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy(){if(mesh) Destroy(mesh);}
    }
}
