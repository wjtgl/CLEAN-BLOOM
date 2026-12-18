using UnityEngine;

namespace CleanBloom
{
    public enum StainType { Mop, Spray }

    /// <summary>
    /// 바닥 얼룩. Mop = 걸레(걸레 오염 1칸), Spray = 분사(물 1칸). 작업 시간은 ShopUpgrades.csv.
    /// 도구 칸은 '완료할 때만' 사용한다. 중간에 멀어지면 닦은 양을 저장한다.
    /// </summary>
    public class Stain : Interactable
    {
        public StainType type = StainType.Mop;
        [Tooltip("다 지워졌을 때 생성할 이펙트(민트 원/별빛). 없어도 됨")]
        public GameObject cleanEffectPrefab;
        [Tooltip("닦을수록 이 비율만큼 작아진다")]
        [Range(0f, 1f)] public float shrinkWhileCleaning = 0.7f;

        Vector3 baseScale;

        public override ToolKind Tool => type == StainType.Mop ? ToolKind.Mop : ToolKind.Spray;

        protected override void Awake()
        {
            base.Awake();
            keepProgressWhenInterrupted = true;
            baseScale = transform.localScale;
        }

        public override bool CanInteract(PlayerEquipment eq, out NeedHint need)
        {
            bool blocked = type == StainType.Mop ? eq.MopFull : eq.WaterEmpty;
            need = blocked ? NeedHint.WaterStation : NeedHint.None;
            return !blocked;
        }

        // 시간은 CSV: 걸레 MOP/WIPE, 분사 NOZZLE/SPRAY
        public override float GetDuration(PlayerEquipment eq) => type == StainType.Mop ? ShopSystem.WipeTime : ShopSystem.SprayTime;

        public override void OnWorkProgress(float t)
        {
            float s = 1f - shrinkWhileCleaning * t;
            transform.localScale = new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s);
        }

        public override void OnWorkCompleted(PlayerEquipment eq)
        {
            if (type == StainType.Mop) eq.AddMopDirt();
            else eq.UseWater();

            if (cleanEffectPrefab != null)
            {
                var fx = Instantiate(cleanEffectPrefab, transform.position + Vector3.up * 0.02f, Quaternion.identity);
                Destroy(fx, 3f);
            }

            gameObject.SetActive(false);
            if (LevelManager.Instance != null) LevelManager.Instance.ReportStainCleaned();
        }
    }
}
