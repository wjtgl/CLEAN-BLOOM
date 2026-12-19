using System.Collections.Generic;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 4면도(Art/UI/Props 참고 그림)를 보고 유니티 기본 도형으로 소품을 조립할 때 쓰는 공용 도구.
    /// 색마다 재질을 하나씩만 만들고, 조립한 도형에서는 충돌체를 뺀다.
    /// </summary>
    public static class ArtKit
    {
        // 4면도 색
        public static readonly Color Orange = new Color(0.98f, 0.55f, 0.20f);
        public static readonly Color OrangeDeep = new Color(0.90f, 0.42f, 0.14f);
        public static readonly Color Cream = new Color(0.99f, 0.93f, 0.80f);
        public static readonly Color Yellow = new Color(1.00f, 0.82f, 0.25f);
        public static readonly Color Mint = new Color(0.55f, 0.88f, 0.66f);
        public static readonly Color MintLight = new Color(0.72f, 0.95f, 0.78f);
        public static readonly Color Teal = new Color(0.10f, 0.55f, 0.47f);
        public static readonly Color Green = new Color(0.35f, 0.75f, 0.45f);
        public static readonly Color White = new Color(1f, 0.99f, 0.95f);
        public static readonly Color Sky = new Color(0.55f, 0.80f, 0.98f);
        public static readonly Color SkyLight = new Color(0.75f, 0.90f, 1.00f);
        public static readonly Color Water = new Color(0.40f, 0.75f, 1.00f);
        public static readonly Color Dark = new Color(0.30f, 0.16f, 0.10f);
        public static readonly Color Flame = new Color(1.00f, 0.38f, 0.18f);

        static Material template;
        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

        /// <summary>새 재질의 바탕. 씬에 이미 있는 재질(URP Lit)을 넘기면 빌드에서도 셰이더가 빠지지 않는다.</summary>
        public static void UseTemplate(Material m)
        {
            if (template == null && m != null) template = m;
        }

        public static void UseTemplateFrom(GameObject go)
        {
            if (template != null || go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && !(r is ParticleSystemRenderer)) { template = r.sharedMaterial; return; }
        }

        public static Material Mat(Color c)
        {
            if (cache.TryGetValue(c, out var m) && m != null) return m;
            if (template != null) m = new Material(template);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
            }
            m.name = "Art_" + ColorUtility.ToHtmlStringRGB(c);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            m.mainTexture = null;
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.45f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            cache[c] = m;
            return m;
        }

        /// <summary>3D 모델용 재질: 바탕 그림 + (있으면) 노멀 그림. 씬의 재질(URP Lit)을 바탕으로 만든다.</summary>
        public static Material Textured(Texture2D albedo, Texture2D normal)
        {
            Material m;
            if (template != null) m = new Material(template);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                m = new Material(sh);
            }
            m.name = "Model_" + (albedo != null ? albedo.name : "Plain");
            m.color = Color.white;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (albedo != null)
            {
                m.mainTexture = albedo;
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", albedo);
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                m.EnableKeyword("_NORMALMAP");
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        /// <summary>충돌체 없는 도형 하나. scale은 지름·높이 그대로(m) — 원기둥 높이도 scale.y 그대로 쓰도록 맞춤.</summary>
        public static Transform Part(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 size, Color c,
            Vector3 euler = default, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(t);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.name = name;
            go.layer = parent != null ? parent.gameObject.layer : 0;
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = pos;
            tr.localRotation = Quaternion.Euler(euler);
            // 원기둥·캡슐은 기본 높이가 2라서 반으로
            if (t == PrimitiveType.Cylinder || t == PrimitiveType.Capsule) size.y *= 0.5f;
            tr.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(c);
            if (!shadows)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return tr;
        }

        public static Transform Group(string name, Transform parent, Vector3 pos = default, Vector3 euler = default)
        {
            var tr = new GameObject(name).transform;
            tr.gameObject.layer = parent != null ? parent.gameObject.layer : 0;
            tr.SetParent(parent, false);
            tr.localPosition = pos;
            tr.localRotation = Quaternion.Euler(euler);
            return tr;
        }

        /// <summary>부모의 늘어난 크기를 되돌려, 안쪽을 실제 m 단위로 조립할 수 있는 그룹.</summary>
        public static Transform Unscaled(string name, Transform parent)
        {
            var tr = Group(name, parent);
            var s = parent.lossyScale;
            tr.localScale = new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));
            return tr;
        }

        /// <summary>꽃 장식: 흰 꽃잎 5장 + 노란 가운데. 앞(+Z)을 보게 놓인다.</summary>
        public static Transform Flower(string name, Transform parent, Vector3 pos, float size, Vector3 euler = default,
            Color? petal = null)
        {
            var g = Group(name, parent, pos, euler);
            var pc = petal ?? White;
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Part(PrimitiveType.Sphere, "Petal", g, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * size * 0.32f,
                    new Vector3(size * 0.42f, size * 0.42f, size * 0.18f), pc, default, false);
            }
            Part(PrimitiveType.Sphere, "Center", g, new Vector3(0f, 0f, size * 0.06f), new Vector3(size * 0.32f, size * 0.32f, size * 0.2f),
                Yellow, default, false);
            return g;
        }

        public static void HideRenderers(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }
    }
}
