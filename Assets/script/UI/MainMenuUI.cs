using UnityEngine;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>메인 화면(꽃 심벌 + 재생 / 문 화살표=종료) ↔ 레벨 선택 ↔ 상점(카트). 글자 없음.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public GameObject mainPanel;
        public GameObject levelSelectPanel;
        public GameObject shopPanel;
        public ConfirmDialog confirm;
        public Sprite exitIcon;

        [Header("메인")]
        public Button playButton;
        public Button quitButton;

        [Header("레벨 선택")]
        public Button levelBackButton;
        public Button openShopButton;

        [Header("상점")]
        public Button shopBackButton;

        void Start()
        {
            Time.timeScale = 1f;
            PlayerController.InputLocked = true;
            PlayerController.LockCursor(false);

            playButton.onClick.AddListener(() => Show(levelSelectPanel));
            quitButton.onClick.AddListener(AskQuit);
            levelBackButton.onClick.AddListener(() => Show(mainPanel));
            openShopButton.onClick.AddListener(() => Show(shopPanel));
            shopBackButton.onClick.AddListener(() => Show(levelSelectPanel)); // 상점을 닫으면 레벨 선택으로

            if (GameSession.OpenShopOnMenu) Show(shopPanel);
            else if (GameSession.OpenLevelSelectOnMenu) Show(levelSelectPanel);
            else Show(mainPanel);
            GameSession.OpenShopOnMenu = false;
            GameSession.OpenLevelSelectOnMenu = false;

            ApplyTitleArt(); // 타이틀 아트(로고·재생·종료)가 있으면 메인 화면을 교체

            // 도움말 버튼(펼친 책): 메인 화면 왼쪽 아래
            var s = HelpPopup.ButtonSprite;
            if (s != null && mainPanel.transform.Find("HelpButton") == null)
            {
                var b = UIArt.NewButton(mainPanel.transform, "HelpButton", s, Vector2.zero, new Vector2(150f, 150f)); // 물음표 책
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(40f, 30f);
                b.onClick.AddListener(HelpPopup.Open);
            }
        }

        // ───── 타이틀 아트 (Art/Resources/UI/Title, Layout.csv 1920×1080) ─────
        // 배경 + 로고 + 데이지(살랑) + 별(반짝) + 재생 버튼(숨쉬기) + 종료 버튼.
        RectTransform titlePlay;
        readonly System.Collections.Generic.List<RectTransform> titleDaisies = new System.Collections.Generic.List<RectTransform>();
        readonly System.Collections.Generic.List<RectTransform> titleStars = new System.Collections.Generic.List<RectTransform>();

        static Vector2 TP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - 960f, 540f - (y + h * 0.5f));
        static Sprite T(string n) => UIArt.Get("Title/" + n);

        void ApplyTitleArt()
        {
            var bg = T("Background");
            if (bg == null || T("Wordmark") == null || T("BtnPlay") == null || T("BtnExit") == null) return;
            if (mainPanel.transform.Find("TitleBackground") != null) return;

            foreach (Transform c in mainPanel.transform) c.gameObject.SetActive(false); // 예전 꽃 심벌·재생·종료 숨김

            var back = UIArt.NewImage(mainPanel.transform, "TitleBackground", bg, Vector2.zero, Vector2.zero, true);
            back.preserveAspect = false;
            var brt = back.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

            TitleShadow("Wordmark", 450f, 102f, 1020f, 568f);
            UIArt.NewImage(mainPanel.transform, "Wordmark", T("Wordmark"), TP(450f, 102f, 1020f, 568f), new Vector2(1020f, 568f));

            var daisy = T("Daisy");
            if (daisy != null)
                foreach (var r in new[] { new Vector4(461, 124, 154, 147), new Vector4(1354, 229, 96, 92), new Vector4(1344, 549, 128, 122), new Vector4(516, 591, 75, 72) })
                    titleDaisies.Add(UIArt.NewImage(mainPanel.transform, "Daisy", daisy, TP(r.x, r.y, r.z, r.w), new Vector2(r.z, r.w)).rectTransform);
            var star = T("Star");
            if (star != null)
                foreach (var r in new[] { new Vector4(392, 274, 68, 68), new Vector4(1400, 116, 80, 80), new Vector4(1473, 484, 52, 52) })
                    titleStars.Add(UIArt.NewImage(mainPanel.transform, "Star", star, TP(r.x, r.y, r.z, r.w), new Vector2(r.z, r.w)).rectTransform);

            TitleShadow("BtnPlay", 720f, 716f, 480f, 248f);
            TitleShadow("BtnExit", 1728f, 902f, 124f, 120f);
            var play = UIArt.NewButton(mainPanel.transform, "TitlePlay", T("BtnPlay"), TP(720f, 716f, 480f, 248f), new Vector2(480f, 248f));
            play.onClick.AddListener(() => Show(levelSelectPanel));
            titlePlay = play.GetComponent<RectTransform>();
            var exit = UIArt.NewButton(mainPanel.transform, "TitleExit", T("BtnExit"), TP(1728f, 902f, 124f, 120f), new Vector2(124f, 120f));
            exit.onClick.AddListener(AskQuit);

            // 왼쪽 아래 물음표 책 = 도움말 (이름이 HelpButton이라 아래 기본 도움말 버튼은 만들지 않음)
            if (T("BtnHelp") != null)
            {
                var help = UIArt.NewButton(mainPanel.transform, "HelpButton", T("BtnHelp"), TP(35f, 892f, 160f, 160f), new Vector2(160f, 160f));
                help.onClick.AddListener(HelpPopup.Open);
            }
        }

        /// <summary>로고·버튼 아래 은은한 그림자(Title/Shadow_{name}, 사방 40px 여백, 아래로 12).</summary>
        void TitleShadow(string name, float x, float y, float w, float h)
        {
            var sh = T("Shadow_" + name);
            if (sh == null) return;
            UIArt.NewImage(mainPanel.transform, "Shadow_" + name, sh, TP(x - 40f, y - 40f + 12f, w + 80f, h + 80f), new Vector2(w + 80f, h + 80f));
        }

        void AnimateTitle()
        {
            if (!mainPanel.activeSelf) return;
            float t = Time.unscaledTime;
            if (titlePlay != null) titlePlay.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 2.5f));
            for (int i = 0; i < titleDaisies.Count; i++)
                titleDaisies[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.6f + i * 1.3f) * 7f);
            for (int i = 0; i < titleStars.Count; i++)
                titleStars[i].localScale = Vector3.one * (0.85f + 0.2f * Mathf.Abs(Mathf.Sin(t * 2.2f + i * 0.9f)));
        }

        void Update()
        {
            AnimateTitle();
            if (HelpPopup.IsOpen)
            {
                if (GameInput.PauseDown) HelpPopup.Close();
                return;
            }
            if (HelpPopup.HotkeyDown) { HelpPopup.Open(); return; }
            if (!GameInput.PauseDown) return;
            if (confirm != null && confirm.IsOpen) confirm.Cancel();
            else if (shopPanel.activeSelf) Show(levelSelectPanel);
            else if (levelSelectPanel.activeSelf) Show(mainPanel);
            else AskQuit();
        }

        public void Show(GameObject panel)
        {
            mainPanel.SetActive(panel == mainPanel);
            levelSelectPanel.SetActive(panel == levelSelectPanel || panel == shopPanel); // 상점은 장소 선택 위에 뜨는 팝업
            shopPanel.SetActive(panel == shopPanel);
            if (panel == shopPanel) shopPanel.transform.SetAsLastSibling();
        }

        void AskQuit()
        {
            confirm.Show(exitIcon, GameSession.QuitGame);
        }
    }
}
