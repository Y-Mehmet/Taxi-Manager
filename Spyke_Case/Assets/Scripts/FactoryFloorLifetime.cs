using UnityEngine;

// The floor is generated per scene. Vehicles reuse the same mesh between levels.
public sealed class FactoryFloorLifetime : MonoBehaviour
{
    void OnDestroy()
    {
        if (Application.isPlaying && TryGetComponent<MeshFilter>(out var filter))
            Destroy(filter.sharedMesh);
    }
}
