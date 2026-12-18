using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>
    /// 아이콘과 칸(점)만으로 상태를 보여 주는 칸 줄. template(꺼진 Image)를 복제해 쓴다.
    /// </summary>
    [Serializable]
    public class PipRow
    {
        public RectTransform container;
        public Image template;
        readonly List<Image> pips = new List<Image>();

        public void Set(int count, int filled, Color on, Color off)
        {
            if (container == null || template == null) return;
            while (pips.Count < count)
            {
                var img = UnityEngine.Object.Instantiate(template, container);
                img.gameObject.SetActive(true);
                pips.Add(img);
            }
            for (int i = 0; i < pips.Count; i++)
            {
                bool show = i < count;
                if (pips[i].gameObject.activeSelf != show) pips[i].gameObject.SetActive(show);
                if (show) pips[i].color = i < filled ? on : off;
            }
        }
    }

    /// <summary>
    /// 글자 없는 플레이 화면.
    /// 왼쪽 위: 청소한 양(점) + 바닥 완료 체크 / 오른쪽 위: 5조각 시계 /
    /// 아래: 봉투·걸레·물통 아이콘과 칸, 지금 쓸 도구에만 진한 테두리 /
    /// 가운데: 조준점, 작업 원, 조준한 대상의 도구 아이콘, 필요한 시설 아이콘 깜박임.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public PlayerEquipment equipment;
        public PlayerInteractor interactor;

        [Header("진행도")]
        public PipRow progressPips;
        public Image floorCheck;

        [Header("시계 (Art/UI/Timer)")]
        public RectTransform timerRoot;
        public Image timerFill;          // 게이지: Filled / Radial 360 / Origin Top / Clockwise
        public Text timerText;           // 가운데 숫자 MM:SS
        public Image timerOffIcon;       // 이어하기(시계 없음) 때 표시
        public Sprite gaugeMint, gaugeYellow, gaugeOrange, gaugeCoral;

        [Header("장비 칸")]
        public RectTransform bagGroup, mopGroup, waterGroup;
        public Graphic bagFrame, mopFrame, waterFrame;
        public PipRow bagPips, mopPips, waterPips;

        [Header("가운데")]
        public Image workRing;
        public Image toolHintIcon;
        public Image needIcon;

        [Header("아이콘")]
        public Sprite handIcon, mopIcon, sprayIcon, flameIcon, dropIcon, checkIcon, bagIcon, pauseIcon;

        [Header("색")]
        public Color doneColor = new Color(0.55f, 0.95f, 0.8f);
        public Color emptyColor = new Color(1f, 1f, 1f, 0.25f);
        public Color bagColor = new Color(1f, 0.6f, 0.2f);
        public Color dirtyColor = new Color(0.55f, 0.35f, 0.2f);
        public Color cleanColor = new Color(0.6f, 0.95f, 0.85f);
        public Color waterColor = new Color(0.4f, 0.7f, 1f);
        public Color timerColor = new Color(0.55f, 0.95f, 0.8f);
        public Color timerWarnColor = new Color(1f, 0.6f, 0.25f);
        public Color frameIdle = new Color(1f, 1f, 1f, 0.12f);
        public Color frameActive = new Color(1f, 0.85f, 0.3f, 1f);
        public Color flameColor = new Color(1f, 0.55f, 0.2f);
        public Color dropColor = new Color(0.4f, 0.7f, 1f);

        float needTimer;
        float floorFlash;
        RectTransform shakeTarget;
        float shakeTimer;
        Vector2 shakeBase;
        Vector3 timerBaseScale = Vector3.one;

        void Start()
        {
            if (equipment == null) equipment = FindFirstObjectByType<PlayerEquipment>();
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            if (interactor != null)
            {
                interactor.OnBlocked += HandleBlocked;
                interactor.OnCancelled += HandleCancelled;
            }
            if (LevelManager.Instance != null)
                LevelManager.Instance.OnFloorCleaned += HandleFloorCleaned;
            EnsureArtTimer();
            if (timerRoot != null) timerBaseScale = timerRoot.localScale;
            if (needIcon != null) needIcon.enabled = false;
            if (floorCheck != null) floorCheck.enabled = false;
        }

        void OnDestroy()
        {
            if (interactor != null)
            {
                interactor.OnBlocked -= HandleBlocked;
                interactor.OnCancelled -= HandleCancelled;
            }
            if (LevelManager.Instance != null)
                LevelManager.Instance.OnFloorCleaned -= HandleFloorCleaned;
        }

        // ───── 이벤트 → 그림 신호 ─────

        void HandleBlocked(Interactable it, NeedHint need)
        {
            switch (need)
            {
                case NeedHint.Furnace:
                    ShowNeed(flameIcon, flameColor);
                    Shake(bagGroup);
                    break;
                case NeedHint.WaterStation:
                    ShowNeed(dropIcon, dropColor);
                    Shake(it is Stain s && s.type == StainType.Spray ? waterGroup : mopGroup);
                    break;
                case NeedHint.AllGood:
                    ShowNeed(checkIcon, doneColor);
                    break;
                case NeedHint.Nothing:
                    ShowNeed(bagIcon, emptyColor);
                    Shake(bagGroup);
                    break;
            }
        }

        void HandleCancelled(Interactable it) => ShowNeed(pauseIcon, Color.white);

        void HandleFloorCleaned() => floorFlash = 1.2f;

        void ShowNeed(Sprite icon, Color c)
        {
            if (needIcon == null || icon == null) return;
            needIcon.sprite = icon;
            needIcon.color = new Color(1f, 1f, 1f, Mathf.Max(0.6f, c.a)); // 컬러 아이콘은 원래 색 그대로
            needTimer = 1.6f;
        }

        void Shake(RectTransform rt)
        {
            if (rt == null) return;
            if (shakeTarget != null) shakeTarget.anchoredPosition = shakeBase;
            shakeTarget = rt;
            shakeBase = rt.anchoredPosition;
            shakeTimer = 0.45f;
        }

        // ───── 매 프레임 ─────

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            var lm = LevelManager.Instance;

            // 진행도: 끝낸 만큼 민트색 점
            if (lm != null)
            {
                if (progressArt == null && lm.Total > 0) EnsureArtProgress(lm.Total);
                if (progressArt != null) UpdateArtProgress(lm.Done);
                else progressPips.Set(lm.Total, lm.Done, doneColor, emptyColor);
                if (floorCheck != null)
                {
                    floorCheck.enabled = lm.FloorClean;
                    if (floorFlash > 0f)
                    {
                        floorFlash -= dt;
                        floorCheck.rectTransform.localScale = Vector3.one * (1f + 0.6f * Mathf.Clamp01(floorFlash));
                    }
                }
                UpdateTimer(lm);
            }

            // 지금 쓸 도구
            ToolKind? tool = interactor != null ? interactor.ActiveTool : null;

            // 장비 칸 (아트 바가 있으면 아트, 없으면 예전 점)
            if (equipment != null)
            {
                EnsureArtEquip();
                if (artBag != null)
                {
                    bool relayout = false;
                    relayout |= UpdateEquipBar(artBag, equipment.BagCapacity, equipment.BagCount, sTrash, sEmpty, equipment.BagFull, tool == ToolKind.Hand || tool == ToolKind.Furnace);
                    relayout |= UpdateEquipBar(artMop, equipment.MopCapacity, equipment.MopDirt, sDirty, sClean, equipment.MopFull, tool == ToolKind.Mop || tool == ToolKind.WaterStation);
                    relayout |= UpdateEquipBar(artTank, equipment.WaterCapacity, equipment.Water, sWater, sEmpty, equipment.WaterEmpty, tool == ToolKind.Spray || tool == ToolKind.WaterStation);
                    if (relayout) LayoutEquipBars();
                }
                else
                {
                    bagPips.Set(equipment.BagCapacity, equipment.BagCount, bagColor, emptyColor);
                    mopPips.Set(equipment.MopCapacity, equipment.MopDirt, dirtyColor, cleanColor);
                    waterPips.Set(equipment.WaterCapacity, equipment.Water, waterColor, emptyColor);
                }
            }

            // 지금 쓸 도구에만 진한 테두리(예전 점 칸용)
            SetFrame(bagFrame, tool == ToolKind.Hand);
            SetFrame(mopFrame, tool == ToolKind.Mop);
            SetFrame(waterFrame, tool == ToolKind.Spray);

            // 작업 원
            bool working = interactor != null && interactor.Current != null;
            if (workRing != null)
            {
                workRing.enabled = working;
                if (working) workRing.fillAmount = interactor.CurrentProgress;
            }

            // 조준한 대상의 도구 아이콘
            if (toolHintIcon != null)
            {
                Sprite s = null;
                if (!working && interactor != null && interactor.Hovered != null)
                    s = ToolSprite(interactor.Hovered.Tool);
                toolHintIcon.enabled = s != null;
                if (s != null) toolHintIcon.sprite = s;
            }

            // 필요한 시설 아이콘(깜박임). 봉투에만 남았으면 화로 아이콘을 계속 보여 줌
            if (needIcon != null)
            {
                bool onlyBagLeft = lm != null && equipment != null && equipment.BagCount > 0
                                   && lm.Total - lm.Done == equipment.BagCount && lm.CanPlay;
                if (needTimer > 0f)
                {
                    needTimer -= dt;
                    needIcon.enabled = true;
                    float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 14f);
                    needIcon.rectTransform.localScale = Vector3.one * pulse;
                }
                else if (onlyBagLeft && !working)
                {
                    needIcon.enabled = true;
                    needIcon.sprite = flameIcon;
                    needIcon.color = Color.white;
                    needIcon.rectTransform.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(Time.unscaledTime * 5f));
                }
                else needIcon.enabled = false;
            }

            // 흔들기
            if (shakeTarget != null)
            {
                shakeTimer -= dt;
                if (shakeTimer <= 0f)
                {
                    shakeTarget.anchoredPosition = shakeBase;
                    shakeTarget = null;
                }
                else shakeTarget.anchoredPosition = shakeBase + new Vector2(Mathf.Sin(Time.unscaledTime * 60f) * 10f, 0f);
            }
        }

        // ───── 예전 씬(5조각 시계)을 꽃 시계 아트로 자동 교체 ─────
        // 그림: Assets/Art/Resources/UI/Timer/Timer_Base / Mint / Yellow / Orange / Coral.png
        // (Readme: Base 위에 색 게이지를 같은 크기·중심으로, Filled Radial360 Top Clockwise, 숫자 #064D43)

        [Header("꽃 시계 자동 교체")]
        public float artTimerSize = 230f;

        // ───── 장비 바 (봉투 / 걸레 / 물통) ─────
        // 그림: Assets/Art/Resources/UI/Equip/Equip_*.png
        // 봉투: 담은 만큼 주황(Trash), 빈 칸 회색(Empty) / 걸레: 더러운 만큼 갈색(Dirty), 깨끗한 칸 민트(Clean)
        // 물통: 남은 물만큼 파랑(Water), 빈 칸 회색. 가득 차거나(봉투·걸레) 비면(물통) 아이콘에 빨간 ! 표시.
        // 원본 비율(480×128, 3칸)에서 잰 배치를 높이 기준으로 늘이므로 업그레이드로 4~5칸이 돼도 맞음.

        [Header("장비 바")]
        public float equipBarHeight = 96f;
        public float equipBarGap = 28f;

        class ArtEquipBar
        {
            public RectTransform root;
            public Image icon, alert;
            public readonly List<Image> slots = new List<Image>();
            public int cap = -1;
            public float scale = 1f;
        }

        ArtEquipBar artBag, artMop, artTank;
        Sprite sTrash, sClean, sDirty, sWater, sEmpty;
        bool equipArtTried;

        void EnsureArtEquip()
        {
            if (equipArtTried) return;
            equipArtTried = true;
            var barS = LoadUISprite("Equip/Equip_Bar", new Vector4(64f, 0f, 64f, 0f));
            var bagI = LoadUISprite("Equip/Equip_Bag", Vector4.zero);
            var mopI = LoadUISprite("Equip/Equip_Mop", Vector4.zero);
            var tankI = LoadUISprite("Equip/Equip_Tank", Vector4.zero);
            var alertS = LoadUISprite("Equip/Equip_Alert", Vector4.zero);
            sTrash = LoadUISprite("Equip/Equip_Trash", Vector4.zero);
            sClean = LoadUISprite("Equip/Equip_Clean", Vector4.zero);
            sDirty = LoadUISprite("Equip/Equip_Dirty", Vector4.zero);
            sWater = LoadUISprite("Equip/Equip_Water", Vector4.zero);
            sEmpty = LoadUISprite("Equip/Equip_Empty", Vector4.zero);
            if (barS == null || bagI == null || mopI == null || tankI == null || alertS == null ||
                sTrash == null || sClean == null || sDirty == null || sWater == null || sEmpty == null) return;
            if (bagGroup == null || mopGroup == null || waterGroup == null) return;

            artBag = MakeEquipBar(bagGroup, barS, bagI, alertS);
            artMop = MakeEquipBar(mopGroup, barS, mopI, alertS);
            artTank = MakeEquipBar(waterGroup, barS, tankI, alertS);
        }

        ArtEquipBar MakeEquipBar(RectTransform group, Sprite barS, Sprite iconS, Sprite alertS)
        {
            foreach (Transform c in group) c.gameObject.SetActive(false); // 예전 테두리/점 숨김
            float h = equipBarHeight;
            var b = new ArtEquipBar { root = group };

            var bar = NewChildImage(group, "ArtBar", barS);
            bar.type = Image.Type.Sliced;
            bar.pixelsPerUnitMultiplier = 128f / h;
            var brt = bar.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

            b.icon = NewChildImage(group, "ArtIcon", iconS);
            b.icon.preserveAspect = true;
            PlaceLeft(b.icon.rectTransform, h * 0.72f, 0f, h * 0.9f);

            b.alert = NewChildImage(group, "ArtAlert", alertS);
            PlaceLeft(b.alert.rectTransform, h * 1.05f, -h * 0.22f, h * 0.32f);
            b.alert.enabled = false;
            return b;
        }

        /// <returns>칸 수가 바뀌어 바 폭이 달라졌으면 true</returns>
        bool UpdateEquipBar(ArtEquipBar b, int cap, int filled, Sprite on, Sprite off, bool alert, bool active)
        {
            if (b == null) return false;
            float h = equipBarHeight;
            bool changed = false;
            if (b.cap != cap)
            {
                while (b.slots.Count < cap)
                {
                    var img = NewChildImage(b.root, "Slot" + (b.slots.Count + 1), off);
                    b.slots.Add(img);
                }
                for (int i = 0; i < b.slots.Count; i++)
                {
                    b.slots[i].gameObject.SetActive(i < cap);
                    PlaceLeft(b.slots[i].rectTransform, h * 1.94f + i * h * 0.61f, 0f, h * 0.47f);
                }
                float width = h * 1.94f + (cap - 1) * h * 0.61f + h * 0.595f;
                b.root.sizeDelta = new Vector2(width, h);
                b.alert.transform.SetAsLastSibling();
                b.cap = cap;
                changed = true;
            }
            for (int i = 0; i < cap && i < b.slots.Count; i++)
            {
                var s = i < filled ? on : off;
                if (b.slots[i].sprite != s) b.slots[i].sprite = s;
            }

            // 가득 참/빔 → 빨간 ! 가 톡톡
            b.alert.enabled = alert;
            if (alert) b.alert.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)));

            // 지금 쓸 도구 바는 살짝 크게
            float target = active ? 1.08f : 1f;
            b.scale = Mathf.Lerp(b.scale, target, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
            b.root.localScale = Vector3.one * b.scale;
            return changed;
        }

        /// <summary>세 바를 폭에 맞춰 화면 아래 가운데에 나란히.</summary>
        void LayoutEquipBars()
        {
            var bars = new[] { artBag, artMop, artTank };
            float total = 0f;
            foreach (var b in bars) total += b.root.sizeDelta.x;
            total += equipBarGap * (bars.Length - 1);
            float x = -total * 0.5f;
            foreach (var b in bars)
            {
                float w = b.root.sizeDelta.x;
                var rt = b.root;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(x + w * 0.5f, rt.anchoredPosition.y);
                x += w + equipBarGap;
            }
        }

        static Image NewChildImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        static void PlaceLeft(RectTransform rt, float centerX, float y, float size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(centerX, y);
            rt.sizeDelta = new Vector2(size, size);
        }

        // ───── 청소 진행 바 (트랙 + 구슬) ─────
        // 그림: Assets/Art/Resources/UI/Progress/Progress_Track / Filled / Empty.png
        // 청소 대상 수(11/13/15/17)만큼 구슬을 만들고, 트랙은 양 끝 모양을 유지한 채 늘인다.

        [Header("청소 진행 바")]
        public float progressBarHeight = 64f;
        public Vector2 progressBarPosition = new Vector2(30f, -30f); // 화면 왼쪽 위 기준

        RectTransform progressArt;
        Image[] progressDots;
        float[] dotPop;
        Sprite dotFilled, dotEmpty;
        int shownDone = -1;

        void EnsureArtProgress(int total)
        {
            var track = LoadUISprite("Progress/Progress_Track", new Vector4(64f, 0f, 64f, 0f));
            dotFilled = LoadUISprite("Progress/Progress_Filled", Vector4.zero);
            dotEmpty = LoadUISprite("Progress/Progress_Empty", Vector4.zero);
            if (track == null || dotFilled == null || dotEmpty == null) return; // 그림이 없으면 예전 점 그대로

            // 예전 점 줄과 배경은 숨김
            var oldBg = progressPips.container != null ? progressPips.container.parent as RectTransform : null;
            if (progressPips.container != null) progressPips.container.gameObject.SetActive(false);
            if (oldBg != null)
            {
                var bgImg = oldBg.GetComponent<Image>();
                if (bgImg != null) bgImg.enabled = false;
            }
            Transform parent = oldBg != null ? oldBg.parent : transform;

            // 원본 비율(960×128, 구슬 11개)에서 잰 간격
            float h = progressBarHeight;
            float dot = h * 0.47f, step = h * 0.625f, pad = h * 0.39f;
            float width = pad * 2f + (total - 1) * step + dot;

            var go = new GameObject("CleanProgressBar", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            progressArt = (RectTransform)go.transform;
            progressArt.anchorMin = progressArt.anchorMax = progressArt.pivot = new Vector2(0f, 1f);
            progressArt.anchoredPosition = progressBarPosition;
            progressArt.sizeDelta = new Vector2(width, h);

            var trackImg = go.AddComponent<Image>();
            trackImg.sprite = track;
            trackImg.type = Image.Type.Sliced;
            trackImg.pixelsPerUnitMultiplier = 128f / h; // 양 끝 둥근 모양을 높이에 맞춤
            trackImg.raycastTarget = false;

            progressDots = new Image[total];
            dotPop = new float[total];
            for (int i = 0; i < total; i++)
            {
                var d = new GameObject("Dot" + (i + 1), typeof(RectTransform));
                d.transform.SetParent(progressArt, false);
                var img = d.AddComponent<Image>();
                img.sprite = dotEmpty;
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(pad + dot * 0.5f + i * step, 0f);
                rt.sizeDelta = new Vector2(dot, dot);
                progressDots[i] = img;
            }

            // 바닥 완료 체크는 바 오른쪽 끝 옆으로
            if (floorCheck != null)
            {
                floorCheck.transform.SetParent(progressArt, false);
                var ft = floorCheck.rectTransform;
                ft.anchorMin = ft.anchorMax = new Vector2(1f, 0.5f);
                ft.pivot = new Vector2(0f, 0.5f);
                ft.anchoredPosition = new Vector2(h * 0.15f, 0f);
                ft.sizeDelta = new Vector2(h * 0.8f, h * 0.8f);
            }
            shownDone = -1;
        }

        void UpdateArtProgress(int done)
        {
            if (progressDots == null) return;
            if (done != shownDone)
            {
                for (int i = 0; i < progressDots.Length; i++)
                {
                    bool filled = i < done;
                    if (shownDone >= 0 && filled && i >= shownDone) dotPop[i] = 0.35f; // 새로 채운 구슬이 톡
                    progressDots[i].sprite = filled ? dotFilled : dotEmpty;
                }
                shownDone = done;
            }
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < progressDots.Length; i++)
            {
                if (dotPop[i] <= 0f) continue;
                dotPop[i] = Mathf.Max(0f, dotPop[i] - dt);
                progressDots[i].rectTransform.localScale = Vector3.one * (1f + dotPop[i]);
            }
        }

        static Sprite LoadUISprite(string path, Vector4 border)
        {
            var tex = Resources.Load<Texture2D>("UI/" + path);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }

        void EnsureArtTimer()
        {
            if (timerText != null || timerRoot == null) return; // 이미 새 시계
            var baseSprite = LoadTimerSprite("Base");
            if (baseSprite == null) return;

            foreach (Transform child in timerRoot) child.gameObject.SetActive(false); // 예전 조각/구분선 숨김
            timerRoot.sizeDelta = new Vector2(artTimerSize, artTimerSize);

            var b = NewImage("ArtBase", baseSprite);
            timerFill = NewImage("ArtGauge", LoadTimerSprite("Mint"));
            timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Radial360;
            timerFill.fillOrigin = (int)Image.Origin360.Top;
            timerFill.fillClockwise = true;
            timerFill.fillAmount = 1f;

            var tgo = new GameObject("ArtTime", typeof(RectTransform));
            tgo.transform.SetParent(timerRoot, false);
            timerText = tgo.AddComponent<Text>();
            timerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            timerText.fontStyle = FontStyle.Bold;
            timerText.fontSize = Mathf.RoundToInt(70f * artTimerSize / 512f);
            timerText.alignment = TextAnchor.MiddleCenter;
            timerText.color = new Color(6f / 255f, 77f / 255f, 67f / 255f);
            timerText.horizontalOverflow = HorizontalWrapMode.Overflow;
            timerText.raycastTarget = false;
            var trt = timerText.rectTransform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(0f, -4f);
            trt.sizeDelta = new Vector2(artTimerSize * 0.7f, artTimerSize * 0.25f);

            gaugeMint = timerFill.sprite;
            gaugeYellow = LoadTimerSprite("Yellow");
            gaugeOrange = LoadTimerSprite("Orange");
            gaugeCoral = LoadTimerSprite("Coral");

            if (timerOffIcon != null)
            {
                timerOffIcon.gameObject.SetActive(true);
                timerOffIcon.transform.SetAsLastSibling();
                timerOffIcon.enabled = false;
            }
        }

        Image NewImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(timerRoot, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        static Sprite LoadTimerSprite(string name)
        {
            var tex = Resources.Load<Texture2D>("UI/Timer/Timer_" + name);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        void UpdateTimer(LevelManager lm)
        {
            if (timerFill == null) return;
            if (timerOffIcon != null) timerOffIcon.enabled = lm.TimerDisabled;
            if (lm.TimerDisabled)
            {
                timerFill.fillAmount = 0f;
                if (timerText != null) timerText.text = "";
                return;
            }

            float left = lm.Remaining;
            timerFill.fillAmount = Mathf.Clamp01(left / Mathf.Max(1f, lm.timeLimit));

            // 색: 민트 → 노랑 → 주황 → 코랄 (기준은 TimerSettings.csv)
            var ts = lm.TimerSettings;
            Sprite gauge = gaugeMint;
            if (ts != null)
            {
                if (left <= ts.coralBelowSeconds && gaugeCoral != null) gauge = gaugeCoral;
                else if (left <= ts.orangeBelowSeconds && gaugeOrange != null) gauge = gaugeOrange;
                else if (left <= ts.yellowBelowSeconds && gaugeYellow != null) gauge = gaugeYellow;
            }
            if (gauge != null)
            {
                if (timerFill.sprite != gauge) timerFill.sprite = gauge;
                timerFill.color = Color.white;
            }
            else timerFill.color = left <= lm.warningSeconds ? timerWarnColor : timerColor; // 색 게이지 그림이 없으면 Fill에 색 입힘

            // 숫자: 남은 초를 올림 → MM:SS
            if (timerText != null)
            {
                int sec = Mathf.CeilToInt(Mathf.Max(0f, left));
                timerText.text = (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
            }

            bool warn = left <= lm.warningSeconds;
            if (timerRoot != null)
                timerRoot.localScale = warn && lm.CanPlay
                    ? timerBaseScale * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 3f))
                    : timerBaseScale;
        }

        Sprite ToolSprite(ToolKind t)
        {
            switch (t)
            {
                case ToolKind.Hand: return handIcon;
                case ToolKind.Mop: return mopIcon;
                case ToolKind.Spray: return sprayIcon;
                case ToolKind.Furnace: return flameIcon;
                case ToolKind.WaterStation: return dropIcon;
            }
            return null;
        }

        void SetFrame(Graphic g, bool active)
        {
            if (g != null) g.color = active ? frameActive : frameIdle;
        }
    }
}
