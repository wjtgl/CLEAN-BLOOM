using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 급수대(물방울). 어디를 눌러도 같은 동작: 걸레 세척 + 물통 가득 채우기를 한 번에(시간은 CSV RINSE/REFILL 중 긴 쪽).
    /// 둘 다 깨끗하고 가득 차 있으면 체크 메시지만 보여 준다.
    /// 범위(2m) 밖으로 나가면 취소, 완료 전에는 장비 상태를 바꾸지 않는다.
    /// </summary>
    public class WaterStation : Interactable
    {
        [Header("연출(선택)")]
        public ParticleSystem waterFx;
        public AudioSource waterSound;

        public override ToolKind Tool => ToolKind.WaterStation;

        void Reset() { interactRange = 2f; }

        public override bool CanInteract(PlayerEquipment eq, out NeedHint need)
        {
            need = eq.NeedsService ? NeedHint.None : NeedHint.AllGood;
            return need == NeedHint.None;
        }

        /// <summary>걸레 세척(MOP/RINSE)과 물 보충(TANK/REFILL)을 동시에 하므로, 필요한 것 중 긴 시간.</summary>
        public override float GetDuration(PlayerEquipment eq)
        {
            float rinse = eq.MopDirt > 0 ? ShopSystem.RinseTime : 0f;
            float refill = eq.Water < eq.WaterCapacity ? ShopSystem.RefillTime : 0f;
            return Mathf.Max(rinse, refill);
        }

        public override void OnWorkStarted(PlayerEquipment eq)
        {
            if (waterFx != null) waterFx.Play();
            if (waterSound != null) waterSound.Play();
        }

        public override void OnWorkCancelled()
        {
            if (waterFx != null) waterFx.Stop();
            if (waterSound != null) waterSound.Stop();
        }

        public override void OnWorkCompleted(PlayerEquipment eq)
        {
            if (waterFx != null) waterFx.Stop();
            eq.Service();
        }
    }
}
