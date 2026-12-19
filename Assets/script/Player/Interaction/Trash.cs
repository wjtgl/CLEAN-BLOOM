using UnityEngine;

namespace CleanBloom
{
    /// <summary>바닥 쓰레기. 주우면 봉투에 ID가 들어가고, 화로에 넣어야 진행도에 집계된다.</summary>
    public class Trash : Interactable
    {
        [Tooltip("비우면 자동 생성")]
        public string trashId;

        internal Transform CupModel { get; set; }
        internal float CupGripScale { get; set; }
        public override ToolKind Tool => ToolKind.Hand;

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(trashId))
                trashId = gameObject.scene.name + "/" + name + "/" + System.Guid.NewGuid().ToString("N");
        }

        public override bool CanInteract(PlayerEquipment eq, out NeedHint need)
        {
            need = eq.BagFull ? NeedHint.Furnace : NeedHint.None;
            return need == NeedHint.None;
        }

        public override float GetDuration(PlayerEquipment eq) => ShopSystem.PickupTime; // CSV BAG/PICKUP

        public override void OnWorkCompleted(PlayerEquipment eq)
        {
            eq.AddTrash(trashId);
            gameObject.SetActive(false);
            if (LevelManager.Instance != null) LevelManager.Instance.NotifyPickedUp();
        }
    }
}
