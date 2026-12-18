using UnityEngine;
public sealed class FactoryGateAsset : MonoBehaviour
{
    internal Mesh owned;
    void OnDestroy(){if(owned)Destroy(owned);}
}
