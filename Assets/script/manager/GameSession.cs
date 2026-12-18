using UnityEngine;
using UnityEngine.SceneManagement;

namespace CleanBloom
{
    /// <summary>씬 이름, 선택한 레벨, 씬 사이에 넘길 플래그를 모아 둔 곳.</summary>
    public static class GameSession
    {
        public const string MainMenuScene = "MainMenu";

        public static readonly string[] LevelNames = { "온실 카페", "셀프 세탁소", "도예 공방", "바닷가 선착장" };
        public static readonly string[] LevelScenes = { "Level1", "Level2", "Level3", "Level4" };
        public static int LevelCount => LevelScenes.Length;

        /// <summary>마지막으로 고른 레벨(레벨 선택 화면에서 기본 선택).</summary>
        public static int SelectedLevel = 0;

        /// <summary>결과 화면에서 '상점'을 누르고 메인 씬으로 돌아왔을 때 상점을 바로 연다.</summary>
        public static bool OpenShopOnMenu;

        /// <summary>결과 화면에서 돌아왔을 때 레벨 선택 화면을 바로 연다.</summary>
        public static bool OpenLevelSelectOnMenu;

        /// <summary>방금 새로 열린 레벨(레벨 선택에서 빛나게 표시). 없으면 -1.</summary>
        public static int JustUnlockedLevel = -1;

        public static void LoadLevel(int index)
        {
            SelectedLevel = Mathf.Clamp(index, 0, LevelCount - 1);
            Time.timeScale = 1f;
            SceneManager.LoadScene(LevelScenes[SelectedLevel]);
        }

        public static void LoadMainMenu(bool openLevelSelect = false, bool openShop = false)
        {
            OpenLevelSelectOnMenu = openLevelSelect;
            OpenShopOnMenu = openShop;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuScene);
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
