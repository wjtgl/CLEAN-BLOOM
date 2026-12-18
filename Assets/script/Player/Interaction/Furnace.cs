using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 화로(불꽃). 클릭 한 번 → 봉투를 비운다(시간은 CSV BAG/FURNACE). 한 개만 담겨도 투입 가능.
    /// 봉투 안의 쓰레기 ID만큼 진행도가 오른다. 범위(2m) 밖으로 나가면 취소되고 봉투는 그대로.
    /// </summary>
    public class Furnace : Interactable
    {
        [Header("연출(선택)")]
        public Transform lid;
        public float lidOpenAngle = 70f;
        public ParticleSystem burnFx;
        public AudioSource lidSound;

        Quaternion lidClosed;

        public override ToolKind Tool => ToolKind.Furnace;

        void Reset() { interactRange = 2f; }

        protected override void Awake()
        {
            base.Awake();
            if (lid != null) lidClosed = lid.localRotation;
        }

        public override bool CanInteract(PlayerEquipment eq, out NeedHint need)
        {
            need = eq.BagCount == 0 ? NeedHint.Nothing : NeedHint.None;
            return need == NeedHint.None;
        }

        public override float GetDuration(PlayerEquipment eq) => ShopSystem.FurnaceTime; // CSV BAG/FURNACE

        public override void OnWorkStarted(PlayerEquipment eq)
        {
            if (lidSound != null) lidSound.Play();
        }

        public override void OnWorkProgress(float t)
        {
            if (lid != null)
                lid.localRotation = lidClosed * Quaternion.Euler(-Mathf.Sin(t * Mathf.PI) * lidOpenAngle, 0f, 0f);
        }

        public override void OnWorkCancelled()
        {
            if (lid != null) lid.localRotation = lidClosed;
        }

        public override void OnWorkCompleted(PlayerEquipment eq)
        {
            if (lid != null) lid.localRotation = lidClosed;
            var ids = eq.EmptyBag();
            if (burnFx != null) burnFx.Play();
            if (LevelManager.Instance != null) LevelManager.Instance.ReportTrashBurned(ids);
        }
    }
}
