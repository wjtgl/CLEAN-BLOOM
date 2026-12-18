using System;
using UnityEngine;
using UnityEngine.UI;

namespace CleanBloom
{
    [Serializable]
    public class ShopRow
    {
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

        void Awake()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                if (rows[i] != null && rows[i].plusButton != null)
                    rows[i].plusButton.onClick.AddListener(() => Select(index));
            }
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
            wired = true;
        }

        void OnEnable()
        {
            selected = -1;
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
            selected = (selected == i) ? -1 : i;
            Refresh();
        }

        void Confirm()
        {
            if (selected < 0) return;
            if (ShopSystem.TryBuy(rows[selected].type)) selected = -1; // 저장 후 OnChanged로 Refresh
            Refresh();
        }

        /// <summary>칸 수: 봉투·걸레·물통 = 용량, 노즐 = 분사 초(적을수록 빠름). 값은 CSV(DataManager).</summary>
        static int CapacityCount(UpgradeType t, int level) => ShopSystem.DisplayCount(t, level);

        public void Refresh()
        {
            if (!wired) return;
            int coins = SaveSystem.Data.coins;
            if (coinText != null) coinText.text = coins.ToString();

            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                int lvl = ShopSystem.Level(r.type);
                bool max = ShopSystem.IsMax(r.type);
                int price = ShopSystem.NextPrice(r.type);
                bool isSel = i == selected;

                if (r.rowHighlight != null) r.rowHighlight.color = isSel ? rowSelected : rowNormal;

                for (int p = 0; p < r.stagePips.Length; p++)
                {
                    if (r.stagePips[p] == null) continue;
                    if (p < lvl) r.stagePips[p].color = stageOn;
                    else if (isSel && p == lvl) r.stagePips[p].color = stagePreview; // 새로 늘어날 단계
                    else r.stagePips[p].color = stageOff;
                }

                int cur = CapacityCount(r.type, lvl);
                if (isSel)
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
    }
}
