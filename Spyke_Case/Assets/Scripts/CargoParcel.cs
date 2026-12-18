using UnityEngine;
using System.Collections.Generic;

// Visuals only. The root remains responsible for movement, color and boarding.
internal static class CargoParcel
{
    static Mesh box, band;

    public static void Attach(Transform root, float spacing)
    {
        var white = FactoryArt.Livery(HyperCasualColor.White) ?? Resources.Load<Material>("Materials/White");
        if (!white || root.GetComponent<Renderer>() || spacing <= 0) return;
        if (!box) box = Build(.045f, "Cargo shell");
        if (!band) band = Ribbon();

        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            if (r is MeshRenderer || r is SkinnedMeshRenderer) r.enabled = false;

        // SetColor and the shuffle animation both target the first renderer.
        var body = Part(root, box, white);
        body.SetAsFirstSibling();
        var scale = root.lossyScale;
        float size = spacing * .478f;
        body.localScale = new Vector3(size / Mathf.Max(.001f, Mathf.Abs(scale.x)),
            size / Mathf.Max(.001f, Mathf.Abs(scale.y)), size / Mathf.Max(.001f, Mathf.Abs(scale.z)));
        body.localPosition = Vector3.up * (.5f * body.localScale.y);
        var tape = Part(body, band, white);
        FactoryContact.Add(body,new Vector3(.07f,-.485f,-.064f),1.63f,1.61f);
        body.gameObject.AddComponent<CargoGlide>().Setup(body.Find("Contact"));
        tape.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Mesh Ribbon()
    {
        var m=new FactoryMesh();
        Color satin=FactoryMesh.Hex(0xffe4a0);
        m.Box(0,.506f,0,.148f,.012f,.986f,satin);
        m.Box(0,.514f,0,.986f,.012f,.148f,satin);
        foreach(int s in new[]{-1,1}){
            m.Box(0,0,s*.503f,.148f,1.006f,.013f,satin);
            m.Box(s*.503f,0,0,.013f,1.015f,.148f,satin);
        }
        m.Bow();
        return m.Finish("Gift ribbon");
    }
    static Transform Part(Transform parent, Mesh mesh, Material material)
    {
        var t = new GameObject(mesh.name).transform;
        t.SetParent(parent, false);
        t.gameObject.layer = parent.gameObject.layer;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return t;
    }

    // Project a subdivided cube onto a smaller cube with a narrow rounded bevel.
    static Mesh Build(float radius, string label)
    {
        float h = .5f - radius;
        float[] grid = { -.5f, -h, h, .5f };
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        foreach (var n in new[] { Vector3.up, Vector3.down, Vector3.right,
                                    Vector3.left, Vector3.forward, Vector3.back })
        {
            var u = n.y == 0 ? Vector3.up : Vector3.right;
            var v = Vector3.Cross(n, u);
            for (int y = 0; y < 4; ++y)
            for (int x = 0; x < 4; ++x)
            {
                var p = .5f*n + grid[x]*u + grid[y]*v;
                var q = new Vector3(Mathf.Clamp(p.x,-h,h), Mathf.Clamp(p.y,-h,h), Mathf.Clamp(p.z,-h,h));
                var normal = (p-q).normalized;
                int i = vertices.Count;
                vertices.Add(q + normal*radius);
                normals.Add(normal);
                uv.Add(new Vector2(grid[x]+.5f,grid[y]+.5f));
                if (x > 0 && y > 0)
                    indices.AddRange(new[] { i-5,i-4,i, i-5,i,i-1 });
            }
        }
        var mesh = new Mesh { name = label };
        mesh.SetVertices(vertices);
        // Alpha zero selects the shared paint tint on the factory shader.
        mesh.SetColors(System.Array.ConvertAll(vertices.ToArray(), _ => new Color(1,1,1,0)));
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateTangents();
        return mesh;
    }
}
