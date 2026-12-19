using System.Collections.Generic;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 손에 드는 청소용품을 4면도(클린블룸_청소오브젝트_14종) 모양으로 다시 조립하고 움직인다.
    /// 단계(01 기본 / 02 1단계 / 03 2단계)는 기존 EquipmentVisual 그대로 상점 단계에 맞춰 바뀐다.
    ///   봉투  Bag_01 기본형 · Bag_02 꽃 조임쇠형 · Bag_03 밑면 보강형
    ///   걸레  Mop_01 스펀지형 · Mop_02 두 겹 패드형 · Mop_03 롤러형
    ///   분사기 물통(WaterTank)과 노즐(Nozzle)은 단계를 따로 적용
    /// 걸레 손잡이 "Stick", 패드(EquipmentVisual), 노즐 첫 도형(+Z가 분사 방향)은
    /// MopWipeEffect / WaterSprayEffect가 찾는 구조 그대로 둔다.
    /// </summary>
    public class ToolArt
    {
        readonly PlayerEquipment equipment;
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

        public static ToolArt Build(GameObject bag, GameObject mop, GameObject sprayer, PlayerEquipment eq)
        {
            ArtKit.UseTemplateFrom(bag);
            ArtKit.UseTemplateFrom(mop);
            ArtKit.UseTemplateFrom(sprayer);
            var art = new ToolArt(eq);
            if (bag != null) art.BuildBag(bag.transform);
            if (mop != null) art.BuildMop(mop.transform);
            if (sprayer != null) art.BuildSprayer(sprayer.transform);
            return art;
        }

        ToolArt(PlayerEquipment eq) { equipment = eq; }

        // ───────────────────────── 봉투 ─────────────────────────
        void BuildBag(Transform bag)
        {
            var knot = bag.Find("Knot");
            if (knot != null) knot.gameObject.SetActive(false);
            var vis = Find(bag, UpgradeType.Bag);
            if (vis == null) return;
            bagSway = vis.transform;
            bagHome = bagSway.localPosition;
            var lv = Levels(vis);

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
            trigger = Mathf.Lerp(trigger, pull, Mathf.Clamp01(dt * 20f));
            foreach (var t in triggers) if (t != null) t.localRotation = Quaternion.Euler(-trigger * 28f, 0f, 0f);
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
                    {
                        old.SetActive(false);
                        Object.Destroy(old);
                    }
            var lv = new Transform[3];
            vis.levelObjects = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                lv[i] = ArtKit.Group("Lv" + i, vis.transform);
                vis.levelObjects[i] = lv[i].gameObject;
            }
            return lv;
        }
    }
}
