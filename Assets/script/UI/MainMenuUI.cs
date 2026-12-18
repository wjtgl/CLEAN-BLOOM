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

            // 도움말 버튼(펼친 책): 메인 화면 왼쪽 아래
            var s = HelpPopup.ButtonSprite;
            if (s != null && mainPanel.transform.Find("HelpButton") == null)
            {
                var b = UIArt.NewButton(mainPanel.transform, "HelpButton", s, Vector2.zero, new Vector2(220f, 110f)); // 펼친 책(가로 2:1)
                var rt = b.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(40f, 30f);
                b.onClick.AddListener(HelpPopup.Open);
            }
        }

        void Update()
        {
            if (HelpPopup.IsOpen)
            {
                if (GameInput.PauseDown) HelpPopup.Close();
                return;
            }
            if (HelpPopup.F1Down) { HelpPopup.Open(); return; }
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
