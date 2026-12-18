using System;
using System.Collections;
using UnityEngine;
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
            Refresh();
            int justUnlocked = GameSession.JustUnlockedLevel;
            if (justUnlocked >= 0 && justUnlocked < cards.Length)
            {
                GameSession.JustUnlockedLevel = -1;
                StartBlink(justUnlocked, nextBorder, Color.white, 4); // 새로 열린 장소가 빛남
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
            StartBlink(need, blinkColor, BorderColor(need), 3);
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
    }
}
