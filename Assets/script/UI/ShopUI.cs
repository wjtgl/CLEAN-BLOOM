using System;
using UnityEngine;
using UnityEngine.UI;

namespace CleanBloom
{
    [Serializable]
    public class ShopRow
    {
        [Tooltip("행 전체(쪽 넘길 때 켜고 끔)")]
        public GameObject root;
        public UpgradeType type;
        public Image icon;                  // 장비 그림
        public Image[] stagePips = new Image[2]; // 강화 단계 두 칸
        [Tooltip("용량 칸(봉투 개수/걸레 곳/물통 칸/노즐 초). 선택하면 늘어날(줄어들) 칸이 흐리게 보임")]
        public PipRow capacity;
        public Image[] priceCoins = new Image[2]; // 다음 가격만큼 동전. 모자란 만큼 빈 동전 윤곽
        public Button plusButton;
        public Image plusIcon;              // + / 최대 단계면 체크
        public Image rowHighlight;          // 선택된 행 강조(선택)
        [Tooltip("이 장비의 단계별 모양(선택). 고르면 다음 단계 모양 미리보기")]
        public EquipmentVisual preview;
        [System.NonSerialized] public Image[] artCapacity; // 아트 레이아웃용 용량 칸
    }

    /// <summary>
    /// 글자 없는 장비 상점.
    /// 각 행: 장비 그림, 강화 단계 두 칸, 용량 칸, 가격 동전, [+].
    /// [+] → 늘어날 칸이 흐리게 나타남 → [체크]로 구매 확정. 최대 단계는 + 대신 체크.
    /// 가격·용량은 ShopSystem → DataManager(ShopUpgrades.csv). 모자란 금액은 빈 동전 윤곽.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        public ShopRow[] rows = new ShopRow[4];
        public Text coinText; // 숫자만
        public Button confirmButton;
        public Image confirmIcon;

        [Header("쪽 넘기기(선택)")]
        [Tooltip("이전/다음 버튼이 있으면 한 쪽에 이만큼씩 보여 줌. 버튼이 없으면 전부 보여 줌")]
        public int rowsPerPage = 2;
        public Button prevButton;
        public Button nextButton;
        [Tooltip("넘길 쪽이 있을 때(초록) / 없을 때(회색) 그림")]
        public Sprite prevOn, prevOff, nextOn, nextOff;
        int page;

        [Header("아이콘")]
        public Sprite plusSprite, checkSprite, coinSprite, coinEmptySprite;

        [Header("색")]
        public Color stageOn = new Color(1f, 0.75f, 0.25f);
        public Color stageOff = new Color(1f, 1f, 1f, 0.15f);
        public Color stagePreview = new Color(1f, 0.75f, 0.25f, 0.45f);
        public Color capOn = new Color(0.6f, 0.95f, 0.85f);
        public Color capPreview = new Color(0.6f, 0.95f, 0.85f, 0.35f);
        public Color coinColor = new Color(1f, 0.8f, 0.25f);
        public Color coinLackColor = new Color(1f, 1f, 1f, 0.5f);
        public Color rowNormal = new Color(1f, 1f, 1f, 0.05f);
        public Color rowSelected = new Color(1f, 0.85f, 0.3f, 0.35f);

        int selected = -1;
        bool wired;

        [Header("아트 레이아웃 (Art/Resources/UI/Shop/Shop_Static + Layout.csv 좌표)")]
        public bool useArtLayout = true;
        bool artMode;
        Sprite artLevelOn, artLevelOff, artCap;

        void Awake()
        {
            if (useArtLayout) ApplyArtLayout(); // 그림이 있으면 기존 상점 UI를 아트 레이아웃으로 교체
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                if (rows[i] != null && rows[i].plusButton != null)
                    rows[i].plusButton.onClick.AddListener(() => Select(index));
            }
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            if (prevButton != null) prevButton.onClick.AddListener(() => TurnPage(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => TurnPage(+1));
            wired = true;
        }

