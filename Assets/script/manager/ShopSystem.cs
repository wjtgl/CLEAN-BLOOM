using UnityEngine;

namespace CleanBloom
{
    public enum UpgradeType { Bag = 0, Mop = 1, WaterTank = 2, Nozzle = 3 }

    /// <summary>
    /// 장비 상점 시스템. 가격·용량·작업 시간은 모두 DataManager(ShopUpgrades.csv)에서 가져오고,
    /// 보유 코인과 구매 단계는 SaveSystem에 저장한다.
    /// </summary>
    public static class ShopSystem
    {
        // ───────── 단계 / 가격 / 구매 ─────────

        public static int Level(UpgradeType t) => SaveSystem.Data.upgrade[(int)t];
        public static int MaxLevel(UpgradeType t) => DataManager.MaxLevel(t);
        public static bool IsMax(UpgradeType t) => Level(t) >= MaxLevel(t);

        /// <summary>다음 단계 가격(CSV cost_coins). 최대 단계면 0.</summary>
        public static int NextPrice(UpgradeType t) => IsMax(t) ? 0 : DataManager.GetUpgrade(t, Level(t) + 1).cost;

        public static bool CanAfford(UpgradeType t) => !IsMax(t) && SaveSystem.Data.coins >= NextPrice(t);

        /// <summary>코인을 차감하고 단계를 저장한다. 잔액 부족/최대 단계면 false.</summary>
        public static bool TryBuy(UpgradeType t)
        {
            if (!CanAfford(t)) return false;
            var d = SaveSystem.Data;
            d.coins -= NextPrice(t);
            d.upgrade[(int)t]++;
            SaveSystem.Save();
            return true;
        }

        public static string Name(UpgradeType t) => DataManager.GetUpgrade(t, 0).nameKo;

        // ───────── 현재 단계 수치 (CSV) ─────────

        static UpgradeLevelData Cur(UpgradeType t) => DataManager.GetUpgrade(t, Level(t));

        public static int BagCapacity => Mathf.Max(1, Cur(UpgradeType.Bag).capacity);
        public static int MopCapacity => Mathf.Max(1, Cur(UpgradeType.Mop).capacity);
        public static int WaterCapacity => Mathf.Max(1, Cur(UpgradeType.WaterTank).capacity);

        /// <summary>쓰레기 줍기 시간 (BAG / PICKUP)</summary>
        public static float PickupTime => Cur(UpgradeType.Bag).workSeconds;
        /// <summary>화로 투입 시간 (BAG / FURNACE)</summary>
        public static float FurnaceTime => Cur(UpgradeType.Bag).stationSeconds;
        /// <summary>걸레질 시간 (MOP / WIPE)</summary>
        public static float WipeTime => Cur(UpgradeType.Mop).workSeconds;
        /// <summary>걸레 세척 시간 (MOP / RINSE)</summary>
        public static float RinseTime => Cur(UpgradeType.Mop).stationSeconds;
        /// <summary>물 보충 시간 (TANK / REFILL)</summary>
        public static float RefillTime => Cur(UpgradeType.WaterTank).stationSeconds;
        /// <summary>분사 시간 (NOZZLE / SPRAY)</summary>
        public static float SprayTime => Cur(UpgradeType.Nozzle).workSeconds;

        /// <summary>상점에 칸으로 보여 줄 값: 용량(봉투·걸레·물통) 또는 분사 초(노즐, 적을수록 빠름).</summary>
        public static int DisplayCount(UpgradeType t, int level)
        {
            var d = DataManager.GetUpgrade(t, level);
            return t == UpgradeType.Nozzle ? Mathf.RoundToInt(d.workSeconds) : d.capacity;
        }
    }
}
