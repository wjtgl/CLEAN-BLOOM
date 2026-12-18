using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CleanBloom
{
    /// <summary>
    /// 테스트용 치트. 씬에 따로 놓지 않아도 게임이 시작되면 자동으로 생긴다.
    /// F1: 남은 시간 1분 감소 (0이 되면 게임오버 화면).
    /// 출시 빌드에서 끄려면 CheatManager.Enabled = false 로 바꾸거나 아래 기본값을 false로.
    /// </summary>
    public class CheatManager : MonoBehaviour
    {
        public static bool Enabled = true;
        public const float ReduceSeconds = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (FindFirstObjectByType<CheatManager>() != null) return;
            var go = new GameObject("CheatManager");
            DontDestroyOnLoad(go);
            go.AddComponent<CheatManager>();
        }

        void Update()
        {
            if (!Enabled) return;
            if (ReduceTimeDown && LevelManager.Instance != null)
                LevelManager.Instance.CheatReduceTime(ReduceSeconds);
        }

        static bool ReduceTimeDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.F1);
#endif
            }
        }
    }
}