        bool Paged => prevButton != null && nextButton != null && rowsPerPage > 0;
        int PageCount => Paged ? Mathf.Max(1, (rows.Length + rowsPerPage - 1) / rowsPerPage) : 1;

        void TurnPage(int dir)
        {
            page = Mathf.Clamp(page + dir, 0, PageCount - 1);
            selected = -1;
            Refresh();
        }

        void OnEnable()
        {
            selected = -1;
            page = 0;
            SaveSystem.OnChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            SaveSystem.OnChanged -= Refresh;
            foreach (var r in rows)
                if (r != null && r.preview != null) r.preview.SetPreview(-1);
        }

        void Select(int i)
        {
            if (ShopSystem.IsMax(rows[i].type)) return;
            if (artMode && selected == i) { Confirm(); return; } // 아트 레이아웃: + 를 한 번 더 누르면 구매
            selected = (selected == i) ? -1 : i;
            Refresh();
        }

        void Confirm()
        {
            if (selected < 0) return;
            if (ShopSystem.TryBuy(rows[selected].type)) selected = -1; // 저장 후 OnChanged로 Refresh
            Refresh();
        }

        /// <summary>넘길 쪽이 있으면 초록, 없으면 회색 그림으로 직접 바꿈(버튼 전환 설정과 상관없이).</summary>
        static void SetArrow(Button b, Sprite s)
        {
            if (b == null || s == null) return;
            var img = b.targetGraphic as Image;
            if (img == null) return;
            img.sprite = s;
            img.color = Color.white; // 회색 그림에 버튼 비활성 색이 또 덮이지 않게
        }

        /// <summary>칸 수: 봉투·걸레·물통 = 용량, 노즐 = 분사 초(적을수록 빠름). 값은 CSV(DataManager).</summary>
        static int CapacityCount(UpgradeType t, int level) => ShopSystem.DisplayCount(t, level);

        public void Refresh()
        {
            if (!wired) return;
            int coins = SaveSystem.Data.coins;
            if (coinText != null) coinText.text = coins.ToString();

            // 쪽 넘기기: 이번 쪽의 행만 보이고, 처음/끝 쪽에서는 이전/다음 버튼이 비활성(흐린 그림)
            if (Paged)
            {
                bool canPrev = page > 0;
                bool canNext = page < PageCount - 1;
                prevButton.interactable = canPrev;
                nextButton.interactable = canNext;
                SetArrow(prevButton, canPrev ? prevOn : prevOff);
                SetArrow(nextButton, canNext ? nextOn : nextOff);
            }

            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                bool onPage = !Paged || i / rowsPerPage == page;
                if (r.root != null && r.root.activeSelf != onPage) r.root.SetActive(onPage);
                if (!onPage) continue;
                int lvl = ShopSystem.Level(r.type);
                bool max = ShopSystem.IsMax(r.type);
                int price = ShopSystem.NextPrice(r.type);
                bool isSel = i == selected;

                if (r.rowHighlight != null) r.rowHighlight.color = isSel ? rowSelected : rowNormal;

                if (artMode)
                {
                    RefreshArtRow(r, lvl, isSel);
                }
                else
                for (int p = 0; p < r.stagePips.Length; p++)
                {
                    if (r.stagePips[p] == null) continue;
                    if (p < lvl) r.stagePips[p].color = stageOn;
                    else if (isSel && p == lvl) r.stagePips[p].color = stagePreview; // 새로 늘어날 단계
                    else r.stagePips[p].color = stageOff;
                }

                int cur = CapacityCount(r.type, lvl);
                if (artMode) { }
                else if (isSel)
                {
                    int next = CapacityCount(r.type, lvl + 1);
                    // 봉투/걸레/물통: 새 칸이 흐리게 / 노즐: 줄어들 칸이 흐리게
                    r.capacity.Set(Mathf.Max(cur, next), Mathf.Min(cur, next), capOn, capPreview);
                }
                else r.capacity.Set(cur, cur, capOn, capPreview);

                for (int c = 0; c < r.priceCoins.Length; c++)
                {
                    var img = r.priceCoins[c];
                    if (img == null) continue;
                    bool show = !max && c < price;
                    img.gameObject.SetActive(show);
                    if (!show) continue;
                    bool have = c < coins;
                    img.sprite = have ? coinSprite : coinEmptySprite;
                    img.color = have ? coinColor : coinLackColor;
                }

                if (r.plusIcon != null)
                {
                    r.plusIcon.sprite = max ? checkSprite : plusSprite;
                    r.plusIcon.color = Color.white; // 컬러 아이콘은 원래 색 그대로
                }
                if (r.plusButton != null) r.plusButton.interactable = !max;

                if (r.preview != null) r.preview.SetPreview(isSel ? lvl + 1 : -1);
                if (artMode && r.plusIcon != null && !isSel) r.plusIcon.rectTransform.localScale = Vector3.one;
            }

