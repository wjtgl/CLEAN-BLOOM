using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>
    /// 레벨 안의 메뉴(글자 없음): 일시정지(Esc), 5분 경과(이어하기), 청소 완료.
    /// 버튼은 아이콘 — 재생=계속/이어하기, 둥근 화살표=다시 시작, 집=나가기, 카트=상점.
    /// 다시 시작과 집은 ConfirmDialog로 한 번 더 확인한다.
    /// </summary>
    public class GameMenuUI : MonoBehaviour
    {
        public ConfirmDialog confirm;
        public Sprite restartIcon, homeIcon;

        [Header("일시정지")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button pauseRestartButton;
        public Button pauseHomeButton;
        [Tooltip("일시정지 창 오른쪽 위 X = 계속하기")]
        public Button pauseCloseButton;
        [Tooltip("화면 오른쪽 위 일시정지 버튼(선택)")]
        public Button pauseOpenButton;

        [Header("5분 경과")]
        public GameObject timeOverPanel;
        public Button continueButton;
        public Button timeOverRestartButton;
        public Button timeOverHomeButton;

        [Header("청소 완료")]
        public GameObject clearPanel;
        public Image clearStampIcon;     // 5분 안에 완료 → 꽃 도장
        public RectTransform clearCoinRow;
        public Image clearCoinTemplate;  // 보상 코인 수만큼 복제
        public GameObject clearUnlockBadge; // 새 장소 열림(별)
        public Button clearRetryButton;
        public Button clearShopButton;
        public Button clearHomeButton;

        LevelManager lm;

        void Start()
        {
            lm = LevelManager.Instance;

            resumeButton.onClick.AddListener(() => lm.Resume());
            pauseRestartButton.onClick.AddListener(AskRestart);
            pauseHomeButton.onClick.AddListener(AskHome);
            if (pauseCloseButton != null) pauseCloseButton.onClick.AddListener(() => lm.Resume());
            if (pauseOpenButton != null) pauseOpenButton.onClick.AddListener(() => lm.Pause());

            continueButton.onClick.AddListener(() => lm.ContinueWithoutTimer());
            timeOverRestartButton.onClick.AddListener(AskRestart);
            timeOverHomeButton.onClick.AddListener(AskHome);

            clearRetryButton.onClick.AddListener(() => lm.Restart());
            clearShopButton.onClick.AddListener(() => lm.GoShop());
            clearHomeButton.onClick.AddListener(() => lm.GoLevelSelect());

            lm.OnStateChanged += Refresh;
            Refresh(lm.State);
        }

        void OnDestroy()
        {
            if (lm != null) lm.OnStateChanged -= Refresh;
        }

        void Update()
        {
            if (lm == null || !GameInput.PauseDown) return;

            if (confirm != null && confirm.IsOpen) confirm.Cancel();
            else if (lm.State == PlayState.Playing) lm.Pause();
            else if (lm.State == PlayState.Paused) lm.Resume();
        }

        void Refresh(PlayState s)
        {
            pausePanel.SetActive(s == PlayState.Paused);
            timeOverPanel.SetActive(s == PlayState.TimeOver);
            clearPanel.SetActive(s == PlayState.Cleared);
            if (pauseOpenButton != null) pauseOpenButton.gameObject.SetActive(s == PlayState.Playing);

            if (s == PlayState.Paused) Select(resumeButton);
            if (s == PlayState.TimeOver) Select(continueButton); // 이어하기가 먼저 선택
            if (s == PlayState.Cleared) StartCoroutine(FillClear());
        }

        IEnumerator FillClear()
        {
            if (clearStampIcon != null) clearStampIcon.gameObject.SetActive(lm.LastStamp);
            if (clearUnlockBadge != null) clearUnlockBadge.SetActive(lm.LastUnlockedLevel >= 0);
            Select(clearRetryButton);

            // 코인이 하나씩 튀어나옴
            if (clearCoinRow != null && clearCoinTemplate != null)
            {
                clearCoinTemplate.gameObject.SetActive(false);
                for (int i = 0; i < lm.LastReward; i++)
                {
                    var c = Instantiate(clearCoinTemplate, clearCoinRow);
                    c.gameObject.SetActive(true);
                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.unscaledDeltaTime * 4f;
                        float k = Mathf.Clamp01(t);
                        c.rectTransform.localScale = Vector3.one * (k < 0.7f ? k / 0.7f * 1.25f : Mathf.Lerp(1.25f, 1f, (k - 0.7f) / 0.3f));
                        yield return null;
                    }
                }
            }
        }

        void AskRestart() => confirm.Show(restartIcon, () => lm.Restart());
        void AskHome() => confirm.Show(homeIcon, () => lm.GoHome());

        static void Select(Button b)
        {
            if (b != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
    }
}
