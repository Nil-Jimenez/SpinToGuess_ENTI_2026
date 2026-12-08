using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class WheelTileMesh : MonoBehaviour
{
    [SerializeField] private int slotCount = 24;
    [SerializeField] private float innerRadius = 0.15f;
    [SerializeField] private float outerRadius = 1f;
    [SerializeField] private float thickness = 0.05f;

    [Header("Forma")]
    [SerializeField, Min(0.1f)] private float sizeInSlots = 1f;
    [SerializeField] private float gapDegrees = 0.8f;
    [SerializeField, Range(2, 24)] private int arcSegments = 6;

#if UNITY_EDITOR
    private void OnValidate()
    {
        slotCount = Mathf.Max(1, slotCount);
        innerRadius = Mathf.Clamp(innerRadius, 0f, outerRadius - 0.01f);

        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null)
            {
                Rebuild();
            }
        };
    }
#endif
    private void Awake()
    {
        Rebuild();
    }

    [ContextMenu("Rebuild")]
    public void Rebuild()
    {
        float slotAngle = 360f / slotCount;
        float width = slotAngle * sizeInSlots - gapDegrees;
        float half = Mathf.Max(0.1f, width) * 0.5f;

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        Vector3[] inT = new Vector3[arcSegments + 1];
        Vector3[] outT = new Vector3[arcSegments + 1];
        Vector3[] inB = new Vector3[arcSegments + 1];
        Vector3[] outB = new Vector3[arcSegments + 1];

        for (int i = 0; i <= arcSegments; i++)
        {
            float a = Mathf.Lerp(-half, half, (float)i / arcSegments) * Mathf.Deg2Rad;
            float s = Mathf.Sin(a);
            float c = Mathf.Cos(a);

            inT[i] = new Vector3(s * innerRadius, thickness, c * innerRadius);
            outT[i] = new Vector3(s * outerRadius, thickness, c * outerRadius);
            inB[i] = new Vector3(s * innerRadius, 0f, c * innerRadius);
            outB[i] = new Vector3(s * outerRadius, 0f, c * outerRadius);
        }

        for (int i = 0; i < arcSegments; i++)
        {
            float u0 = (float)i / arcSegments;
            float u1 = (float)(i + 1) / arcSegments;

            AddQuad(
                verts,
                uvs,
                tris,
                inT[i],
                outT[i],
                outT[i + 1],
                inT[i + 1],
                Vector3.up,
                new Vector2(u0, 0),
                new Vector2(u0, 1),
                new Vector2(u1, 1),
                new Vector2(u1, 0));

            AddQuad(
                verts,
                uvs,
                tris,
                inB[i],
                outB[i],
                outB[i + 1],
                inB[i + 1],
                Vector3.down,
                Vector2.zero,
                Vector2.zero,
                Vector2.zero,
                Vector2.zero);

            Vector3 nOut = ((outT[i] + outT[i + 1]) * 0.5f).normalized;
            nOut.y = 0;

            AddQuad(
                verts,
                uvs,
                tris,
                outT[i],
                outB[i],
                outB[i + 1],
                outT[i + 1],
                nOut,
                Vector2.zero,
                Vector2.zero,
                Vector2.zero,
                Vector2.zero);

            if (innerRadius > 0.001f)
            {
                Vector3 nIn = -((inT[i] + inT[i + 1]) * 0.5f).normalized;
                nIn.y = 0;

                AddQuad(
                    verts,
                    uvs,
                    tris,
                    inT[i],
                    inB[i],
                    inB[i + 1],
                    inT[i + 1],
                    nIn,
                    Vector2.zero,
                    Vector2.zero,
                    Vector2.zero,
                    Vector2.zero);
            }
        }

        Vector3 nStart = new Vector3(
            -Mathf.Cos(-half * Mathf.Deg2Rad),
            0,
            Mathf.Sin(-half * Mathf.Deg2Rad));

        Vector3 nEnd = new Vector3(
            Mathf.Cos(half * Mathf.Deg2Rad),
            0,
            -Mathf.Sin(half * Mathf.Deg2Rad));

        AddQuad(
            verts,
            uvs,
            tris,
            inT[0],
            outT[0],
            outB[0],
            inB[0],
            nStart,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero);

        int e = arcSegments;

        AddQuad(
            verts,
            uvs,
            tris,
            inT[e],
            outT[e],
            outB[e],
            inB[e],
            nEnd,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero,
            Vector2.zero);

        Mesh mesh = new Mesh
        {
            name = "WheelTile_" + sizeInSlots
        };

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private static void AddQuad(
        List<Vector3> v,
        List<Vector2> uv,
        List<int> t,
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Vector3 normal,
        Vector2 ua,
        Vector2 ub,
        Vector2 uc,
        Vector2 ud)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0f)
        {
            (b, d) = (d, b);
            (ub, ud) = (ud, ub);
        }

        int i = v.Count;

        v.Add(a);
        v.Add(b);
        v.Add(c);
        v.Add(d);

        uv.Add(ua);
        uv.Add(ub);
        uv.Add(uc);
        uv.Add(ud);

        t.Add(i);
        t.Add(i + 1);
        t.Add(i + 2);
        t.Add(i);
        t.Add(i + 2);
        t.Add(i + 3);
    }
}