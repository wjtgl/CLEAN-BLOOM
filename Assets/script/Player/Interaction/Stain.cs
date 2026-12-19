using UnityEngine;

namespace CleanBloom
{
    public enum StainType { Mop, Spray }

    // Stain.shader의 _Pattern 번호. 앞 네 종류는 분사, 뒤 네 종류는 걸레로 지운다.
    public enum DepositType
    {
        DryMud = 0, Detergent = 1, FiredClay = 2, SeaSalt = 3,
        Footprints = 4, SoapyBubbles = 5, SoftClay = 6, WetPrints = 7
    }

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
        MeshRenderer relief;
        MaterialPropertyBlock properties;
        float strokePhase, height;
        bool focused;

        internal bool HasRelief => relief != null;

        internal void BindRelief(MeshRenderer surface)
        {
            relief = surface;
            height = surface.sharedMaterial.GetFloat("_Relief");
            properties = new MaterialPropertyBlock();
        }

        // Mark 메시의 UV2에는 도구가 각 지점을 처음 지나는 시간이 저장돼 있다.
        // 같은 경로로 패드와 물줄기를 움직여 지나간 자리에만 바닥이 드러나게 한다.
        internal Vector3 StrokeContact
        {
            get
            {
                bool spray = type == StainType.Spray;
                float swing = Mathf.Cos(strokePhase * Mathf.PI * (spray ? 10 : 8));
                var point = new Vector3(swing * (spray ? .31f : .18f),
                    spray ? height * .65f : .002f, .38f - .76f * strokePhase);
                return relief.transform.TransformPoint(point);
            }
        }

        public override void SetHighlight(bool on)
        {
            if (!HasRelief)
            {
                base.SetHighlight(on);
                return;
            }
            if (focused == on) return;
            focused = on;
            properties.SetFloat("_Focus", on ? 1f : 0f);
            relief.SetPropertyBlock(properties);
        }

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
            if (HasRelief)
            {
                bool spray = type == StainType.Spray;
                strokePhase = spray ? Mathf.Lerp(.02f, .94f, t) : Mathf.Lerp(.055f, .865f, t);
                properties.SetFloat("_Progress", t > 0 ? strokePhase : 0f);
                relief.SetPropertyBlock(properties);
                return;
            }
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