            if (confirmButton != null)
            {
                bool has = selected >= 0;
                confirmButton.gameObject.SetActive(has);
                if (has)
                {
                    bool afford = coins >= ShopSystem.NextPrice(rows[selected].type);
                    confirmButton.interactable = afford;
                    if (confirmIcon != null) confirmIcon.color = afford ? Color.white : new Color(1f, 1f, 1f, 0.3f);
                }
            }
        }
    
        // ───────── 아트 레이아웃 ─────────
        // 바탕 Shop_Static(1536×1100: 판·카트·줄·장비 그림·지갑·뒤로)을 깔고,
        // Layout.csv 좌표(왼쪽 위 기준)에 단계 2칸·용량 칸·가격 코인·+ 를 올린다.
        // 단계: 주황(산 단계)/회색, 용량: 민트(선택 중이면 늘어날 칸이 흐리게), 가격: 코인(있음)/점선(모자람).
        // + 를 누르면 미리보기(+ 가 톡톡), 한 번 더 누르면 구매. 왼쪽 아래 화살표 = 닫기.

        const float ArtW = 1536f, ArtH = 1100f;
        static Vector2 P(float x, float y) => new Vector2(x - ArtW * 0.5f, ArtH * 0.5f - y);

        void ApplyArtLayout()
        {
            var bg = UIArt.Get("Shop/Shop_Static");
            artLevelOn = UIArt.Get("Equip/Equip_Trash");
            artLevelOff = UIArt.Get("Equip/Equip_Empty");
            artCap = UIArt.Get("Equip/Equip_Clean");
            var coin = UIArt.Get("Shop/icon_coin");
            var coinEmpty = UIArt.Get("Shop/icon_coin_empty");
            var plus = UIArt.Get("Shop/icon_plus");
            var check = UIArt.Get("Shop/icon_check");
            if (bg == null || artLevelOn == null || artLevelOff == null || artCap == null ||
                coin == null || coinEmpty == null || plus == null || check == null) return;
            if (transform.Find("ArtShop") != null) return;

            // 어두운 판이 없던 예전 씬이면 하나 만듦
            if (transform.Find("Dim") == null)
            {
                var dimRt = UIArt.NewRect(transform, "Dim", Vector2.zero, Vector2.zero);
                dimRt.anchorMin = Vector2.zero; dimRt.anchorMax = Vector2.one;
                var dim = dimRt.gameObject.AddComponent<Image>();
                dim.color = new Color(0f, 0f, 0f, 0.45f);
                dimRt.SetAsFirstSibling();
            }

            // 기존 상점 UI 숨김(어두운 판만 남김)
            foreach (Transform c in transform)
                if (c.name != "Dim") c.gameObject.SetActive(false);

            var root = UIArt.NewRect(transform, "ArtShop", Vector2.zero, new Vector2(ArtW, ArtH));
            root.localScale = Vector3.one * 0.92f; // 1920×1080 화면에 맞춤
            var back = UIArt.NewImage(root, "Static", bg, Vector2.zero, new Vector2(ArtW, ArtH), true);
            back.preserveAspect = false;

            coinText = UIArt.NewText(root, "Coins", "0", 64, P(1276f, 217f), new Vector2(170f, 90f), UIArt.DarkGreen);

            plusSprite = plus;
            checkSprite = check;
            coinSprite = coin;
            coinEmptySprite = coinEmpty;
            coinColor = Color.white;
            coinLackColor = Color.white;

            float[] ys = { 361f, 523f, 685f, 847f };
            rows = new ShopRow[4];
            for (int i = 0; i < 4; i++)
            {
                float y = ys[i];
                var r = new ShopRow { type = (UpgradeType)i, stagePips = new Image[2], priceCoins = new Image[2], artCapacity = new Image[7] };
                for (int p = 0; p < 2; p++)
                    r.stagePips[p] = UIArt.NewImage(root, "Level" + i + "_" + p, artLevelOff, P(361f + 58f * p, y), new Vector2(46f, 46f));
                for (int k = 0; k < r.artCapacity.Length; k++)
                    r.artCapacity[k] = UIArt.NewImage(root, "Capacity" + i + "_" + k, artCap, P(565f + 68f * k, y), new Vector2(52f, 52f));
                for (int c = 0; c < 2; c++)
                    r.priceCoins[c] = UIArt.NewImage(root, "Cost" + i + "_" + c, coinEmpty, P(1096f + 82f * c, y), new Vector2(66f, 66f));
                r.plusButton = UIArt.NewButton(root, "Plus" + i, plus, P(1337f, y), new Vector2(86f, 86f));
                r.plusIcon = (Image)r.plusButton.targetGraphic;
                rows[i] = r;
            }

            // 왼쪽 아래 뒤로 화살표(그림에 있음) 위에 투명 버튼 → 상점 닫기
            var backBtnImg = UIArt.NewImage(root, "BackButton", null, P(210f, 977f), new Vector2(100f, 100f), true);
            backBtnImg.color = new Color(1f, 1f, 1f, 0f);
            var backBtn = backBtnImg.gameObject.AddComponent<Button>();
            backBtn.onClick.AddListener(CloseShop);

            prevButton = null;
            nextButton = null;
            confirmButton = null;
            confirmIcon = null;
            artMode = true;
        }

        void RefreshArtRow(ShopRow r, int lvl, bool isSel)
        {
            for (int p = 0; p < r.stagePips.Length; p++)
            {
                var img = r.stagePips[p];
                if (img == null) continue;
                bool on = p < lvl || (isSel && p == lvl);
                img.sprite = on ? artLevelOn : artLevelOff;
                img.color = (isSel && p == lvl) ? new Color(1f, 1f, 1f, 0.5f) : Color.white; // 살 단계는 흐린 주황
            }

            int cur = CapacityCount(r.type, lvl);
            int next = isSel ? CapacityCount(r.type, lvl + 1) : cur;
            int count = Mathf.Max(cur, next);
            int solid = Mathf.Min(cur, next);
            for (int k = 0; k < r.artCapacity.Length; k++)
            {
                var img = r.artCapacity[k];
                bool show = k < count;
                img.gameObject.SetActive(show);
                if (show) img.color = k < solid ? Color.white : new Color(1f, 1f, 1f, 0.4f); // 늘어날(노즐은 줄어들) 칸은 흐리게
            }
        }

        void Update()
        {
            if (!artMode || selected < 0 || rows[selected].plusIcon == null) return;
            rows[selected].plusIcon.rectTransform.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));
        }

        void CloseShop()
        {
            var menu = FindFirstObjectByType<MainMenuUI>();
            if (menu != null) menu.Show(menu.levelSelectPanel);
            else gameObject.SetActive(false);
        }
    }
}
