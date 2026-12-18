using UnityEngine;

// One shared, instanced quad. Its footprint follows each truck or parcel, including scale tweens.
internal static class FactoryContact
{
    static Material ink;
    static Mesh quad;
    public static void Add(Transform parent, Vector3 offset, float width, float depth)
    {
        if (!ink) {
            var shader=Resources.Load<Shader>("FactoryContact");
            if(!shader || !shader.isSupported) return;
            ink=new Material(shader){enableInstancing=true};
        }
        if (!quad) {
            quad=new Mesh{name="Contact"};
            quad.vertices=new Vector3[]{new(-.5f,0,-.5f),new(-.5f,0,.5f),new(.5f,0,.5f),new(.5f,0,-.5f)};
            quad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            quad.triangles=new[]{0,1,2,0,2,3};
            quad.UploadMeshData(true);
        }
        var t=new GameObject("Contact").transform;
        t.gameObject.layer=parent.gameObject.layer;
        t.SetParent(parent,false);
        t.localPosition=offset;
        t.localScale=new Vector3(width,1,depth);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=quad;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.sharedMaterial=ink;
    }
}
