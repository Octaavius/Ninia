using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>Throwaway visuals for the prototype: wedges that show strike areas.</summary>
    public static class ProtoFx
    {
        /// <summary>A wedge that flashes and fades: the area a strike just hit.</summary>
        public static void Wedge(Vector2 origin, Vector2 dir, float arcDegrees, float range, Color color, float life)
        {
            var go = new GameObject("StrikeFx");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            var mesh = new Mesh();
            Color[] colors = FillWedge(mesh, dir, arcDegrees, range, color, 0.55f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ProtoGame.Instance.SpriteMaterial;
            mr.sortingOrder = 20;
            go.AddComponent<FadingMesh>().Init(mesh, colors, life);
        }

        /// <summary>
        /// Rebuilds mesh as a fan around (0,0) pointing along dir: faint at the centre, edgeAlpha at the rim.
        /// Returns the vertex colors.
        /// </summary>
        public static Color[] FillWedge(Mesh mesh, Vector2 dir, float arcDegrees, float range, Color color, float edgeAlpha)
        {
            int segments = Mathf.Max(4, Mathf.CeilToInt(arcDegrees / 6f));
            var verts = new Vector3[segments + 2];
            var colors = new Color[segments + 2];
            var tris = new int[segments * 3];

            float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            verts[0] = Vector3.zero;
            colors[0] = new Color(color.r, color.g, color.b, edgeAlpha * 0.1f);
            for (int i = 0; i <= segments; i++)
            {
                float a = (baseAngle - arcDegrees / 2f + arcDegrees * i / segments) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * range;
                colors[i + 1] = new Color(color.r, color.g, color.b, edgeAlpha);
            }
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 2;
                tris[i * 3 + 2] = i + 1;
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            return colors;
        }
    }

    public class FadingMesh : MonoBehaviour
    {
        Mesh mesh;
        Color[] baseColors;
        Color[] colors;
        float life;
        float age;

        public void Init(Mesh m, Color[] c, float lifetime)
        {
            mesh = m;
            baseColors = c;
            colors = (Color[])c.Clone();
            life = lifetime;
            transform.localScale = Vector3.one * 0.85f;
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(age / life);
            transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1.05f, Mathf.Sqrt(t));
            for (int i = 0; i < colors.Length; i++)
            {
                Color c = baseColors[i];
                c.a *= 1f - t;
                colors[i] = c;
            }
            mesh.colors = colors;
            if (t >= 1f)
            {
                Destroy(mesh);
                Destroy(gameObject);
            }
        }
    }
}
