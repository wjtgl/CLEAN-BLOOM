using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanBloom
{
    [Serializable]
    public class LevelCard
    {
        public Button button;
        public Image border;
        [Tooltip("선택: 글자 제목(무문자 모드면 비워 둠)")]
        public Text titleText;
        public GameObject lockIcon;   // 잠긴 장소: 자물쇠
        public GameObject checkIcon;  // 완료: 체크
        public GameObject stampIcon;  // 5분 안에 완료: 꽃 도장
    }

    /// <summary>
    /// 레벨 카드 4장. 완료 = 체크(+꽃 도장), 다음 장소 = 밝은 테두리, 잠김 = 자물쇠.
    /// 잠긴 카드를 누르면 먼저 완료해야 할 카드의 테두리가 깜박인다.
    /// </summary>
    public class LevelSelectUI : MonoBehaviour
    {
        public LevelCard[] cards = new LevelCard[4];
        public Text coinText; // 숫자만 표시

        [Header("테두리 색")]
        public Color completedBorder = new Color(0.55f, 0.85f, 0.7f);
        public Color nextBorder = new Color(1f, 0.85f, 0.3f);
        public Color lockedBorder = new Color(0.35f, 0.35f, 0.4f);
        public Color blinkColor = new Color(1f, 0.4f, 0.3f);

        bool wired;
        Coroutine blinkRoutine;

        void Awake()
        {
            if (useArtLayout) ApplyArtLayout();
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                if (cards[i] != null && cards[i].button != null)
                    cards[i].button.onClick.AddListener(() => OnCardClicked(index));
            }
            wired = true;
        }

        void OnEnable()
        {
            SaveSystem.OnChanged += Refresh;
            hovered = -1;
            Refresh();
            int justUnlocked = GameSession.JustUnlockedLevel;
            if (justUnlocked >= 0 && justUnlocked < cards.Length)
            {
                GameSession.JustUnlockedLevel = -1;
                if (artMode) Pulse(justUnlocked, 0.6f); // 새로 열린 장소가 톡톡
                else StartBlink(justUnlocked, nextBorder, Color.white, 4); // 새로 열린 장소가 빛남
            }
        }

        void OnDisable()
        {
            SaveSystem.OnChanged -= Refresh;
            blinkRoutine = null;
        }

        public void Refresh()
        {
            if (!wired) return;
            if (artMode) { RefreshArt(); return; }
            if (coinText != null) coinText.text = SaveSystem.Data.coins.ToString();

            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                if (c == null) continue;
                bool unlocked = SaveSystem.IsUnlocked(i);
                bool done = SaveSystem.IsCompleted(i);

                if (c.titleText != null) c.titleText.text = GameSession.LevelNames[i];
                if (c.lockIcon != null) c.lockIcon.SetActive(!unlocked);
                if (c.checkIcon != null) c.checkIcon.SetActive(done);
                if (c.stampIcon != null) c.stampIcon.SetActive(SaveSystem.HasStamp(i));
                if (c.border != null) c.border.color = BorderColor(i);
            }
        }

        Color BorderColor(int i)
        {
            if (!SaveSystem.IsUnlocked(i)) return lockedBorder;
            if (SaveSystem.IsCompleted(i)) return completedBorder;
            return nextBorder;
        }

        void OnCardClicked(int i)
        {
            if (SaveSystem.IsUnlocked(i))
            {
                GameSession.LoadLevel(i);
                return;
            }
            // 먼저 완료해야 할 카드 = 앞쪽에서 아직 완료하지 않은 첫 카드
            int need = 0;
            for (int k = 0; k < i; k++)
            {
                if (!SaveSystem.IsCompleted(k)) { need = k; break; }
            }
            if (artMode) Pulse(need, 0.5f); // 먼저 깨야 할 카드가 톡톡
            else StartBlink(need, blinkColor, BorderColor(need), 3);
        }

        void StartBlink(int index, Color a, Color b, int times)
        {
            if (!isActiveAndEnabled) return;
            if (blinkRoutine != null) { StopCoroutine(blinkRoutine); Refresh(); }
            blinkRoutine = StartCoroutine(Blink(index, a, b, times));
        }

        IEnumerator Blink(int index, Color a, Color b, int times)
        {
            var border = cards[index].border;
            if (border == null) yield break;
            for (int n = 0; n < times; n++)
            {
                border.color = a;
                yield return new WaitForSecondsRealtime(0.18f);
                border.color = b;
                yield return new WaitForSecondsRealtime(0.18f);
            }
            border.color = BorderColor(index);
            blinkRoutine = null;
        }
    
        // ───────── 아트 레이아웃 (Art/Resources/UI/Levels, Layout.csv 1920×1080) ─────────
        // 배경 + 카드 4장(완료=메달 / 준비 / 선택=노란 테두리 / 잠김=자물쇠) + 선택 카드 위 화살표 + 뒤로·상점·지갑.
        // 선택 카드 = 마우스를 올린 열린 카드, 없으면 다음에 할 곳(열렸고 아직 완료 안 한 첫 카드). 선택 카드는 30 위로.

        [Header("아트 레이아웃")]
        public bool useArtLayout = true;
        bool artMode;
        Image[] artCards;
        Image[] artShadows;
        Vector2[] artBasePos;
        float[] pulse;
        Image artPointer;
        int hovered = -1;

        const float CardW = 410f, CardH = 504f, CardTop = 288f, CardRaise = 30f;
        static Vector2 LP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - 960f, 540f - (y + h * 0.5f));
        static Sprite Lv(string n) => UIArt.Get("Levels/" + n);
        static Sprite Card(int i, string state) => Lv("Cards/Map" + (i + 1) + "_" + state);

        void ApplyArtLayout()
        {
            var bg = Lv("Background");
            if (bg == null || Card(0, "Ready") == null || Lv("Parts/Pointer") == null) return;

            foreach (Transform c in transform) c.gameObject.SetActive(false); // 예전 카드·버튼 숨김

            var back = UIArt.NewImage(transform, "ArtBackground", bg, Vector2.zero, Vector2.zero, true);
            back.preserveAspect = false;
            var brt = back.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

            int n = cards.Length;
            artCards = new Image[n];
            artBasePos = new Vector2[n];
            pulse = new float[n];
            artShadows = new Image[n];
            var shadow = Lv("Parts/CardShadow");
            for (int i = 0; i < n; i++)
            {
                int index = i;
                artBasePos[i] = LP(80f + 450f * i, CardTop, CardW, CardH);
                if (shadow != null) // 카드 아래 은은한 그림자
                    artShadows[i] = UIArt.NewImage(transform, "ArtCardShadow" + (i + 1), shadow, artBasePos[i] + new Vector2(0f, -12f), new Vector2(490f, 584f));
                var b = UIArt.NewButton(transform, "ArtCard" + (i + 1), Card(i, "Ready"), artBasePos[i], new Vector2(CardW, CardH));
                b.onClick.AddListener(() => OnCardClicked(index));
                var hover = b.gameObject.AddComponent<LevelCardHover>();
                hover.onHover = on => { hovered = on ? index : (hovered == index ? -1 : hovered); RefreshArt(); };
                artCards[i] = (Image)b.targetGraphic;
            }

            artPointer = UIArt.NewImage(transform, "ArtPointer", Lv("Parts/Pointer"), Vector2.zero, new Vector2(62f, 52f));

            var menu = FindFirstObjectByType<MainMenuUI>();
            var backBtn = UIArt.NewButton(transform, "ArtBack", Lv("Parts/Back"), LP(36f, 851f, 190f, 190f), new Vector2(190f, 190f));
            backBtn.onClick.AddListener(() => { if (menu != null) menu.Show(menu.mainPanel); });
            var shopBtn = UIArt.NewButton(transform, "ArtShop", Lv("Parts/BtnShop"), LP(842f, 825f, 236f, 220f), new Vector2(236f, 220f));
            shopBtn.onClick.AddListener(() => { if (menu != null) menu.Show(menu.shopPanel); });

            UIArt.NewImage(transform, "ArtWallet", Lv("Parts/Wallet"), LP(1600f, 56f, 238f, 80f), new Vector2(238f, 80f)).preserveAspect = false;
            UIArt.NewImage(transform, "ArtCoin", Lv("Parts/Coin"), LP(1552f, 42f, 108f, 108f), new Vector2(108f, 108f));
            coinText = UIArt.NewText(transform, "ArtCoins", "0", 52, LP(1660f, 56f, 160f, 80f), new Vector2(160f, 80f), UIArt.DarkGreen);

            artMode = true;
        }

        int SelectedIndex()
        {
            if (hovered >= 0 && hovered < cards.Length && SaveSystem.IsUnlocked(hovered)) return hovered;
            for (int i = 0; i < cards.Length; i++)
                if (SaveSystem.IsUnlocked(i) && !SaveSystem.IsCompleted(i)) return i;
            return Mathf.Clamp(GameSession.SelectedLevel, 0, cards.Length - 1);
        }

        void RefreshArt()
        {
            if (!artMode) return;
            if (coinText != null) coinText.text = SaveSystem.Data.coins.ToString();
            int sel = SelectedIndex();
            for (int i = 0; i < artCards.Length; i++)
            {
                bool unlocked = SaveSystem.IsUnlocked(i);
                bool done = SaveSystem.IsCompleted(i);
                string state = !unlocked ? "Locked" : (i == sel && !done ? "Selected" : (done ? "Complete" : "Ready"));
                var sp = Card(i, state);
                if (sp != null) artCards[i].sprite = sp;
                var raise = i == sel ? new Vector2(0f, CardRaise) : Vector2.zero;
                artCards[i].rectTransform.anchoredPosition = artBasePos[i] + raise;
                if (artShadows[i] != null) artShadows[i].rectTransform.anchoredPosition = artBasePos[i] + raise + new Vector2(0f, -12f);
            }
            if (artPointer != null)
                artPointer.rectTransform.anchoredPosition = artBasePos[sel] + new Vector2(0f, CardRaise + CardH * 0.5f + 43f);
        }

        void Pulse(int i, float amount)
        {
            if (pulse != null && i >= 0 && i < pulse.Length) pulse[i] = amount;
        }

        void Update()
        {
            if (!artMode) return;
            float t = Time.unscaledTime;
            int sel = SelectedIndex();
            if (artPointer != null)
                artPointer.rectTransform.anchoredPosition = artBasePos[sel] + new Vector2(0f, CardRaise + CardH * 0.5f + 43f + Mathf.Abs(Mathf.Sin(t * 4f)) * 10f);
            for (int i = 0; i < artCards.Length; i++)
            {
                float p = pulse[i];
                if (p > 0f) pulse[i] = Mathf.Max(0f, p - Time.unscaledDeltaTime);
                float s = 1f + (p > 0f ? Mathf.Abs(Mathf.Sin(p * 18f)) * 0.06f : 0f) + (i == hovered ? 0.02f : 0f);
                artCards[i].rectTransform.localScale = Vector3.one * s;
            }
        }
}
}

namespace CleanBloom
{
    /// <summary>레벨 카드에 마우스를 올리고 내릴 때 알려 줌(아트 레벨 선택용).</summary>
    public class LevelCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action<bool> onHover;
        public void OnPointerEnter(PointerEventData e) => onHover?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => onHover?.Invoke(false);
    }
}
