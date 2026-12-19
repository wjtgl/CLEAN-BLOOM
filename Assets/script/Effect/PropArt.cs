using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanBloom
{
    /// <summary>
    /// 스테이지를 열 때 청소 대상·시설을 4면도(클린블룸_청소오브젝트_14종) 모양으로 바꾼다. 씬을 다시 만들 필요 없음.
    ///   걸레 → Stain_Paw, 분사기 → Mud. 장소별 입체 재질과 청소 경로는 유지한다.
    ///   쓰레기 → Trash_Cup 구겨진 테이크아웃 컵       화로 → Furnace 주황 소각함       급수대 → WashStation 하늘색 세척대
    /// 충돌체·작업 스크립트는 그대로 두고 보이는 모양만 바꾼다.
    /// </summary>
    public static class PropArt
    {
        public const string PawTexture = "Props/Stain_Paw";
        public const string MudTexture = "Props/Stain_Mud";
        public const string PawMaterial = "Props/Decal_Paw";
        public const string MudMaterial = "Props/Decal_Mud";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            Apply();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Apply();

        public static void Apply()
        {
            var furnaces = Object.FindObjectsByType<Furnace>(FindObjectsSortMode.None);
            var stations = Object.FindObjectsByType<WaterStation>(FindObjectsSortMode.None);
            var trash = Object.FindObjectsByType<Trash>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var stains = Object.FindObjectsByType<Stain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var f in furnaces) ArtKit.UseTemplateFrom(f.gameObject);
            foreach (var t in trash) ArtKit.UseTemplateFrom(t.gameObject);

            foreach (var f in furnaces) if (Fresh(f)) BuildFurnace(f);
            foreach (var w in stations) if (Fresh(w)) BuildStation(w);
            foreach (var t in trash) if (!t.CupModel) BuildCup(t);
            foreach (var s in stains) if (!s.HasRelief && Fresh(s)) BuildStain(s);
        }

        static bool Fresh(Component c) => c != null && c.GetComponent<PropAnim>() == null;

        const string ReliefPath = "Props/FloorStains/";

        static bool BuildRelief(Stain stain, MeshRenderer original)
        {
            int level = System.Array.IndexOf(GameSession.LevelScenes, stain.gameObject.scene.name);
            bool mop = stain.type == StainType.Mop;
            string name = level switch
            {
                0 => mop ? "Footprints" : "Dry Mud",
                1 => mop ? "Soapy Bubbles" : "Detergent",
                2 => mop ? "Soft Clay" : "Fired Clay",
                3 => mop ? "Wet Prints" : "Sea Salt",
                _ => null
            };
            if (name == null) return false;
            var grid = Resources.Load<Mesh>(ReliefPath + "Mark");
            var mat = Resources.Load<Material>(ReliefPath + name);
            if (!grid || !mat || !mat.shader.isSupported) return false;

            // 납작한 판정 상자를 그대로 두고 메시만 1m 크기로 되돌린다.
            // 회전은 별도 자식에 적용해 가로·세로 배율 차이로 자국이 찌그러지지 않게 한다.
            var unit = ArtKit.Unscaled("FloorStain", stain.transform);
            var box = stain.GetComponent<BoxCollider>();
            if (box) unit.position += Vector3.up * (box.bounds.min.y + .006f - unit.position.y);
            var mark = ArtKit.Group(name, unit);
            mark.localRotation = Quaternion.Euler(0, 90f + 14f * Mathf.Sin(unit.position.x * 4 + unit.position.z * 9), 0);
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = grid;
            var surface = mark.gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = mat;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            original.enabled = false;
            stain.BindRelief(surface);
            return true;
        }

        // 입체 재질을 사용할 수 없는 환경에서는 기존 바닥 그림을 유지한다.
        static Material pawMat, mudMat;

        static void BuildStain(Stain s)
        {
            var mf = s.GetComponent<MeshFilter>();
            var mr = s.GetComponent<MeshRenderer>();
            if (mf == null || mr == null || BuildRelief(s, mr)) return;
            bool paw = s.type == StainType.Mop;
            if (paw && pawMat == null) pawMat = DecalMaterial(PawMaterial, PawTexture, mr.sharedMaterial);
            if (!paw && mudMat == null) mudMat = DecalMaterial(MudMaterial, MudTexture, mr.sharedMaterial);
            var mat = paw ? pawMat : mudMat;
            if (mat == null) return;

            // 원래 납작한 원기둥(지름 1, 높이 2) 안에, 늘어난 비율을 되돌린 정사각 바닥판
            var sc = s.transform.localScale;
            float side = Mathf.Min(sc.x, sc.z) * (paw ? 1.05f : 1.15f);
            float hx = 0.5f * side / Mathf.Max(1e-4f, sc.x);
            float hz = 0.5f * side / Mathf.Max(1e-4f, sc.z);
            mf.sharedMesh = Quad(hx, hz, -0.6f, Random.Range(0f, 360f));
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.gameObject.AddComponent<PropAnim>().Init(PropAnim.Kind.Stain, s, null);
        }

        static Mesh Quad(float hx, float hz, float y, float uvAngle)
        {
            var m = new Mesh { name = "FloorDecal" };
            m.vertices = new[] { new Vector3(-hx, y, -hz), new Vector3(-hx, y, hz), new Vector3(hx, y, hz), new Vector3(hx, y, -hz) };
            var q = Quaternion.Euler(0f, 0f, uvAngle);
            m.uv = new[] { Rot(q, 0, 0), Rot(q, 0, 1), Rot(q, 1, 1), Rot(q, 1, 0) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        static Vector2 Rot(Quaternion q, float u, float v)
        {
            var p = q * new Vector3(u - 0.5f, v - 0.5f, 0f);
            return new Vector2(p.x + 0.5f, p.y + 0.5f);
        }

        /// <summary>에디터가 만들어 둔 바닥 그림 재질(Props/Decal_*)을 쓰고, 없으면 그 자리에서 반투명 재질을 만든다.</summary>
        static Material DecalMaterial(string matPath, string texPath, Material fallbackBase)
        {
            var m = Resources.Load<Material>(matPath);
            if (m != null) return m;
            var tex = Resources.Load<Texture2D>(texPath);
            if (tex == null || fallbackBase == null) return null;
            m = new Material(fallbackBase) { name = "Decal_" + tex.name };
            MakeDecal(m, tex);
            return m;
        }

        /// <summary>URP Lit 재질을 '반투명 + 텍스처' 바닥 그림으로 설정(에디터 재질 생성기와 같은 설정).</summary>
        public static void MakeDecal(Material m, Texture2D tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.color = Color.white;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);

            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.55f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("ShadowCaster", false);
        }

        // ───────────────────────── 컵 쓰레기 ─────────────────────────
        static void BuildCup(Trash t)
        {
            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
            var root = ArtKit.Unscaled("CupArt", t.transform);
            float ground = -t.transform.lossyScale.y; // 원래 원기둥 바닥
            var cup = ArtKit.Group("Cup", root, new Vector3(0f, ground, 0f),
                new Vector3(Random.Range(-7f, 7f), Random.Range(0f, 360f), Random.Range(-7f, 7f)));
            // 3D 컵(Trash_Cup)이 있으면 그것으로
            var model = PropModels.Part("Trash_Cup", "Model", cup, null, new Vector3(0f, PropModels.CupBottom, 0f), PropModels.CupHeight);
            if (model != null)
            {
                // 3D 컵은 띠 지름이 약 127mm다. 손에 쥐었을 때 두 모델 모두 약 64mm가 된다.
                SetCupGrip(t, cup, Vector3.up * .085f, .50f);
                return;
            }
            ArtKit.Part(PrimitiveType.Cylinder, "Body", cup, new Vector3(0f, 0.08f, 0f), new Vector3(0.11f, 0.16f, 0.11f), ArtKit.Cream);
            ArtKit.Part(PrimitiveType.Cylinder, "Bottom", cup, new Vector3(0f, 0.012f, 0f), new Vector3(0.1f, 0.024f, 0.1f), ArtKit.Cream);
            var sleeve = ArtKit.Part(PrimitiveType.Cylinder, "Sleeve", cup, new Vector3(0f, 0.085f, 0f), new Vector3(0.118f, 0.065f, 0.118f), ArtKit.Orange);
            ArtKit.Flower("Flower", cup, new Vector3(0f, 0.085f, 0.06f), 0.04f);
            ArtKit.Part(PrimitiveType.Sphere, "Dent", cup, new Vector3(0.04f, 0.12f, 0.035f), new Vector3(0.04f, 0.03f, 0.02f), new Color(0.93f, 0.85f, 0.72f),
                new Vector3(0, 45f, 20f), false);
            ArtKit.Part(PrimitiveType.Cylinder, "Lid", cup, new Vector3(0f, 0.166f, 0f), new Vector3(0.124f, 0.014f, 0.124f), ArtKit.Cream);
            ArtKit.Part(PrimitiveType.Sphere, "Dome", cup, new Vector3(0f, 0.172f, 0f), new Vector3(0.105f, 0.03f, 0.105f), ArtKit.White);
            var straw = ArtKit.Group("Straw", cup, new Vector3(0.018f, 0.175f, 0f), new Vector3(0f, 0f, -12f));
            ArtKit.Part(PrimitiveType.Cylinder, "Pipe", straw, new Vector3(0f, 0.045f, 0f), new Vector3(0.013f, 0.09f, 0.013f), ArtKit.Mint);
            ArtKit.Part(PrimitiveType.Cylinder, "Stripe", straw, new Vector3(0f, 0.05f, 0f), new Vector3(0.014f, 0.01f, 0.014f), ArtKit.White, default, false);
            ArtKit.Part(PrimitiveType.Cylinder, "Bend", straw, new Vector3(0.012f, 0.095f, 0f), new Vector3(0.013f, 0.03f, 0.013f), ArtKit.Mint, new Vector3(0, 0, -60f));

            SetCupGrip(t, cup, sleeve.localPosition, .54f);
        }

        // 바닥 배치는 유지하고 손이 감싸는 띠의 중심을 회전·축소 기준으로 삼는다.
        static void SetCupGrip(Trash t, Transform cup, Vector3 center, float gripScale)
        {
            cup.position = cup.TransformPoint(center);
            foreach (Transform part in cup) part.localPosition -= center;
            t.CupModel = cup;
            t.CupGripScale = gripScale;
        }

        // 씬의 기본 도형과 배경 프리팹이 모두 시설 아래에 있다. 새 모델을 붙이기 전에
        // 기존 메시만 제거하고 클릭 판정, 뚜껑 경첩, 파티클은 그대로 둔다.
        static Transform CreateFacilityRoot(Transform facility, string name)
        {
            foreach (var old in facility.GetComponentsInChildren<MeshRenderer>(true))
            {
                old.enabled = false;
                if (old.TryGetComponent<MeshFilter>(out var mesh)) Object.Destroy(mesh);
                Object.Destroy(old);
            }
            return ArtKit.Group(name, facility);
        }

        // ───────────────────────── 화로 ─────────────────────────
        static void BuildFurnace(Furnace f)
        {
            var root = CreateFacilityRoot(f.transform, "FurnaceArt");
            // 3D 화로(Furnace)가 있으면 그것으로. 넣는 동안 통통 튀며 받아먹음
            var model = PropModels.Part("Furnace", "Model", root, null, new Vector3(0f, PropModels.FurnaceBottom, 0f), PropModels.FurnaceHeight);
            if (model != null)
            {
                f.SetHighlightTarget(model.GetComponent<MeshRenderer>());
                var a = f.gameObject.AddComponent<PropAnim>();
                a.Init(PropAnim.Kind.Bounce, f, null);
                a.bounce = model.transform;
                return;
            }
            ArtKit.Part(PrimitiveType.Cube, "Body", root, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.85f, 0.75f), ArtKit.Orange);
            ArtKit.Part(PrimitiveType.Cube, "Slot", root, new Vector3(0f, 0.8f, 0.372f), new Vector3(0.5f, 0.07f, 0.02f), ArtKit.Dark, default, false);
            ArtKit.Part(PrimitiveType.Cube, "Door", root, new Vector3(0f, 0.44f, 0.376f), new Vector3(0.48f, 0.44f, 0.02f), ArtKit.Cream);
            ArtKit.Part(PrimitiveType.Sphere, "Knob", root, new Vector3(0.19f, 0.44f, 0.392f), new Vector3(0.04f, 0.04f, 0.03f), ArtKit.OrangeDeep, default, false);
            var flame = ArtKit.Group("Flame", root, new Vector3(0f, 0.43f, 0.39f));
            ArtKit.Part(PrimitiveType.Sphere, "Outer", flame, Vector3.zero, new Vector3(0.16f, 0.22f, 0.03f), ArtKit.Flame, default, false);
            ArtKit.Part(PrimitiveType.Sphere, "Tip", flame, new Vector3(0f, 0.09f, 0f), new Vector3(0.07f, 0.12f, 0.03f), ArtKit.Flame, new Vector3(0, 0, 10f), false);
            ArtKit.Part(PrimitiveType.Sphere, "Inner", flame, new Vector3(0f, -0.02f, 0.01f), new Vector3(0.08f, 0.11f, 0.03f), ArtKit.Yellow, default, false);
            ArtKit.Part(PrimitiveType.Cube, "Latch", root, new Vector3(0.455f, 0.55f, 0.1f), new Vector3(0.03f, 0.12f, 0.08f), ArtKit.Cream, default, false);
            for (int i = 0; i < 4; i++)
                ArtKit.Part(PrimitiveType.Cylinder, "Foot", root, new Vector3(i % 2 == 0 ? -0.3f : 0.3f, 0.04f, i < 2 ? -0.24f : 0.24f),
                    new Vector3(0.15f, 0.08f, 0.15f), ArtKit.OrangeDeep);

            // 둥근 지붕 = 뚜껑(화로가 작업할 때 뒤로 열림)
            Transform lidParent = f.lid != null ? f.lid : root;
            var dome = ArtKit.Group("DomeArt", lidParent);
            dome.position = f.transform.TransformPoint(new Vector3(0f, 0.925f, 0f));
            dome.rotation = f.transform.rotation;
            ArtKit.Part(PrimitiveType.Sphere, "Dome", dome, Vector3.zero, new Vector3(0.9f, 0.34f, 0.75f), ArtKit.Orange);
            ArtKit.Part(PrimitiveType.Cylinder, "Rim", dome, new Vector3(0f, 0.005f, 0f), new Vector3(0.88f, 0.03f, 0.74f), ArtKit.OrangeDeep, default, false);

            f.gameObject.AddComponent<PropAnim>().Init(PropAnim.Kind.Furnace, f, flame);
        }

        // ───────────────────────── 세척대 ─────────────────────────
        static void BuildStation(WaterStation w)
        {
            var root = CreateFacilityRoot(w.transform, "WashArt");
            // 3D 세척대(WashStation)가 있으면 그것으로. 씻는 동안 수도꼭지에서 물방울이 떨어짐
            var model = PropModels.Part("WashStation", "Model", root, null, new Vector3(0f, PropModels.StationBottom, 0f), PropModels.StationHeight);
            if (model != null)
            {
                w.SetHighlightTarget(model.GetComponent<MeshRenderer>());
                float h = PropModels.StationHeight;
                Vector3 spout = (PropModels.StationSpout - new Vector3(0f, PropModels.StationBottom, 0f)) * h;
                var drop = ArtKit.Part(PrimitiveType.Sphere, "Drip", root, spout, Vector3.one * 0.04f, ArtKit.Water, default, false);
                drop.gameObject.SetActive(false);
                var a = w.gameObject.AddComponent<PropAnim>();
                a.Init(PropAnim.Kind.Station, w, null);
                a.extra = drop;
                a.bounce = model.transform;
                a.dripFrom = spout + new Vector3(0f, -0.02f, 0f);
                a.dripTo = new Vector3(spout.x, (0.03f - PropModels.StationBottom) * h, spout.z);
                return;
            }
            ArtKit.Part(PrimitiveType.Cube, "Tub", root, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.5f, 0.72f), ArtKit.Sky);
            ArtKit.Part(PrimitiveType.Cube, "Rim", root, new Vector3(0f, 0.72f, 0f), new Vector3(1.18f, 0.08f, 0.8f), ArtKit.SkyLight);
            var water = ArtKit.Part(PrimitiveType.Cube, "Water", root, new Vector3(0f, 0.75f, 0.02f), new Vector3(1.02f, 0.02f, 0.6f), ArtKit.Water, default, false);
            ArtKit.Part(PrimitiveType.Sphere, "Drop", root, new Vector3(0f, 0.45f, 0.365f), new Vector3(0.13f, 0.19f, 0.03f), ArtKit.White, default, false);

            ArtKit.Part(PrimitiveType.Sphere, "DropTip", root, new Vector3(0f, 0.53f, 0.365f), new Vector3(0.06f, 0.1f, 0.03f), ArtKit.White, default, false);
            for (int i = 0; i < 4; i++)
                ArtKit.Part(PrimitiveType.Cylinder, "Foot", root, new Vector3(i % 2 == 0 ? -0.42f : 0.42f, 0.07f, i < 2 ? -0.24f : 0.24f),
                    new Vector3(0.15f, 0.14f, 0.15f), ArtKit.Sky);
            // 크림색 수도꼭지(아치) + 꽃 손잡이
            ArtKit.Part(PrimitiveType.Cylinder, "Pipe", root, new Vector3(0f, 0.92f, -0.32f), new Vector3(0.07f, 0.34f, 0.07f), ArtKit.Cream);
            ArtKit.Part(PrimitiveType.Cylinder, "Arch", root, new Vector3(0f, 1.08f, -0.22f), new Vector3(0.07f, 0.22f, 0.07f), ArtKit.Cream, new Vector3(90f, 0, 0));
            ArtKit.Part(PrimitiveType.Sphere, "Bend", root, new Vector3(0f, 1.08f, -0.32f), Vector3.one * 0.07f, ArtKit.Cream);
            ArtKit.Part(PrimitiveType.Cylinder, "Spout", root, new Vector3(0f, 1.04f, -0.11f), new Vector3(0.07f, 0.09f, 0.07f), ArtKit.Cream);
            ArtKit.Flower("Knob", root, new Vector3(0f, 0.86f, -0.28f), 0.1f, default, ArtKit.SkyLight);
            var drip = ArtKit.Part(PrimitiveType.Sphere, "Drip", root, new Vector3(0f, 0.98f, -0.11f), Vector3.one * 0.035f, ArtKit.Water, default, false);
            drip.gameObject.SetActive(false);
            var anim = w.gameObject.AddComponent<PropAnim>();
            anim.Init(PropAnim.Kind.Station, w, water);
            anim.extra = drip;
        }
    }

    /// <summary>작업 중인 화로의 불꽃, 세척대 물방울, 얼룩의 움직임을 표시한다.</summary>
    public class PropAnim : MonoBehaviour
    {
        public enum Kind { Stain, Furnace = 2, Station, Bounce }

        public Kind kind;
        public Interactable target;
        public Transform part;
        public Transform extra;
        [Tooltip("작업하는 동안 통통 튀는 3D 모델(없으면 안 함)")]
        public Transform bounce;
        public Vector3 dripFrom = new Vector3(0f, 0.98f, -0.11f), dripTo = new Vector3(0f, 0.76f, -0.11f);
        Vector3 bounceScale = Vector3.one;
        bool bounceReady;

        static PlayerInteractor player;
        static float nextFind;
        Vector3 partScale, partPos;
        float active, seed;

        public void Init(Kind k, Interactable t, Transform p)
        {
            kind = k;
            target = t;
            part = p;
            if (part != null) { partScale = part.localScale; partPos = part.localPosition; }
            seed = Random.value * 10f;
        }

        void Update()
        {
            if (player == null && Time.unscaledTime >= nextFind)
            {
                player = FindFirstObjectByType<PlayerInteractor>();
                nextFind = Time.unscaledTime + 1f;
            }
            bool working = player != null && player.Current == target;
            active = Mathf.MoveTowards(active, working ? 1f : 0f, Time.deltaTime * 6f);
            float t = Time.time + seed;

            switch (kind)
            {
                case Kind.Furnace: // 불꽃 무늬가 평소엔 살랑, 넣는 동안 크게 일렁
                    if (part == null) break;
                    float flick = 1f + Mathf.Sin(t * 3f) * 0.04f + (Mathf.Sin(t * 22f) * 0.12f + 0.15f) * active;
                    part.localScale = new Vector3(partScale.x * (1f - (flick - 1f) * 0.3f), partScale.y * flick, partScale.z);
                    break;

                case Kind.Station: // 물이 출렁이고, 세척 중에는 물방울이 떨어짐
                    if (part != null)
                        part.localPosition = partPos + Vector3.up * (Mathf.Sin(t * 2f) * 0.004f + Mathf.Sin(t * 14f) * 0.006f * active);
                    if (extra != null)
                    {
                        bool on = active > 0.05f;
                        if (extra.gameObject.activeSelf != on) extra.gameObject.SetActive(on);
                        if (on)
                        {
                            float fall = (t * 2.2f) % 1f;
                            extra.localPosition = Vector3.Lerp(dripFrom, dripTo, fall * fall);
                        }
                    }
                    break;

                case Kind.Bounce:
                    break;

                case Kind.Stain: // 닦는 동안 살짝 흔들림(줄어드는 건 Stain이 함)
                    if (active > 0f)
                        transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 20f) * 2f * active, 0f) * baseRot;
                    break;
            }
        }

        void LateUpdate()
        {
            if (bounce == null) return;
            if (!bounceReady) { bounceScale = bounce.localScale; bounceReady = true; }
            // 바닥에 붙은 채로 위아래로 늘었다 줄었다(작업 중일 때만)
            float w = Mathf.Sin((Time.time + seed) * 14f) * active;
            bounce.localScale = new Vector3(bounceScale.x * (1f - 0.03f * w), bounceScale.y * (1f + 0.06f * w), bounceScale.z * (1f - 0.03f * w));
        }

        Quaternion baseRot;
        void Start() { baseRot = transform.localRotation; }
    }
}
