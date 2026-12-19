using System.Collections.Generic;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 3D 청소 오브젝트(Art/Resources/Models/Props/&lt;이름&gt;/&lt;이름&gt;.fbx + _baseColor/_normal 그림)를 게임에서 쓰기 좋게 꺼내 준다.
    /// - 모델은 높이 1 m, 바닥 중심이 (0,-0.5,0), 앞이 +Z로 들어온다(v3d-codec, Z-up FBX를 유니티가 Y-up으로 바꿈).
    /// - 한 덩어리 메시를 잘라 쓸 수 있다: 걸레 = 손잡이 윗부분 / 패드, 분사기 = 물통 / 머리(노즐·손잡이).
    /// - 아래 숫자는 모델을 재서 정함(모델 좌표, 미터): 손이 쥐는 곳, 자르는 높이, 노즐 끝 등.
    /// 모델이나 그림이 없으면 null을 돌려주고, 부르는 쪽은 예전 도형으로 그린다.
    /// </summary>
    public static class PropModels
    {
        public const string Folder = "Models/Props/";

        // ── 걸레(Mop_01~03): 손이 쥐는 곳, 위쪽 단단한 부분이 시작되는 높이, 패드가 끝나는 높이, 패드 중심 ──
        public static readonly Vector3[] MopGrip = { new Vector3(0f, 0.38f, 0f), new Vector3(0.0006f, 0.36f, -0.0055f), new Vector3(0.0001f, 0.31f, -0.0085f) };
        public static readonly float[] MopTopCut = { 0.26f, -0.06f, -0.15f };
        public static readonly float[] MopPadCut = { -0.275f, -0.24f, -0.18f };
        public static readonly Vector3[] MopPadCenter = { new Vector3(0f, -0.392f, 0f), new Vector3(-0.0003f, -0.404f, -0.0006f), new Vector3(0.0003f, -0.394f, 0.0008f) };
        public const float MopScale = 0.48f;
        public static readonly float[] MopGripScale = { .43f, .41f, .34f }; // 장갑 안쪽 지름 34mm
        public static readonly Color StickColor = new Color(0.947f, 0.844f, 0.372f);
        public const float StickRadius = 0.0128f;                 // 늘어나는 노란 손잡이(모델 손잡이보다 아주 조금 가늘게)

        // ── 분사기(Sprinkler_01~03): 손이 쥐는 목(뚜껑) 중심과 반지름, 머리가 시작되는 높이, 노즐 끝 ──
        public static readonly Vector3[] SprayGrip = { new Vector3(-0.0008f, 0.10f, -0.024f), new Vector3(0.0002f, 0.05f, -0.015f), new Vector3(0f, 0.07f, -0.016f) };
        public static readonly float[] SprayCollarR = { 0.166f, 0.168f, 0.133f };
        public static readonly float[] SprayCut = { 0.17f, 0.105f, 0.125f };
        public static readonly Vector3[] SprayTip = { new Vector3(-0.0008f, 0.387f, 0.316f), new Vector3(-0.0025f, 0.343f, 0.304f), new Vector3(-0.0007f, 0.342f, 0.347f) };
        public const float CollarRadius = 0.030f;
        public static readonly Vector3[] TriggerPivot = { new Vector3(0,.27f,.16f), new Vector3(0,.23f,.16f), new Vector3(0,.255f,.14f) };

        // ── 봉투(Bag_01~03): 왼손이 쥐는 끈(목) ──
        public static readonly Vector3[] BagGrip = { new Vector3(-0.0005f, 0.30f, 0.0022f), new Vector3(-0.0007f, 0.30f, -0.0233f), new Vector3(-0.0035f, 0.34f, -0.0374f) };
        public const float BagScale = 0.22f;

        // ── 바닥에 놓는 것: 모델 바닥 높이와 게임 속 높이(m) ──
        public const float CupBottom = -0.4992f, CupHeight = 0.24f;
        public const float FurnaceBottom = -0.4988f, FurnaceHeight = 1.15f;
        public const float StationBottom = -0.5003f, StationHeight = 1.2f;
        public static readonly Vector3 StationSpout = new Vector3(0f, 0.26f, 0.245f);   // 수도꼭지 끝(모델 좌표)

        public static string MopKey(int level) => "Mop_0" + (level + 1);
        public static string SprayKey(int level) => "Sprinkler_0" + (level + 1);
        public static string BagKey(int level) => "Bag_0" + (level + 1);

        class Source
        {
            public Vector3[] v, n;
            public Vector4[] t;
            public Vector2[] uv;
            public int[] tri;
            public Material mat;
        }

        static readonly Dictionary<string, Source> cache = new Dictionary<string, Source>();
        static readonly HashSet<string> missing = new HashSet<string>();

        public static bool Has(string key) => Get(key) != null;

        public static bool HasAll(params string[] keys)
        {
            foreach (var k in keys) if (!Has(k)) return false;
            return true;
        }

        static Source Get(string key)
        {
            if (cache.TryGetValue(key, out var s)) return s;
            if (missing.Contains(key)) return null;
            s = Load(key);
            if (s == null) missing.Add(key); else cache[key] = s;
            return s;
        }

        static Source Load(string key)
        {
            var prefab = Resources.Load<GameObject>(Folder + key + "/" + key);
            if (prefab == null) return null;
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var ts = new List<Vector4>();
            var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable)
                {
                    Debug.LogWarning("[PropModels] " + key + " 메시를 읽을 수 없습니다. 모델을 Reimport 해 주세요(읽기 허용).");
                    return null;
                }
                // 프리팹 뿌리 기준 좌표(유니티가 붙인 축 변환 회전 포함)
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                int baseIndex = vs.Count;
                var v = mesh.vertices; var n = mesh.normals; var t = mesh.tangents; var uv = mesh.uv;
                for (int i = 0; i < v.Length; i++)
                {
                    vs.Add(m.MultiplyPoint3x4(v[i]));
                    ns.Add(n != null && n.Length == v.Length ? m.MultiplyVector(n[i]).normalized : Vector3.up);
                    if (t != null && t.Length == v.Length)
                    {
                        Vector3 tv = m.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z)).normalized;
                        ts.Add(new Vector4(tv.x, tv.y, tv.z, t[i].w));
                    }
                    else ts.Add(new Vector4(1f, 0f, 0f, 1f));
                    uvs.Add(uv != null && uv.Length == v.Length ? uv[i] : Vector2.zero);
                }
                foreach (var idx in mesh.triangles) tris.Add(baseIndex + idx);
            }
            if (vs.Count == 0) return null;

            // 혹시 Z가 위로 들어왔으면(축 변환이 안 된 경우) 세워 줌
            Vector3 mn = vs[0], mx = vs[0];
            foreach (var p in vs) { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
            Vector3 size = mx - mn;
            if (size.z > size.y * 1.4f)
            {
                var fix = Quaternion.Euler(-90f, 0f, 0f);
                for (int i = 0; i < vs.Count; i++)
                {
                    vs[i] = fix * vs[i];
                    ns[i] = fix * ns[i];
                    Vector3 tv = fix * new Vector3(ts[i].x, ts[i].y, ts[i].z);
                    ts[i] = new Vector4(tv.x, tv.y, tv.z, ts[i].w);
                }
            }

            return new Source
            {
                v = vs.ToArray(), n = ns.ToArray(), t = ts.ToArray(), uv = uvs.ToArray(), tri = tris.ToArray(),
                mat = MakeMaterial(key)
            };
        }

        static Material MakeMaterial(string key)
        {
            var m = Resources.Load<Material>(Folder + key + "/" + key + "_Mat");   // 에디터가 만들어 둔 재질(빌드용)
            if (m != null) return m;
            var albedo = Resources.Load<Texture2D>(Folder + key + "/" + key + "_baseColor");
            var normal = Resources.Load<Texture2D>(Folder + key + "/" + key + "_normal");
            return ArtKit.Textured(albedo, normal);
        }

        /// <summary>
        /// 모델의 일부(삼각형 중심이 keep을 만족하는 것)를 새 오브젝트로 만든다.
        /// 위치 = (모델 좌표 - origin) × scale. keep이 null이면 전체.
        /// </summary>
        public static GameObject Part(string key, string name, Transform parent, System.Func<Vector3, bool> keep, Vector3 origin, float scale,
            bool shadows = true)
        {
            var src = Get(key);
            if (src == null) return null;
            var kept = new List<int>();
            for (int i = 0; i + 2 < src.tri.Length; i += 3)
            {
                int a = src.tri[i], b = src.tri[i + 1], c = src.tri[i + 2];
                if (keep != null && !keep((src.v[a] + src.v[b] + src.v[c]) / 3f)) continue;
                kept.Add(a); kept.Add(b); kept.Add(c);
            }
            if (kept.Count == 0) return null;
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<Vector4>(); var uv = new List<Vector2>();
            var tri = new List<int>(kept.Count);
            foreach (int idx in kept)
            {
                if (!map.TryGetValue(idx, out int r))
                {
                    r = v.Count;
                    map[idx] = r;
                    v.Add((src.v[idx] - origin) * scale);
                    n.Add(src.n[idx]);
                    t.Add(src.t[idx]);
                    uv.Add(src.uv[idx]);
                }
                tri.Add(r);
            }
            var mesh = new Mesh { name = key + "_" + name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetTangents(t);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.layer = parent != null ? parent.gameObject.layer : 0;
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = src.mat;
            if (!shadows)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return go;
        }

        /// <summary>분사기 단계 i: 이 삼각형이 머리(노즐·손잡이, 뚜껑 밖으로 튀어나온 부분 포함)인가.</summary>
        public static bool IsSprayHead(int i, Vector3 c)
        {
            Vector3 g = SprayGrip[i];
            if (c.y > SprayCut[i]) return true;
            float r = new Vector2(c.x - g.x, c.z - g.z).magnitude;
            return c.y > g.y - 0.06f && r > SprayCollarR[i] * 1.1f;
        }

        public static float SprayScale(int i) => CollarRadius / SprayCollarR[i];

        public static bool IsTrigger(int i, Vector3 c)
        {
            var pivot = TriggerPivot[i];
            // 3단계 노즐의 아래쪽 꽃잎은 방아쇠와 같이 움직이지 않는다.
            return c.y < pivot.y && c.z > .13f - .01f * i && !(i == 2 && c.y > .19f && c.z > .23f);
        }
    }
}
