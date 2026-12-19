#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace CleanBloom.EditorTools
{
    // 에디터에서만 모양을 만들고, 프리팹의 각 가구/구조 단위로 하나의 메시를 저장한다.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class BloomScenery
    {
        const float Turn = 2f * Mathf.PI;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Group(Transform parent, string name, Vector3 pos = default, Vector3 rot = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(pos, Quaternion.Euler(rot));
            return t;
        }

        static Transform Part(Transform t)
        {
            while (t.parent != null && t.parent.parent != null) t = t.parent;
            return t;
        }

        static void Solid(Transform p, Vector3 pos, Vector3 size, Vector3 rot = default)
        {
            var part = Part(p);
            var local = part.worldToLocalMatrix * p.localToWorldMatrix * Matrix4x4.TRS(pos, Quaternion.Euler(rot), Vector3.one);
            var owner = part;
            if (Quaternion.Angle(local.rotation, Quaternion.identity) > 0.01f)
                owner = Group(part, "Collision " + part.childCount, local.GetPosition(), local.rotation.eulerAngles);
            var box = owner.gameObject.AddComponent<BoxCollider>();
            box.center = owner == part ? local.GetPosition() : Vector3.zero;
            box.size = Vector3.Scale(size, local.lossyScale);
        }

        // 색은 메시의 정점에 저장해 단색마다 별도 머티리얼을 만들지 않는다.
        sealed class Geometry
        {
            readonly List<Vector3> points = new();
            readonly List<Vector3> normals = new();
            readonly List<Color32> colors = new();
            readonly List<int> faces = new();
            Matrix4x4 matrix, normalMatrix;
            Color32 color;
            public int Count => points.Count;

            public void Begin(Matrix4x4 transform, string hex, bool glow)
            {
                matrix = transform;
                normalMatrix = matrix.inverse.transpose;
                if (!ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color tint))
                    throw new System.ArgumentException(hex);
                color = tint;
                color.a = glow ? (byte)0 : (byte)255;
            }

            public void Add(Vector3 point, Vector3 normal)
            {
                points.Add(matrix.MultiplyPoint3x4(point));
                normals.Add(normalMatrix.MultiplyVector(normal).normalized);
                colors.Add(color);
            }

            public void Face(int a, int b, int c)
            {
                faces.Add(a); faces.Add(b); faces.Add(c);
            }

            public void Quad(int a, int b, int c, int d)
            {
                Face(a, b, c); Face(a, c, d);
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetTriangles(faces, 0);
                return mesh;
            }
        }

        static readonly Dictionary<Transform, Geometry> batches = new();

        static Geometry StartShape(Transform p, Vector3 pos, Quaternion rot, string c, bool glow = false)
        {
            var part = Part(p);
            if (!batches.TryGetValue(part, out var data)) batches.Add(part, data = new Geometry());
            data.Begin(part.worldToLocalMatrix * p.localToWorldMatrix * Matrix4x4.TRS(pos, rot, Vector3.one), c, glow);
            return data;
        }

        static void Triangle(Transform p, Vector3 a, Vector3 b, Vector3 d, string c)
        {
            var g = StartShape(p, Vector3.zero, Quaternion.identity, c);
            Vector3 n = Vector3.Cross(b-a, d-a).normalized;
            int i = g.Count;
            g.Add(a, n); g.Add(b, n); g.Add(d, n); g.Face(i, i+1, i+2);
            g.Add(a, -n); g.Add(d, -n); g.Add(b, -n); g.Face(i+3, i+4, i+5);
        }

        static void Box(Transform p, Vector3 pos, Vector3 size, string c, float radius = 0f, Vector3 rot = default)
        {
            var g = StartShape(p, pos, Quaternion.Euler(rot), c);
            Vector3 half = size * 0.5f;
            float r = Mathf.Clamp(radius, 0f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.999f);
            Vector3 core = half - Vector3.one * r;
            int count = r > 0f ? 6 : 2;
            float Step(int i, float h)
            {
                if (count == 2) return i == 0 ? -h : h;
                return i switch { 0 => -h, 1 => -h + r*0.58f, 2 => -h+r, 3 => h-r, 4 => h-r*0.58f, _ => h };
            }

            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int j = 0; j < count; j++)
                for (int i = 0; i < count; i++)
                {
                    Vector3 point = default, n = default;
                    point[axis] = half[axis] * sign;
                    point[u] = Step(i, half[u]) * sign;
                    point[v] = Step(j, half[v]);
                    n[axis] = sign;
                    if (r > 0f)
                    {
                        var nearest = Vector3.Max(-core, Vector3.Min(core, point));
                        n = (point - nearest).normalized;
                        point = nearest + r * n;
                    }
                    int k = g.Count;
                    g.Add(point, n);
                    if (i > 0 && j > 0) g.Quad(k-count-1, k-count, k, k-1);
                }
            }
        }

        static void Ball(Transform p, Vector3 pos, Vector3 size, string c, Vector3 rot = default)
            => Ellipsoid(p, pos, size, c, rot, false);

        static void Glow(Transform p, Vector3 pos, Vector3 size, string c)
            => Ellipsoid(p, pos, size, c, Vector3.zero, true);

        static void Ellipsoid(Transform p, Vector3 pos, Vector3 size, string c, Vector3 rot, bool glow)
        {
            var g = StartShape(p, pos, Quaternion.Euler(rot), c, glow);
            float span = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            int segments = span < 0.15f ? 10 : (span < 0.55f ? 16 : 24);
            // 창밖과 먼 섬은 작은 화면 면적에 맞춰 정점 수를 줄인다.
            if (p.TransformPoint(pos).sqrMagnitude > 48f) segments = span < .55f ? 8 : 16;
            int rows = segments / 2;
            for (int j = 0; j <= rows; j++)
            {
                float t = Mathf.PI * (j / (float)rows - 0.5f);
                float x = Mathf.Cos(t), y = Mathf.Sin(t);
                for (int i = 0; i < segments; i++)
                {
                    float a = Turn * i / segments;
                    Vector3 n = V(x * Mathf.Cos(a), y, x * Mathf.Sin(a));
                    g.Add(Vector3.Scale(n, size) * 0.5f, V(n.x / size.x, n.y / size.y, n.z / size.z));
                }
                if (j > 0) JoinRows(g, segments);
            }
        }

        static void JoinRows(Geometry g, int count)
        {
            int start = g.Count - count * 2;
            for (int i = 0; i < count; i++)
            {
                int a = start + i, b = start + (i + 1) % count;
                g.Quad(a, a+count, b+count, b);
            }
        }

        static void Lathe(Transform p, Vector3 pos, string c, params Vector2[] profile)
            => Spin(StartShape(p, pos, Quaternion.identity, c), profile, 32);

        static void Spin(Geometry g, Vector2[] profile, int count)
        {
            for (int j = 0; j < profile.Length; j++)
            {
                Vector2 pt = profile[j];
                Vector2 prev = j > 0 ? (pt-profile[j-1]).normalized : Vector2.zero;
                Vector2 next = j+1 < profile.Length ? (profile[j+1]-pt).normalized : Vector2.zero;
                var tangent = (prev + next).normalized;
                for (int i = 0; i < count; i++)
                {
                    float a = Turn * i / count;
                    var radial = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    g.Add(radial * pt.x + Vector3.up * pt.y, radial * tangent.y - Vector3.up * tangent.x);
                }
                if (j > 0 && profile[j-1] != pt) JoinRows(g, count);
            }
        }

        static void Cylinder(Transform p, Vector3 pos, float radius, float height, string c, Vector3 rot = default, float bevel = 0f)
        {
            var g = StartShape(p, pos, Quaternion.Euler(rot), c);
            float h = height * 0.5f, r = radius, b = Mathf.Clamp(bevel, 0f, Mathf.Min(h, r)*0.999f);
            Vector2[] path = b > 0f ? new Vector2[]{
                new(0,-h), new(r-b,-h), new(r-b*.293f, -h+b*.293f), new(r,-h+b),
                new(r,h-b), new(r-b*.293f,h-b*.293f), new(r-b,h), new(0,h)
            } : new Vector2[]{new(0,-h), new(r,-h), new(r,-h), new(r,h), new(r,h), new(0,h)};
            Spin(g, path, r < 0.08f ? 14 : r < 0.3f ? 24 : 36);
        }

        static void Beam(Transform p, Vector3 from, Vector3 to, float radius, string c)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < 1e-10f) return;
            Cylinder(p, (from + to) * 0.5f, radius, delta.magnitude, c,
                Quaternion.FromToRotation(Vector3.up, delta).eulerAngles);
        }

        static void Torus(Transform p, Vector3 pos, float radius, float tube, string c, Vector3 rot = default)
        {
            var g = StartShape(p, pos, Quaternion.Euler(rot), c);
            int count = radius > .2f ? 40 : 24;
            for (int j = 0; j <= 12; j++)
            {
                float angle = Turn * j / 12;
                for (int i = 0; i < count; i++)
                {
                    float a = Turn * i / count;
                    var radial = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Vector3 n = Mathf.Cos(angle)*radial + Mathf.Sin(angle)*Vector3.up;
                    g.Add(radial * radius + n * tube, n);
                }
                if (j > 0) JoinRows(g, count);
            }
        }

        static void Tube(Transform p, Vector3[] points, float radius, string c)
        {
            var g = StartShape(p, Vector3.zero, Quaternion.identity, c);
            Vector3 u = Vector3.up;
            for (int j = 0; j < points.Length; j++)
            {
                Vector3 tangent = (points[Mathf.Min(j+1,points.Length-1)] - points[Mathf.Max(0,j-1)]).normalized;
                if (Mathf.Abs(Vector3.Dot(tangent,u)) > .999f) u = Vector3.right;
                Vector3 v = Vector3.Cross(u, tangent).normalized;
                u = Vector3.Cross(tangent, v);
                for (int i = 0; i < 10; i++)
                {
                    float a = Turn * i / 10;
                    var n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    g.Add(points[j]+n*radius,n);
                }
                if (j > 0) JoinRows(g,10);
            }
        }
    }
}
#endif
