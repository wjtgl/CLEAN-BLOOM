using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanBloom
{
    public enum PlayState { Playing, Paused, TimeOver, Clearing, Cleared }

    /// <summary>
    /// 한 판의 진행: 청소 대상 집계, 5분 타이머, 일시정지, 5분 경과(이어하기), 클리어 보상.
    /// 레벨 씬마다 하나 둔다.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Tooltip("0=카페, 1=세탁소, 2=공방, 3=선착장. 씬 이름이 Level1~4면 자동으로 맞춰진다.")]
        public int levelIndex = 0;
        [Tooltip("켜면 제한 시간을 TimerSettings.csv에서 가져옴(아래 값 무시)")]
        public bool useDataTimer = true;
        public float timeLimit = 300f;
        public float warningSeconds = 60f;
        /// <summary>게이지 색 기준 등 (TimerSettings.csv)</summary>
        public TimerData TimerSettings { get; private set; }
        [Tooltip("마지막 청소 후 결과 화면이 뜨기까지(완료 연출 시간)")]
        public float clearResultDelay = 1.5f;

        public PlayState State { get; private set; } = PlayState.Playing;
        public float Remaining { get; private set; }
        /// <summary>5분 경과 후 '이어하기'를 고르면 true (시계 없이 계속).</summary>
        public bool TimerDisabled { get; private set; }

        public int Total { get; private set; }
        public int Done { get; private set; }
        public int StainsTotal { get; private set; }
        public int StainsDone { get; private set; }
        public bool FloorClean => StainsDone >= StainsTotal;

        // 결과 화면용
        public int LastReward { get; private set; }
        public bool LastFirstClear { get; private set; }
        public bool LastStamp { get; private set; }
        public int LastUnlockedLevel { get; private set; } = -1;

        public bool CanPlay => State == PlayState.Playing;

        public event Action OnProgressChanged;
        public event Action<PlayState> OnStateChanged;
        /// <summary>마지막 얼룩까지 닦았을 때(바닥 전체 빛 연출용).</summary>
        public event Action OnFloorCleaned;
        /// <summary>남은 시간이 경고 시간(기본 60초)이 되는 순간 한 번.</summary>
        public event Action OnOneMinuteLeft;

        readonly HashSet<string> burnedIds = new HashSet<string>();
        bool oneMinuteFired;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Remaining = timeLimit;
            int idx = Array.IndexOf(GameSession.LevelScenes, gameObject.scene.name);
            if (idx >= 0) levelIndex = idx;

            TimerSettings = DataManager.GetTimer(levelIndex);
            if (useDataTimer)
            {
                timeLimit = TimerSettings.timeLimitSeconds;
                warningSeconds = TimerSettings.warningSeconds;
            }
            Remaining = timeLimit;
        }

        void Start()
        {
            int trash = FindObjectsByType<Trash>(FindObjectsSortMode.None).Length;
            StainsTotal = FindObjectsByType<Stain>(FindObjectsSortMode.None).Length;
            Total = trash + StainsTotal;
            SetMenuMode(false);
            OnProgressChanged?.Invoke();
            OnStateChanged?.Invoke(State);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (State != PlayState.Playing || TimerDisabled) return;

            Remaining -= Time.deltaTime;
            if (!oneMinuteFired && Remaining <= warningSeconds)
            {
                oneMinuteFired = true;
                OnOneMinuteLeft?.Invoke();
            }
            if (Remaining <= 0f)
            {
                Remaining = 0f;
                EnterTimeOver();
            }
        }

        // ───────── 진행 집계 ─────────

        /// <summary>화로 투입 완료 시 호출. 봉투 안의 고유 ID만 완료로 센다(중복 무시).</summary>
        public void ReportTrashBurned(IEnumerable<string> ids)
        {
            int added = 0;
            foreach (var id in ids)
                if (burnedIds.Add(id)) added++;
            if (added == 0) return;
            Done += added;
            OnProgressChanged?.Invoke();
            CheckClear();
        }

        public void ReportStainCleaned()
        {
            StainsDone++;
            Done++;
            OnProgressChanged?.Invoke();
            if (FloorClean) OnFloorCleaned?.Invoke();
            CheckClear();
        }

        /// <summary>쓰레기를 주웠을 때(진행도는 안 오르지만 HUD 갱신용).</summary>
        public void NotifyPickedUp() => OnProgressChanged?.Invoke();

        void CheckClear()
        {
            if (Done >= Total && State == PlayState.Playing)
                StartCoroutine(ClearRoutine());
        }

        IEnumerator ClearRoutine()
        {
            bool inTime = !TimerDisabled; // 300초 정각에 끝나도 아직 Playing이면 도장 지급
            bool first;
            LastReward = SaveSystem.RecordClear(levelIndex, inTime, TimerDisabled, out first);
            LastFirstClear = first;
            LastStamp = inTime;
            LastUnlockedLevel = (first && levelIndex + 1 < GameSession.LevelCount) ? levelIndex + 1 : -1;
            if (LastUnlockedLevel >= 0) GameSession.JustUnlockedLevel = LastUnlockedLevel;
            GameSession.SelectedLevel = levelIndex;

            SetState(PlayState.Clearing);
            PlayerController.InputLocked = true;
            yield return new WaitForSecondsRealtime(clearResultDelay);
            SetMenuMode(true);
            SetState(PlayState.Cleared);
        }

        // ───────── 일시정지 / 5분 경과 ─────────

        public void Pause()
        {
            if (State != PlayState.Playing) return;
            Time.timeScale = 0f;
            SetMenuMode(true);
            SetState(PlayState.Paused);
        }

        public void Resume()
        {
            if (State != PlayState.Paused) return;
            Time.timeScale = 1f;
            SetMenuMode(false);
            SetState(PlayState.Playing);
        }

        /// <summary>치트: 남은 시간을 줄인다(0 이하가 되면 다음 프레임에 게임오버).</summary>
        public void CheatReduceTime(float seconds)
        {
            if (State != PlayState.Playing || TimerDisabled) return;
            Remaining = Mathf.Max(0f, Remaining - seconds);
            Debug.Log($"[Cheat] 남은 시간 {Mathf.CeilToInt(Remaining)}초");
        }

        void EnterTimeOver()
        {
            Time.timeScale = 0f;
            SetMenuMode(true);
            SetState(PlayState.TimeOver);
        }

        /// <summary>5분 경과 후 이어하기: 청소 상태 유지, 시간제한 해제.</summary>
        public void ContinueWithoutTimer()
        {
            if (State != PlayState.TimeOver) return;
            TimerDisabled = true;
            Time.timeScale = 1f;
            SetMenuMode(false);
            SetState(PlayState.Playing);
        }

        /// <summary>다시 시작: 청소 상태와 시계를 초기화(코인, 장비, 맵, 도장은 저장돼 있으므로 유지).</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void GoHome() => GameSession.LoadMainMenu(openLevelSelect: false);
        public void GoLevelSelect() => GameSession.LoadMainMenu(openLevelSelect: true);
        public void GoShop() => GameSession.LoadMainMenu(openLevelSelect: true, openShop: true);

        void SetState(PlayState s)
        {
            State = s;
            OnStateChanged?.Invoke(s);
        }

        static void SetMenuMode(bool menu)
        {
            PlayerController.InputLocked = menu;
            PlayerController.LockCursor(!menu);
        }
    }
}
