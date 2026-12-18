using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>ShopUpgrades.csv 한 줄 = 장비 하나의 한 단계.</summary>
    [Serializable]
    public class UpgradeLevelData
    {
        public string itemId;        // BAG, MOP, TANK, NOZZLE
        public string nameKo;
        public int level;            // 0 = 기본
        public int cost;             // 이 단계로 올리는 가격(코인)
        public int capacity;         // 봉투 개수 / 걸레 곳 / 물통 칸 (노즐은 0)
        public string workAction;    // PICKUP, WIPE, SPRAY, NONE
        public float workSeconds;    // 줍기/닦기/분사 시간
        public string stationAction; // FURNACE, RINSE, REFILL, NONE
        public float stationSeconds; // 화로/세척/보충 시간
    }

    /// <summary>CoinRewards.csv 한 줄 = 맵 하나의 보상.</summary>
    [Serializable]
    public class MapRewardData
    {
        public string mapId;         // CAFE, LAUNDRY, POTTERY, PIER
        public string nameKo;
        public int firstClearCoins;
        public int repeatClearCoins;
        public bool allowAfterContinue; // 5분 경과 후 이어하기로 끝내도 코인을 줄지
        public int practiceCoins;
    }

    /// <summary>TimerSettings.csv 한 줄 = 맵 하나의 제한 시간과 게이지 색 기준.</summary>
    [Serializable]
    public class TimerData
    {
        public string mapId;
        public float timeLimitSeconds = 300f;   // 제한 시간
        public float warningSeconds = 60f;      // 이때 경고(종 한 번, 시계 맥박)
        public float yellowBelowSeconds = 150f; // 남은 시간이 이 아래면 노랑
        public float orangeBelowSeconds = 60f;  // 주황
        public float coralBelowSeconds = 30f;   // 코랄(빨강)
    }

    /// <summary>
    /// 기획 데이터(CSV)를 읽어 두는 곳. 상점 가격·장비 용량·작업 시간, 맵 클리어 보상을 여기서 가져간다.
    /// 파일 위치: Assets/Resources/Data/ShopUpgrades.csv, CoinRewards.csv, TimerSettings.csv
    /// CSV만 고치면 코드 수정 없이 수치가 바뀐다. 파일이 없거나 읽지 못하면 기획서 기본값을 쓴다.
    /// </summary>
    public static class DataManager
    {
        public const string ShopUpgradesPath = "Data/ShopUpgrades";
        public const string CoinRewardsPath = "Data/CoinRewards";
        public const string TimerSettingsPath = "Data/TimerSettings";

        /// <summary>GameSession 레벨 순서와 같은 맵 ID.</summary>
        public static readonly string[] MapIds = { "CAFE", "LAUNDRY", "POTTERY", "PIER" };
        static readonly string[] ItemIds = { "BAG", "MOP", "TANK", "NOZZLE" }; // UpgradeType 순서

        static Dictionary<string, List<UpgradeLevelData>> upgrades;
        static Dictionary<string, MapRewardData> rewards;
        static Dictionary<string, TimerData> timers;

        public static bool Loaded => upgrades != null;

        public static void EnsureLoaded()
        {
            if (upgrades == null) Reload();
        }

        /// <summary>CSV를 다시 읽는다(에디터 메뉴 CleanBloom → 데이터 다시 읽기).</summary>
        public static void Reload()
        {
            upgrades = new Dictionary<string, List<UpgradeLevelData>>();
            rewards = new Dictionary<string, MapRewardData>();
            timers = new Dictionary<string, TimerData>();

            foreach (var row in ReadCsv(ShopUpgradesPath))
            {
                var d = new UpgradeLevelData
                {
                    itemId = Str(row, "item_id").ToUpperInvariant(),
                    nameKo = Str(row, "item_name_ko"),
                    level = Int(row, "level"),
                    cost = Int(row, "cost_coins"),
                    capacity = Int(row, "capacity"),
                    workAction = Str(row, "work_action"),
                    workSeconds = Float(row, "work_seconds"),
                    stationAction = Str(row, "station_action"),
                    stationSeconds = Float(row, "station_seconds"),
                };
                if (string.IsNullOrEmpty(d.itemId)) continue;
                if (!upgrades.TryGetValue(d.itemId, out var list)) upgrades[d.itemId] = list = new List<UpgradeLevelData>();
                list.Add(d);
            }
            foreach (var list in upgrades.Values) list.Sort((a, b) => a.level.CompareTo(b.level));

            foreach (var row in ReadCsv(CoinRewardsPath))
            {
                var r = new MapRewardData
                {
                    mapId = Str(row, "map_id").ToUpperInvariant(),
                    nameKo = Str(row, "map_name_ko"),
                    firstClearCoins = Int(row, "first_clear_coins"),
                    repeatClearCoins = Int(row, "repeat_clear_coins"),
                    allowAfterContinue = Int(row, "allow_after_continue") != 0,
                    practiceCoins = Int(row, "practice_coins"),
                };
                if (!string.IsNullOrEmpty(r.mapId)) rewards[r.mapId] = r;
            }

            foreach (var row in ReadCsv(TimerSettingsPath))
            {
                var t = new TimerData
                {
                    mapId = Str(row, "map_id").ToUpperInvariant(),
                    timeLimitSeconds = FloatOr(row, "time_limit_seconds", 300f),
                    warningSeconds = FloatOr(row, "warning_seconds", 60f),
                    yellowBelowSeconds = FloatOr(row, "yellow_below_seconds", 150f),
                    orangeBelowSeconds = FloatOr(row, "orange_below_seconds", 60f),
                    coralBelowSeconds = FloatOr(row, "coral_below_seconds", 30f),
                };
                if (string.IsNullOrEmpty(t.mapId)) continue;
                if (t.timeLimitSeconds <= 0f) t.timeLimitSeconds = 300f;
                timers[t.mapId] = t;
            }

            FillDefaults();
        }

        /// <summary>맵의 제한 시간·경고·게이지 색 기준 (TimerSettings.csv).</summary>
        public static TimerData GetTimer(int levelIndex)
        {
            EnsureLoaded();
            string id = levelIndex >= 0 && levelIndex < MapIds.Length ? MapIds[levelIndex] : MapIds[0];
            return timers.TryGetValue(id, out var t) ? t : new TimerData { mapId = id };
        }

        // ───────── 조회 ─────────

        public static string ItemId(UpgradeType t) => ItemIds[(int)t];

        /// <summary>장비의 해당 단계 데이터(범위를 벗어나면 가장 가까운 단계).</summary>
        public static UpgradeLevelData GetUpgrade(UpgradeType t, int level)
        {
            EnsureLoaded();
            var list = upgrades[ItemId(t)];
            return list[Mathf.Clamp(level, 0, list.Count - 1)];
        }

        /// <summary>장비의 최대 단계(CSV에 있는 마지막 level).</summary>
        public static int MaxLevel(UpgradeType t)
        {
            EnsureLoaded();
            var list = upgrades[ItemId(t)];
            return list[list.Count - 1].level;
        }

        public static MapRewardData GetReward(int levelIndex)
        {
            EnsureLoaded();
            string id = levelIndex >= 0 && levelIndex < MapIds.Length ? MapIds[levelIndex] : "";
            return rewards.TryGetValue(id, out var r) ? r : rewards[MapIds[0]];
        }

        // ───────── 기본값 (CSV가 없거나 줄이 빠졌을 때) ─────────

        static void FillDefaults()
        {
            AddDefault("BAG", "수거 봉투", new[] { 3, 4, 5 }, "PICKUP", new[] { 3f, 2.5f, 2f }, "FURNACE", new[] { 2f, 1.9f, 1.8f });
            AddDefault("MOP", "걸레", new[] { 3, 4, 5 }, "WIPE", new[] { 5f, 4.5f, 4f }, "RINSE", new[] { 3f, 2.8f, 2.6f });
            AddDefault("TANK", "물통", new[] { 2, 3, 4 }, "NONE", new[] { 0f, 0f, 0f }, "REFILL", new[] { 3f, 2.8f, 2.6f });
            AddDefault("NOZZLE", "분사 노즐", new[] { 0, 0, 0 }, "SPRAY", new[] { 6f, 5f, 4f }, "NONE", new[] { 0f, 0f, 0f });

            for (int i = 0; i < MapIds.Length; i++)
            {
                if (rewards.ContainsKey(MapIds[i])) continue;
                rewards[MapIds[i]] = new MapRewardData
                {
                    mapId = MapIds[i], nameKo = GameSession.LevelNames[i],
                    firstClearCoins = 2, repeatClearCoins = 1, allowAfterContinue = true, practiceCoins = 0
                };
            }
        }

        static void AddDefault(string id, string name, int[] cap, string work, float[] workSec, string station, float[] stationSec)
        {
            if (upgrades.TryGetValue(id, out var existing) && existing.Count > 0) return;
            Debug.LogWarning($"[DataManager] {id} 데이터가 CSV에 없어서 기본값을 써요.");
            var list = new List<UpgradeLevelData>();
            for (int lv = 0; lv < cap.Length; lv++)
                list.Add(new UpgradeLevelData
                {
                    itemId = id, nameKo = name, level = lv, cost = lv, capacity = cap[lv],
                    workAction = work, workSeconds = workSec[lv], stationAction = station, stationSeconds = stationSec[lv]
                });
            upgrades[id] = list;
        }

        // ───────── CSV 읽기 ─────────

        static List<Dictionary<string, string>> ReadCsv(string resourcePath)
        {
            var rows = new List<Dictionary<string, string>>();
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogWarning($"[DataManager] Resources/{resourcePath}.csv 를 찾지 못했어요. 기본값을 써요.");
                return rows;
            }

            string text = asset.text.Replace("\uFEFF", "").Replace("\r\n", "\n").Replace('\r', '\n');
            var lines = text.Split('\n');
            string[] header = null;
            foreach (var raw in lines)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var cells = SplitLine(raw);
                if (header == null)
                {
                    header = cells.ToArray();
                    for (int i = 0; i < header.Length; i++) header[i] = header[i].Trim().ToLowerInvariant();
                    continue;
                }
                var row = new Dictionary<string, string>();
                for (int i = 0; i < header.Length && i < cells.Count; i++) row[header[i]] = cells[i].Trim();
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>쉼표로 나누되 "따옴표, 안의 쉼표"는 한 칸으로 본다.</summary>
        static List<string> SplitLine(string line)
        {
            var cells = new List<string>();
            var sb = new System.Text.StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (c == ',' && !quoted)
                {
                    cells.Add(sb.ToString());
                    sb.Length = 0;
                }
                else sb.Append(c);
            }
            cells.Add(sb.ToString());
            return cells;
        }

        static string Str(Dictionary<string, string> row, string key) => row.TryGetValue(key, out var v) ? v : "";

        static int Int(Dictionary<string, string> row, string key)
        {
            int.TryParse(Str(row, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v);
            return v;
        }

        static float FloatOr(Dictionary<string, string> row, string key, float fallback)
        {
            return float.TryParse(Str(row, key), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        static float Float(Dictionary<string, string> row, string key)
        {
            float.TryParse(Str(row, key), NumberStyles.Float, CultureInfo.InvariantCulture, out float v);
            return v;
        }
    }
}
