using System;
using UnityEngine;

namespace CleanBloom
{
    [Serializable]
    public class SaveData
    {
        public int coins;
        public bool[] completed = new bool[4]; // 한 번이라도 완료
        public bool[] stamp = new bool[4];     // 5분 안에 완료(꽃 도장)
        public int[] upgrade = new int[4];     // UpgradeType 순서: 봉투, 걸레, 물통, 노즐
    }

    /// <summary>코인, 맵 해금, 꽃 도장, 장비 단계를 PlayerPrefs(JSON)에 저장한다.</summary>
    public static class SaveSystem
    {
        const string Key = "CleanBloom.Save.v1";
        static SaveData data;

        /// <summary>저장 데이터가 바뀔 때마다 호출(코인/업그레이드/해금 UI, 장비 모양 갱신).</summary>
        public static event Action OnChanged;

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            if (data == null) data = new SaveData();
            int n = GameSession.LevelCount;
            data.completed = Fix(data.completed, n);
            data.stamp = Fix(data.stamp, n);
            data.upgrade = Fix(data.upgrade, 4);
        }

        static T[] Fix<T>(T[] arr, int n)
        {
            if (arr == null) return new T[n];
            if (arr.Length < n) Array.Resize(ref arr, n);
            return arr;
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }

        /// <summary>카페 → 세탁소 → 공방 → 선착장 순서로, 앞 맵을 처음 완료하면 다음 맵이 열린다.</summary>
        public static bool IsUnlocked(int level) => level <= 0 || Data.completed[level - 1];
        public static bool IsCompleted(int level) => Data.completed[level];
        public static bool HasStamp(int level) => Data.stamp[level];

        /// <summary>
        /// 완료 기록. 보상은 CoinRewards.csv (DataManager): 첫 완료 first_clear_coins, 다시 완료 repeat_clear_coins.
        /// 이어하기로 끝냈는데 allow_after_continue = 0 이면 코인 없음(해금·완료 기록은 그대로).
        /// </summary>
        public static int RecordClear(int level, bool withinTime, bool usedContinue, out bool firstClear)
        {
            firstClear = !Data.completed[level];
            var r = DataManager.GetReward(level);
            int reward = firstClear ? r.firstClearCoins : r.repeatClearCoins;
            if (usedContinue && !r.allowAfterContinue) reward = 0;
            Data.coins += reward;
            Data.completed[level] = true;
            if (withinTime) Data.stamp[level] = true; // 한 번 얻은 도장은 사라지지 않음
            Save();
            return reward;
        }

        public static void ResetAll()
        {
            data = new SaveData();
            Save();
        }
    }
}
