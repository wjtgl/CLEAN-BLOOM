using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CleanBloom
{
    /// <summary>Blender 도구를 기존 업그레이드 단계에 연결한다. 모든 도구의 원점은 손이 쥐는 지점이다.</summary>
    sealed class ToolArt
    {
        const string Root = "Models/FirstPerson/";
        readonly List<(Material mat, Color clean)> cloth = new();
        readonly List<(Renderer part, Material material, ShadowCastingMode shadows, bool receive)> cupParts = new();
        readonly Dictionary<Color,Material> palette = new();
        readonly Shader shader;
        readonly Transform bag, trigger, stick, pad, handle, rollerA, rollerB;
        readonly EquipmentVisual nozzle;
        readonly Transform[] tips = new Transform[3];
        readonly PlayerEquipment equipment;
<<<<<<< HEAD
        Transform bagSway;
        Vector3 bagHome;
        readonly List<Transform> triggers = new List<Transform>();
        readonly List<Material> mopHeads = new List<Material>();
        readonly List<Color> mopHeadColors = new List<Color>();
        readonly List<Transform> rollers = new List<Transform>();
        readonly List<Transform> tanks = new List<Transform>();
        float trigger, swayVel, sway, lastDirt = -1f;
        Vector3 lastPos;
        bool started;
        bool handGrip;
        float externalTrigger = -1f;
        static readonly Color MintDark = new Color(0.40f, 0.76f, 0.58f);
        public const float MopStickTop = 0.05f;   // 손잡이 맨 위(쥐는 곳 바로 위)
        /// <summary>3D 모델(Art/Resources/Models/Props)로 그렸는지. 아니면 예전 도형.</summary>
        public bool BagModels, MopModels, SprayerModels;

        public static ToolArt Build(GameObject bag, GameObject mop, GameObject sprayer, PlayerEquipment eq) =>
            Build(bag, mop, sprayer, eq, false);

        /// <param name="handGrip">새 1인칭 방식: 도구의 원점 = 손이 쥐는 곳(걸레 손잡이 위쪽 / 분사기 목). 손이 도구를 움직임</param>
        public static ToolArt Build(GameObject bag, GameObject mop, GameObject sprayer, PlayerEquipment eq, bool handGrip,
            float stickLength = 0.62f, float nozzlePitch = 22f)
        {
            ArtKit.UseTemplateFrom(bag);
            ArtKit.UseTemplateFrom(mop);
            ArtKit.UseTemplateFrom(sprayer);
            var art = new ToolArt(eq) { handGrip = handGrip };
            if (bag != null) art.BuildBag(bag.transform);
            if (mop != null)
            {
                art.BuildMop(mop.transform);
                if (handGrip) art.MopForGrip(mop.transform, stickLength);
            }
            if (sprayer != null)
            {
                if (handGrip) art.BuildSprayerGrip(sprayer.transform, nozzlePitch);
                else art.BuildSprayer(sprayer.transform);
            }
            return art;
        }

        /// <summary>분사기 손잡이 당김(0~1)을 밖(손 애니메이션)에서 정한다.</summary>
        public void SetTrigger(float pull) => externalTrigger = Mathf.Clamp01(pull);

        ToolArt(PlayerEquipment eq) { equipment = eq; }
=======
        float fill, lastDirt = -1, swing, speed;
        public Transform Mouth { get; }
        public Transform Tip => tips[nozzle.previewLevel >= 0
            ? Mathf.Clamp(nozzle.previewLevel, 0, 2) : Mathf.Clamp(ShopSystem.Level(UpgradeType.Nozzle), 0, 2)];

        public ToolArt(GameObject sack, GameObject mop, GameObject spray, PlayerEquipment eq, Shader viewShader)
        {
            equipment = eq;
            shader = viewShader;
            ArtKit.UseTemplateFrom(sack);
            var bagModel = Load("Bag", sack);
            var mopModel = Load("Mop", mop);
            var sprayModel = Load("Spray", spray);
            var body = Mount(sack, UpgradeType.Bag, bagModel, "Bag");
            var head = Mount(mop, UpgradeType.Mop, mopModel, "Mop");
            Mount(spray, UpgradeType.WaterTank, sprayModel, "Bottle");
            nozzle = Mount(spray, UpgradeType.Nozzle, sprayModel, "Nozzle");

            Transform knot = sack.transform.Find("Knot");
            if (knot) knot.gameObject.SetActive(false);
            bag = body.transform;
            Mouth = ArtKit.Group("Opening", bag, new Vector3(.068f, -.002f, .004f));
            fill = Fill;
            pad = head.transform;
            pad.SetLocalPositionAndRotation(new Vector3(-.067f, -.144f, .298f), Quaternion.Euler(-31, -13, -8));
            var rollers = head.levelObjects[2].transform;
            rollerA = mopModel.Find("RollerA");
            rollerB = mopModel.Find("RollerB");
            rollerA.SetParent(rollers, false);
            rollerB.SetParent(rollers, false);
            trigger = sprayModel.Find("Trigger");
            trigger.SetParent(spray.transform, false);

            for (int i = 0; i < tips.Length; i++)
            {
                var spout = nozzle.levelObjects[i].transform;
                float length = spout.GetComponent<MeshFilter>().sharedMesh.bounds.max.z;
                tips[i] = ArtKit.Group("Outlet", spout, new Vector3(0, .062f, length));
            }

            Object.Destroy(bagModel.gameObject);
            Object.Destroy(mopModel.gameObject);
            Object.Destroy(sprayModel.gameObject);

            stick = mop.transform.Find("Stick");
            Finish(stick.GetComponent<Renderer>(), Paint(ArtKit.Yellow));
            var grip = ArtKit.Group("Grip", mop.transform);
            ArtKit.Part(PrimitiveType.Cylinder, "Rubber", grip, Vector3.zero,
                new Vector3(.034f,.14f,.034f), ArtKit.Green, default, false);
            ArtKit.Part(PrimitiveType.Sphere, "Cap", grip, Vector3.up*.07f,
                new Vector3(.036f,.029f,.036f), ArtKit.Teal, default, false);
            foreach (int sign in new[]{-1,1})
                ArtKit.Part(PrimitiveType.Cylinder, "Ring", grip, Vector3.up*(.062f*sign),
                    new Vector3(.037f,.009f,.037f), ArtKit.Cream, default, false);
            foreach (var r in grip.GetComponentsInChildren<Renderer>())
                Finish(r, Paint(r.sharedMaterial.color));
            handle = grip;
        }

        float Fill => equipment ? equipment.BagCount / (float)Mathf.Max(1,equipment.BagCapacity) : 0;
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9

        Transform Load(string file, GameObject parent)
        {
<<<<<<< HEAD
            var knot = bag.Find("Knot");
            if (knot != null) knot.gameObject.SetActive(false);
            var vis = Find(bag, UpgradeType.Bag);
            if (vis == null) return;
            bagSway = vis.transform;
            bagHome = bagSway.localPosition;
            var lv = Levels(vis);

            // 3D 봉투(Bag_01~03): 끈(목)이 봉투 원점 = 왼손이 쥐는 곳
            if (handGrip && PropModels.HasAll(PropModels.BagKey(0), PropModels.BagKey(1), PropModels.BagKey(2)))
            {
                for (int i = 0; i < 3; i++)
                    PropModels.Part(PropModels.BagKey(i), "Sack", lv[i], null, PropModels.BagGrip[i], PropModels.BagScale);
                vis.transform.localPosition = Vector3.zero;
                bagSway = null;
                BagModels = true;
                vis.Refresh();
                return;
            }

            // Bag_01 기본형: 주황 자루 + 노란 끈 + 위쪽 주름
            {
                var g = lv[0];
                Sack(g, new Vector3(0.13f, 0.15f, 0.12f), 0f);
                ArtKit.Part(PrimitiveType.Cylinder, "Tie", g, new Vector3(0f, 0.072f, 0f), new Vector3(0.042f, 0.012f, 0.042f), ArtKit.Yellow);
            }
            // Bag_02 꽃 조임쇠형: 더 둥근 자루 + 초록 띠 + 꽃 조임쇠
            {
                var g = lv[1];
                Sack(g, new Vector3(0.155f, 0.155f, 0.145f), -0.005f);
                ArtKit.Part(PrimitiveType.Cylinder, "Band", g, new Vector3(0f, -0.045f, 0f), new Vector3(0.152f, 0.008f, 0.142f), ArtKit.Mint);
                ArtKit.Part(PrimitiveType.Cylinder, "Cord", g, new Vector3(0f, 0.07f, 0f), new Vector3(0.046f, 0.01f, 0.046f), ArtKit.Teal);
                ArtKit.Flower("Clasp", g, new Vector3(0f, 0.068f, 0.026f), 0.034f);
            }
            // Bag_03 밑면 보강형: 큰 자루 + 청록 받침 + 노란 물결선 + 꽃 무늬
            {
                var g = lv[2];
                Sack(g, new Vector3(0.175f, 0.16f, 0.165f), 0f);
                ArtKit.Part(PrimitiveType.Cylinder, "Base", g, new Vector3(0f, -0.06f, 0f), new Vector3(0.168f, 0.04f, 0.158f), ArtKit.Teal);
                ArtKit.Part(PrimitiveType.Cylinder, "Wave", g, new Vector3(0f, -0.038f, 0f), new Vector3(0.172f, 0.006f, 0.162f), ArtKit.Yellow);
                ArtKit.Part(PrimitiveType.Cylinder, "Cord", g, new Vector3(0f, 0.072f, 0f), new Vector3(0.05f, 0.012f, 0.05f), ArtKit.Teal);
                ArtKit.Flower("Patch", g, new Vector3(0f, 0.005f, 0.083f), 0.05f);
                ArtKit.Part(PrimitiveType.Sphere, "LeafL", g, new Vector3(-0.03f, -0.012f, 0.08f), new Vector3(0.025f, 0.012f, 0.008f), ArtKit.Green, new Vector3(0, 0, 25f), false);
                ArtKit.Part(PrimitiveType.Sphere, "LeafR", g, new Vector3(0.03f, -0.012f, 0.08f), new Vector3(0.025f, 0.012f, 0.008f), ArtKit.Green, new Vector3(0, 0, -25f), false);
            }
            vis.Refresh();
            if (handGrip)
            {
                // 매듭이 봉투 원점(왼손이 쥐는 곳)에 오도록. 흔들림은 손 애니메이션이 봉투 전체를 돌려서 표현
                vis.transform.localPosition = new Vector3(0f, -0.09f, 0f);
                bagSway = null;
            }
        }

        static void Sack(Transform g, Vector3 size, float y)
        {
            ArtKit.Part(PrimitiveType.Sphere, "Sack", g, new Vector3(0f, y, 0f), size, ArtKit.Orange);
            ArtKit.Part(PrimitiveType.Cylinder, "Neck", g, new Vector3(0f, y + size.y * 0.47f, 0f), new Vector3(0.032f, 0.03f, 0.032f), ArtKit.OrangeDeep);
            // 묶은 윗부분 주름(4갈래)
            for (int i = 0; i < 4; i++)
                ArtKit.Part(PrimitiveType.Sphere, "Frill", g, new Vector3(0f, y + size.y * 0.6f, 0f), new Vector3(0.022f, 0.035f, 0.012f), ArtKit.Orange,
                    new Vector3(0f, i * 45f, (i % 2 == 0 ? 20f : -20f)), false);
        }

        // ───────────────────────── 걸레 ─────────────────────────
        void BuildMop(Transform mop)
        {
            var stick = mop.Find("Stick");
            if (stick != null)
            {
                var r = stick.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = ArtKit.Mat(ArtKit.Yellow);
                var s = stick.localScale;
                stick.localScale = new Vector3(s.x * 0.75f, s.y, s.z * 0.75f);
            }
            var vis = Find(mop, UpgradeType.Mop);
            if (vis == null) return;
            var lv = Levels(vis);

            // Mop_01 스펀지형: 민트 스펀지 + 초록 받침
            {
                var g = lv[0];
                Head(g, ArtKit.MintLight, new Vector3(0.13f, 0.028f, 0.05f));
                ArtKit.Part(PrimitiveType.Cube, "Holder", g, new Vector3(0f, 0.022f, 0f), new Vector3(0.12f, 0.016f, 0.03f), ArtKit.Green);
                ArtKit.Part(PrimitiveType.Cylinder, "Joint", g, new Vector3(0f, 0.04f, 0f), new Vector3(0.018f, 0.025f, 0.018f), ArtKit.Yellow);
            }
            // Mop_02 두 겹 패드형: 크림 + 민트 두 겹 + 청록 받침 + 꽃
            {
                var g = lv[1];
                Head(g, ArtKit.Mint, new Vector3(0.15f, 0.02f, 0.06f));
                ArtKit.Part(PrimitiveType.Cube, "Layer2", g, new Vector3(0f, 0.018f, 0f), new Vector3(0.148f, 0.016f, 0.058f), ArtKit.Cream);
                ArtKit.Part(PrimitiveType.Cube, "Holder", g, new Vector3(0f, 0.034f, 0f), new Vector3(0.13f, 0.016f, 0.034f), ArtKit.Teal);
                ArtKit.Flower("Badge", g, new Vector3(0f, 0.036f, 0.018f), 0.022f, new Vector3(-60f, 0f, 0f));
                ArtKit.Part(PrimitiveType.Cylinder, "Joint", g, new Vector3(0f, 0.052f, 0f), new Vector3(0.02f, 0.025f, 0.02f), ArtKit.Yellow);
            }
            // Mop_03 롤러형: 청록 몸통 + 민트 롤러 2개 + 노란 레버 + 꽃
            {
                var g = lv[2];
                Head(g, ArtKit.Mint, new Vector3(0.155f, 0.022f, 0.07f));
                for (int i = 0; i < 2; i++)
                {
                    var roll = ArtKit.Group("Roller" + i, g, new Vector3(0f, 0.004f, i == 0 ? 0.03f : -0.03f));
                    ArtKit.Part(PrimitiveType.Cylinder, "Roll", roll, Vector3.zero, new Vector3(0.034f, 0.15f, 0.034f), ArtKit.MintLight, new Vector3(0, 0, 90f));
                    ArtKit.Part(PrimitiveType.Cube, "Stripe", roll, new Vector3(0f, 0.017f, 0f), new Vector3(0.15f, 0.004f, 0.008f), ArtKit.Green, default, false);
                    rollers.Add(roll);
                }
                ArtKit.Part(PrimitiveType.Cube, "Body", g, new Vector3(0f, 0.03f, 0f), new Vector3(0.12f, 0.03f, 0.05f), ArtKit.Teal);
                ArtKit.Flower("Badge", g, new Vector3(0f, 0.03f, 0.026f), 0.026f);
                ArtKit.Part(PrimitiveType.Cube, "Lever", g, new Vector3(0.035f, 0.06f, -0.01f), new Vector3(0.01f, 0.05f, 0.012f), ArtKit.Yellow, new Vector3(0, 0, -20f));
                ArtKit.Part(PrimitiveType.Cylinder, "Joint", g, new Vector3(0f, 0.055f, 0f), new Vector3(0.022f, 0.03f, 0.022f), ArtKit.Yellow);
            }
            vis.Refresh();
        }

        /// <summary>
        /// 새 1인칭 방식의 걸레: 원점 = 손이 쥐는 곳. 손잡이는 그 아래로 길게(stickLength), 맨 위에 민트 손잡이,
        /// 패드는 손잡이 끝. MopWipeEffect는 이 자리를 '집'으로 기억한다.
        /// </summary>
        void MopForGrip(Transform mop, float len)
        {
            if (PropModels.HasAll(PropModels.MopKey(0), PropModels.MopKey(1), PropModels.MopKey(2)))
            {
                MopFromModels(mop, len);
                return;
            }
            const float top = MopStickTop;
            var stick = mop.Find("Stick");
            if (stick != null)
            {
                stick.localRotation = Quaternion.identity;
                stick.localPosition = new Vector3(0f, top - len * 0.5f, 0f);
                stick.localScale = new Vector3(0.026f, len * 0.5f, 0.026f);   // 원기둥 높이 2 → 반
            }
            ArtKit.Part(PrimitiveType.Cylinder, "GripSleeve", mop, new Vector3(0f, top - 0.045f, 0f), new Vector3(0.031f, 0.07f, 0.031f), ArtKit.Mint);
            for (int i = 0; i < 3; i++)
                ArtKit.Part(PrimitiveType.Cylinder, "GripRing", mop, new Vector3(0f, top - 0.02f - i * 0.022f, 0f), new Vector3(0.034f, 0.006f, 0.034f), MintDark);
            ArtKit.Part(PrimitiveType.Sphere, "Cap", mop, new Vector3(0f, top + 0.002f, 0f), new Vector3(0.03f, 0.02f, 0.03f), ArtKit.Mint);
            var vis = Find(mop, UpgradeType.Mop);
            if (vis != null)
            {
                vis.transform.localPosition = new Vector3(0f, top - len - 0.012f, 0f);
                vis.transform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// 3D 걸레(Mop_01~03)를 잘라서 쓴다: 손이 쥐는 윗부분(단계마다 손잡이 모양이 다름)은 손에 붙고,
        /// 패드는 EquipmentVisual(패드)에 들어가 MopWipeEffect가 바닥으로 뻗는다. 그 사이는 늘어나는 노란 손잡이.
        /// </summary>
        void MopFromModels(Transform mop, float len)
        {
            float s = PropModels.MopScale;
            const float stickTop = -0.04f;
            float stickBottom = -len + 0.045f;
            var stick = mop.Find("Stick");
            if (stick != null)
            {
                stick.localRotation = Quaternion.identity;
                stick.localPosition = new Vector3(0f, (stickTop + stickBottom) * 0.5f, 0f);
                stick.localScale = new Vector3(PropModels.StickRadius * 2f, (stickTop - stickBottom) * 0.5f, PropModels.StickRadius * 2f);
                var r = stick.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = ArtKit.Mat(PropModels.StickColor);
            }
            var vis = Find(mop, UpgradeType.Mop);
            if (vis != null)
            {
                vis.transform.localPosition = new Vector3(0f, -len, 0f);
                vis.transform.localRotation = Quaternion.identity;
                vis.transform.localScale = Vector3.one;
                var lv = Levels(vis);
                mopHeads.Clear(); mopHeadColors.Clear(); rollers.Clear();
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    var pad = PropModels.Part(PropModels.MopKey(i), "Pad", lv[i], c => c.y < PropModels.MopPadCut[k], PropModels.MopPadCenter[i], s);
                    if (pad == null) continue;
                    var mr = pad.GetComponent<MeshRenderer>();
                    var inst = new Material(mr.sharedMaterial);   // 더러워지는 색은 패드마다 따로
                    mr.sharedMaterial = inst;
                    mopHeads.Add(inst);
                    mopHeadColors.Add(Color.white);
                }
                vis.Refresh();
            }
            var topRoot = new GameObject("MopTop_Visual").transform;
            topRoot.gameObject.layer = mop.gameObject.layer;
            topRoot.SetParent(mop, false);
            topRoot.SetAsLastSibling();   // MopWipeEffect는 첫 번째 EquipmentVisual(패드)을 찾으므로 맨 뒤에
            var ev = topRoot.gameObject.AddComponent<EquipmentVisual>();
            ev.type = UpgradeType.Mop;
            var tops = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var g = ArtKit.Group("Lv" + i, topRoot);
                PropModels.Part(PropModels.MopKey(i), "Top", g, c => c.y > PropModels.MopTopCut[k], PropModels.MopGrip[i], s);
                tops[i] = g.gameObject;
            }
            ev.levelObjects = tops;
            ev.Refresh();
            MopModels = true;
        }

        /// <summary>
        /// 3D 분사기(Sprinkler_01~03)를 물통 / 머리로 잘라서, 물통 단계와 노즐 단계를 따로 바꿀 수 있게 한다.
        /// 단계마다 뚜껑 굵기가 같아지도록 크기를 맞추고, 원점 = 손이 쥐는 뚜껑 중심.
        /// </summary>
        void SprayerFromModels(Transform sprayer)
        {
            var tank = Find(sprayer, UpgradeType.WaterTank);
            if (tank != null)
            {
                tank.transform.localPosition = Vector3.zero;
                tank.transform.localRotation = Quaternion.identity;
                tank.transform.localScale = Vector3.one;
                var lv = Levels(tank);
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    tanks.Add(lv[i]);
                    PropModels.Part(PropModels.SprayKey(i), "Bottle", lv[i], c => !PropModels.IsSprayHead(k, c), PropModels.SprayGrip[i], PropModels.SprayScale(i));
                }
                tank.Refresh();
            }
            var nozzle = Find(sprayer, UpgradeType.Nozzle);
            if (nozzle != null)
            {
                float top = 0f;
                for (int i = 0; i < 3; i++) top += (PropModels.SprayCut[i] - PropModels.SprayGrip[i].y) * PropModels.SprayScale(i);
                nozzle.transform.localPosition = new Vector3(0f, top / 3f, 0f);
                nozzle.transform.localRotation = Quaternion.identity;
                nozzle.transform.localScale = Vector3.one;
                var lv = Levels(nozzle);
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    float sc = PropModels.SprayScale(i);
                    var o = new Vector3(PropModels.SprayGrip[i].x, PropModels.SprayCut[i], PropModels.SprayGrip[i].z);
                    // 첫 도형 = 물이 나가는 곳 표시(보이지 않음). WaterSprayEffect가 이 상자의 앞면에서 물을 뿜는다
                    var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var col = tip.GetComponent<Collider>();
                    if (col != null) Object.DestroyImmediate(col);
                    tip.name = "Tip";
                    tip.layer = lv[i].gameObject.layer;
                    tip.transform.SetParent(lv[i], false);
                    tip.transform.localScale = Vector3.one * 0.01f;
                    tip.transform.localPosition = (PropModels.SprayTip[i] - o) * sc - new Vector3(0f, 0f, 0.005f);
                    tip.GetComponent<Renderer>().enabled = false;
                    PropModels.Part(PropModels.SprayKey(i), "Head", lv[i], c => PropModels.IsSprayHead(k, c), o, sc);
                }
                nozzle.Refresh();
            }
            SprayerModels = true;
        }

        void Head(Transform g, Color c, Vector3 size)
        {
            // 첫 번째 도형 = 패드 바닥면(MopWipeEffect가 높이를 재는 기준)
            var head = ArtKit.Part(PrimitiveType.Cube, "Head", g, Vector3.zero, size, c);
            var r = head.GetComponent<Renderer>();
            var m = new Material(r.sharedMaterial); // 더러워질수록 색이 바뀌므로 개별 재질
            r.sharedMaterial = m;
            mopHeads.Add(m);
            mopHeadColors.Add(c);
        }

        // ───────────────────────── 분사기 ─────────────────────────
        void BuildSprayer(Transform sprayer)
        {
            var tank = Find(sprayer, UpgradeType.WaterTank);
            if (tank != null)
            {
                var lv = Levels(tank);
                // Sprinkler_01: 물방울 모양 하늘색 물통
                Bottle(lv[0], false, false);
                // Sprinkler_02: + 민트 받침, 노란 목
                Bottle(lv[1], true, false);
                // Sprinkler_03: 세로 홈 물통 + 청록 받침
                Bottle(lv[2], true, true);
                tank.Refresh();
            }
            var nozzle = Find(sprayer, UpgradeType.Nozzle);
            if (nozzle != null)
            {
                var lv = Levels(nozzle);
                for (int i = 0; i < 3; i++) Trigger(lv[i], i);
                nozzle.Refresh();
            }
        }

        /// <summary>
        /// 새 1인칭 방식의 분사기(Sprinkler 4면도 모양). 원점 = 손이 쥐는 목(민트 뚜껑).
        /// 물통은 아래로, 머리(노즐·손잡이)는 위로. 머리는 권총 손잡이처럼 앞으로 숙임(nozzlePitch).
        /// </summary>
        void BuildSprayerGrip(Transform sprayer, float nozzlePitch)
        {
            if (PropModels.HasAll(PropModels.SprayKey(0), PropModels.SprayKey(1), PropModels.SprayKey(2)))
            {
                SprayerFromModels(sprayer);
                return;
            }
            var tank = Find(sprayer, UpgradeType.WaterTank);
            if (tank != null)
            {
                tank.transform.localPosition = Vector3.zero;
                tank.transform.localRotation = Quaternion.identity;
                var lv = Levels(tank);
                for (int i = 0; i < 3; i++) Bottle2(lv[i], i);
                tank.Refresh();
            }
            var nozzle = Find(sprayer, UpgradeType.Nozzle);
            if (nozzle != null)
            {
                nozzle.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                nozzle.transform.localRotation = Quaternion.Euler(nozzlePitch, 0f, 0f);
                var lv = Levels(nozzle);
                for (int i = 0; i < 3; i++) Head2(lv[i], i);
                nozzle.Refresh();
            }
        }

        void Bottle2(Transform g, int level)
        {
            tanks.Add(g);
            ArtKit.Part(PrimitiveType.Cylinder, "Collar", g, Vector3.zero, new Vector3(0.036f, 0.02f, 0.036f), ArtKit.Mint);
            ArtKit.Part(PrimitiveType.Cylinder, "Lip", g, new Vector3(0f, 0.008f, 0f), new Vector3(0.038f, 0.005f, 0.038f), MintDark);
            ArtKit.Part(PrimitiveType.Cylinder, "Neck", g, new Vector3(0f, -0.016f, 0f), new Vector3(0.028f, 0.014f, 0.028f), ArtKit.SkyLight);
            ArtKit.Part(PrimitiveType.Sphere, "Shoulder", g, new Vector3(0f, -0.042f, 0f), new Vector3(0.06f, 0.05f, 0.06f), ArtKit.SkyLight);
            ArtKit.Part(PrimitiveType.Sphere, "Belly", g, new Vector3(0f, -0.088f, 0f), new Vector3(0.092f, 0.1f, 0.092f), ArtKit.SkyLight);
            ArtKit.Part(PrimitiveType.Cylinder, "Water", g, new Vector3(0f, -0.1f, 0f), new Vector3(0.089f, 0.05f, 0.089f), ArtKit.Water);
            ArtKit.Part(PrimitiveType.Sphere, "Drop", g, new Vector3(0f, -0.088f, 0.046f), new Vector3(0.022f, 0.03f, 0.006f), ArtKit.White, default, false);
            ArtKit.Part(PrimitiveType.Sphere, "DropTip", g, new Vector3(0f, -0.074f, 0.044f), new Vector3(0.012f, 0.018f, 0.006f), ArtKit.White, default, false);
            if (level >= 1)
            {
                ArtKit.Part(PrimitiveType.Cylinder, "BaseRing", g, new Vector3(0f, -0.13f, 0f), new Vector3(0.07f, 0.012f, 0.07f), level == 2 ? ArtKit.Teal : ArtKit.Mint);
                ArtKit.Part(PrimitiveType.Cylinder, "Collar2", g, Vector3.zero, new Vector3(0.038f, 0.012f, 0.038f), ArtKit.Yellow);
            }
            if (level == 2)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    ArtKit.Part(PrimitiveType.Cylinder, "Rib", g, new Vector3(Mathf.Sin(a) * 0.043f, -0.092f, Mathf.Cos(a) * 0.043f),
                        new Vector3(0.008f, 0.07f, 0.008f), ArtKit.Sky, default, false);
                }
        }

        void Head2(Transform g, int level)
        {
            // 첫 번째 도형 = 분사구(+Z 앞면에서 물이 나감, WaterSprayEffect 기준)
            ArtKit.Part(PrimitiveType.Cube, "Tip", g, new Vector3(0f, 0.026f, 0.074f), new Vector3(0.014f, 0.014f, 0.02f), MintDark);
            var col = level == 2 ? ArtKit.MintLight : ArtKit.Mint;
            ArtKit.Part(PrimitiveType.Cube, "Head", g, new Vector3(0f, 0.021f, 0.012f), new Vector3(0.032f, 0.036f, 0.06f), col);
            ArtKit.Part(PrimitiveType.Sphere, "Hump", g, new Vector3(0f, 0.025f, -0.016f), new Vector3(0.034f, 0.044f, 0.036f), col);
            ArtKit.Part(PrimitiveType.Cube, "Shroud", g, new Vector3(0f, 0.027f, 0.05f), new Vector3(0.026f, 0.024f, 0.04f), col);
            var pivot = ArtKit.Group("TriggerPivot", g, new Vector3(0f, 0.009f, 0.046f));
            ArtKit.Part(PrimitiveType.Cube, "Trigger", pivot, new Vector3(0f, -0.016f, 0.004f), new Vector3(0.011f, 0.034f, 0.012f), ArtKit.Yellow, new Vector3(-18f, 0, 0));
            ArtKit.Part(PrimitiveType.Cube, "Foot", pivot, new Vector3(0f, -0.033f, 0.012f), new Vector3(0.011f, 0.012f, 0.016f), ArtKit.Yellow, new Vector3(-50f, 0, 0));
            triggers.Add(pivot);
            if (level == 0)
                ArtKit.Part(PrimitiveType.Cylinder, "Cap", g, new Vector3(0f, 0.026f, 0.084f), new Vector3(0.022f, 0.01f, 0.022f), ArtKit.Yellow, new Vector3(90f, 0, 0));
            else if (level == 1)
            {
                ArtKit.Part(PrimitiveType.Cylinder, "Disc", g, new Vector3(0f, 0.026f, 0.085f), new Vector3(0.032f, 0.01f, 0.032f), ArtKit.Yellow, new Vector3(90f, 0, 0));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    ArtKit.Part(PrimitiveType.Sphere, "Hole", g, new Vector3(Mathf.Sin(a) * 0.008f, 0.026f + Mathf.Cos(a) * 0.008f, 0.09f),
                        Vector3.one * 0.005f, ArtKit.Teal, default, false);
                }
            }
            else
                ArtKit.Flower("Shower", g, new Vector3(0f, 0.026f, 0.088f), 0.046f);
        }

        void Bottle(Transform g, bool baseRing, bool fluted)
        {
            var body = ArtKit.Group("Body", g);
            tanks.Add(body);
            ArtKit.Part(PrimitiveType.Sphere, "Belly", body, new Vector3(0f, -0.03f, 0f), new Vector3(0.08f, 0.1f, 0.08f), ArtKit.SkyLight);
            ArtKit.Part(PrimitiveType.Cylinder, "Shoulder", body, new Vector3(0f, 0.025f, 0f), new Vector3(0.05f, 0.05f, 0.05f), ArtKit.SkyLight);
            ArtKit.Part(PrimitiveType.Cylinder, "Water", body, new Vector3(0f, -0.04f, 0f), new Vector3(0.074f, 0.05f, 0.074f), ArtKit.Water);
            ArtKit.Part(PrimitiveType.Sphere, "Drop", body, new Vector3(0f, -0.03f, 0.04f), new Vector3(0.018f, 0.026f, 0.006f), ArtKit.White, default, false);
            ArtKit.Part(PrimitiveType.Cylinder, "Collar", body, new Vector3(0f, 0.055f, 0f), new Vector3(0.042f, 0.014f, 0.042f), baseRing ? ArtKit.Yellow : ArtKit.Mint);
            if (baseRing)
                ArtKit.Part(PrimitiveType.Cylinder, "BaseRing", body, new Vector3(0f, -0.075f, 0f), new Vector3(0.07f, 0.014f, 0.07f), fluted ? ArtKit.Teal : ArtKit.Mint);
            if (fluted)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    ArtKit.Part(PrimitiveType.Cylinder, "Rib", body, new Vector3(Mathf.Sin(a) * 0.037f, -0.03f, Mathf.Cos(a) * 0.037f),
                        new Vector3(0.008f, 0.08f, 0.008f), ArtKit.Sky, default, false);
                }
        }

        void Trigger(Transform g, int level)
        {
            // 첫 번째 도형 = 분사구(+Z 앞면에서 물이 나감, WaterSprayEffect 기준)
            float len = 0.03f + level * 0.012f;
            ArtKit.Part(PrimitiveType.Cube, "Tip", g, new Vector3(0f, 0f, len * 0.5f - 0.01f), new Vector3(0.014f, 0.014f, len), ArtKit.Mint);
            var headCol = level == 2 ? ArtKit.MintLight : ArtKit.Mint;
            ArtKit.Part(PrimitiveType.Cube, "Head", g, new Vector3(0f, -0.006f, -0.035f), new Vector3(0.036f, 0.04f, 0.075f), headCol);
            ArtKit.Part(PrimitiveType.Cylinder, "Neck", g, new Vector3(0f, -0.04f, -0.06f), new Vector3(0.03f, 0.03f, 0.03f), ArtKit.Mint);
            var pivot = ArtKit.Group("TriggerPivot", g, new Vector3(0f, -0.022f, -0.005f));
            ArtKit.Part(PrimitiveType.Cube, "Trigger", pivot, new Vector3(0f, -0.022f, 0f), new Vector3(0.012f, 0.045f, 0.016f), ArtKit.Yellow, new Vector3(-15f, 0, 0));
            triggers.Add(pivot);

            float tz = len - 0.01f;
            if (level == 1) // 다공 노즐: 둥근 판 + 구멍
            {
                ArtKit.Part(PrimitiveType.Cylinder, "Disc", g, new Vector3(0f, 0f, tz), new Vector3(0.03f, 0.008f, 0.03f), ArtKit.Yellow, new Vector3(90f, 0, 0));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    ArtKit.Part(PrimitiveType.Sphere, "Hole", g, new Vector3(Mathf.Sin(a) * 0.008f, Mathf.Cos(a) * 0.008f, tz + 0.004f),
                        Vector3.one * 0.005f, ArtKit.Teal, default, false);
                }
            }
            else if (level == 2) // 꽃 모양 샤워 노즐
                ArtKit.Flower("Shower", g, new Vector3(0f, 0f, tz + 0.002f), 0.04f);
            else
                ArtKit.Part(PrimitiveType.Cylinder, "Ring", g, new Vector3(0f, 0f, tz), new Vector3(0.02f, 0.006f, 0.02f), ArtKit.Yellow, new Vector3(90f, 0, 0));
        }

        // ───────────────────────── 움직임 ─────────────────────────
        /// <summary>ToolHolder.LateUpdate에서 매 프레임. work = 지금 하는 작업 도구(없으면 null), wave = 작업 박자(-1~1).</summary>
        public void Animate(ToolKind? work, float wave, Transform holder)
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);

            // 봉투: 걸을 때 흔들리는 추. 쓰레기를 넣는 순간 출렁
            if (bagSway != null)
            {
                Vector3 pos = holder.position;
                if (!started) { lastPos = pos; started = true; }
                Vector3 v = (pos - lastPos) / dt;
                lastPos = pos;
                float push = Vector3.Dot(v, holder.right) * 6f + Vector3.Dot(v, holder.forward) * 3f;
                if (work == ToolKind.Hand || work == ToolKind.Furnace) push += wave * 25f;
                swayVel += (-sway * 60f - swayVel * 6f + Mathf.Clamp(push, -60f, 60f) * 3f) * dt;
                sway = Mathf.Clamp(sway + swayVel * dt, -25f, 25f);
                var q = Quaternion.Euler(sway * 0.4f, 0f, -sway);
                bagSway.localRotation = q;
                // 매듭(위쪽)을 축으로 흔들리게: 회전한 만큼 위치를 되돌림
                Vector3 top = new Vector3(0f, 0.085f, 0f);
                bagSway.localPosition = bagHome + top - q * top;
            }

            // 분사기: 손잡이 당기기 + 물통이 살짝 눌림
            float pull = work == ToolKind.Spray ? Mathf.Abs(wave) : 0f;
            if (externalTrigger >= 0f) trigger = externalTrigger;          // 손 애니메이션이 정한 값
            else trigger = Mathf.Lerp(trigger, pull, Mathf.Clamp01(dt * 20f));
            float trigAngle = handGrip ? 30f : 28f;
            foreach (var t in triggers) if (t != null) t.localRotation = Quaternion.Euler(-trigger * trigAngle, 0f, 0f);
            foreach (var t in tanks)
                if (t != null) t.localScale = new Vector3(1f + trigger * 0.04f, 1f - trigger * 0.05f, 1f + trigger * 0.04f);

            // 걸레 롤러: 닦는 동안 굴러감
            if (work == ToolKind.Mop)
                foreach (var r in rollers) if (r != null) r.localRotation *= Quaternion.Euler(wave * 600f * dt, 0f, 0f);

            // 걸레 패드: 더러워질수록 갈색으로
            if (equipment != null && equipment.MopCapacity > 0)
            {
                float dirt = (float)equipment.MopDirt / equipment.MopCapacity;
                if (!Mathf.Approximately(dirt, lastDirt))
                {
                    lastDirt = dirt;
                    for (int i = 0; i < mopHeads.Count; i++)
                        if (mopHeads[i] != null)
                        {
                            var c = Color.Lerp(mopHeadColors[i], new Color(0.62f, 0.45f, 0.3f), dirt * 0.85f);
                            var m = mopHeads[i];
                            m.color = c;
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                        }
                }
            }
        }

        // ───────────────────────── 도움 ─────────────────────────
        static EquipmentVisual Find(Transform root, UpgradeType type)
        {
            foreach (var v in root.GetComponentsInChildren<EquipmentVisual>(true))
                if (v.type == type) return v;
            return null;
        }

        /// <summary>예전 단계 도형을 치우고 빈 단계 그룹 3개를 만든다.</summary>
        static Transform[] Levels(EquipmentVisual vis)
        {
            if (vis.levelObjects != null)
                foreach (var old in vis.levelObjects)
                    if (old != null)
=======
            var model = Object.Instantiate(Resources.Load<GameObject>(Root + file), parent.transform, false);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var slots = r.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    string label = slots[i].name;
                    if (!ColorUtility.TryParseHtmlString("#" + label.Substring(label.IndexOf('_') + 1), out var c)) continue;
                    var mat = Paint(c);
                    if (label.StartsWith("PAD_"))
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
                    {
                        mat = new Material(mat);
                        cloth.Add((mat,c));
                    }
                    slots[i] = mat;
                }
                r.sharedMaterials = slots;
                Finish(r, null);
            }
            return model.transform;
        }

        Material Paint(Color c)
        {
            if (!palette.TryGetValue(c, out var m))
            {
                m = new Material(shader) { color = c, name = "Tool " + ColorUtility.ToHtmlStringRGB(c) };
                palette.Add(c, m);
            }
            return m;
        }

        static void Finish(Renderer r, Material mat)
        {
            if (mat) r.sharedMaterial = mat;
            r.receiveShadows = false;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static EquipmentVisual Mount(GameObject tool, UpgradeType type, Transform source, string prefix)
        {
            foreach (var vis in tool.GetComponentsInChildren<EquipmentVisual>(true))
            {
                if (vis.type != type) continue;
                foreach (var old in vis.levelObjects)
                    if (old) { old.SetActive(false); Object.Destroy(old); }
                vis.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                vis.levelObjects = new GameObject[3];
                for (int i = 0; i < 3; i++)
                {
                    var level = source.Find(prefix+i);
                    level.SetParent(vis.transform, false);
                    vis.levelObjects[i] = level.gameObject;
                }
                vis.Refresh();
                return vis;
            }
            throw new MissingComponentException("Missing EquipmentVisual " + type);
        }

        public void Receive() => speed = -85f;

        // 손과 같은 깊이로 그려야 컵 앞뒤로 손가락이 나뉘어 보인다.
        public void HoldCup(Transform cup)
        {
            foreach (var part in cup.GetComponentsInChildren<MeshRenderer>())
            {
                var material = part.sharedMaterial;
                cupParts.Add((part, material, part.shadowCastingMode, part.receiveShadows));
                Finish(part, Paint(material.color));
            }
        }

        public void ReleaseCup()
        {
            foreach (var (part, material, shadows, receive) in cupParts)
            {
                if (!part) continue;
                part.sharedMaterial = material;
                part.shadowCastingMode = shadows;
                part.receiveShadows = receive;
            }
            cupParts.Clear();
        }

        public void Carry(float dt, float stride, float pitch, float pour)
        {
            // 입구에 무게를 걸어 손을 중심으로만 흔들린다.
            float step = Mathf.Min(dt, .05f);
            speed += ((stride*5f - swing)*68f - speed*10f)*step;
            swing = Mathf.Clamp(swing + speed*step, -14f,14f);
            fill = Mathf.Lerp(fill, Fill, 1-Mathf.Exp(-9*dt));
            bag.localScale = Vector3.one * Mathf.Lerp(.84f, .995f, fill);
            bag.localRotation = Quaternion.Euler(-12 + pitch + pour*118, 4, swing - 7*pour);
        }

        public void Squeeze(float pull) => trigger.localRotation = Quaternion.Euler(5f + 20f*pull,0,0);

        public Vector3 FitShaft(float stroke)
        {
            Vector3 joint = pad.TransformPoint(Vector3.up*.055f);
            Vector3 axis = (handle.position-joint).normalized;
            Vector3 cap = handle.position + axis*.068f;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.up,axis);
            stick.SetPositionAndRotation((cap+joint)*.5f, tilt);
            stick.localScale = new Vector3(.021f,Vector3.Distance(cap,joint)*.5f,.021f);
            handle.rotation = tilt;
            rollerA.localRotation = rollerB.localRotation = Quaternion.Euler(250*stroke,0,0);

            float dirt = equipment ? equipment.MopDirt / (float)Mathf.Max(1,equipment.MopCapacity) : 0;
            if (!Mathf.Approximately(dirt,lastDirt))
            {
                lastDirt = dirt;
                foreach (var part in cloth)
                    part.mat.color = Color.Lerp(part.clean, new Color(.62f,.45f,.3f), dirt*.85f);
            }
            return axis;
        }

        public void Dispose()
        {
            foreach (var part in cloth) Object.Destroy(part.mat);
            foreach (var mat in palette.Values) Object.Destroy(mat);
        }
    }
}
