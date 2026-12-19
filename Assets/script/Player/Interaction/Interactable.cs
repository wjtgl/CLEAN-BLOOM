using UnityEngine;

namespace CleanBloom
{
    public enum ToolKind { Hand, Mop, Spray, Furnace, WaterStation }

    /// <summary>작업을 못 할 때 보여 줄 그림 신호 (글자 대신 아이콘).</summary>
    public enum NeedHint
    {
        None,
        Furnace,       // 봉투가 가득 참 → 불꽃(화로) 아이콘
        WaterStation,  // 걸레가 더럽거나 물통이 빔 → 물방울(급수대) 아이콘
        AllGood,       // 급수대: 이미 깨끗하고 가득 참 → 체크
        Nothing        // 화로: 봉투가 비어 있음 → 빈 봉투 흔들기
    }

    /// <summary>
    /// 클릭할 수 있는 모든 대상의 기반. 조준하면 밝게 강조된다.
    /// 자식 중 하나에 Collider가 있어야 레이에 맞는다.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Tooltip("이 거리 안에서만 선택/작업 가능 (대상 2.5m, 시설 2m)")]
        public float interactRange = 2.5f;
        [Tooltip("중간에 멀어져도 진행도를 유지할지 (얼룩 = true)")]
        public bool keepProgressWhenInterrupted;
        public Color highlightColor = new Color(1f, 0.95f, 0.55f);

        [HideInInspector] public float progress;

        public abstract ToolKind Tool { get; }
        public abstract bool CanInteract(PlayerEquipment eq, out NeedHint need);
        public abstract float GetDuration(PlayerEquipment eq);
        public virtual void OnWorkStarted(PlayerEquipment eq) { }
        public virtual void OnWorkProgress(float t) { }
        public virtual void OnWorkCancelled() { }
        public abstract void OnWorkCompleted(PlayerEquipment eq);

        // ───── 강조 표시 ─────
        Renderer[] renderers;
        MaterialPropertyBlock block;
        bool highlighted;

        protected virtual void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
        }

        // Awake 이후 교체한 시설은 새 본체만 강조한다. 세척대의 물방울은 제외한다.
        internal void SetHighlightTarget(Renderer model) => renderers = new[] { model };

        public virtual void SetHighlight(bool on)
        {
            if (on == highlighted || renderers == null) return;
            highlighted = on;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!on)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                var m = r.sharedMaterial;
                Color baseColor = Color.white;
                if (m != null)
                {
                    if (m.HasProperty("_BaseColor")) baseColor = m.GetColor("_BaseColor");
                    else if (m.HasProperty("_Color")) baseColor = m.GetColor("_Color");
                }
                Color c = Color.Lerp(baseColor, highlightColor, 0.45f);
                block.Clear();
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block);
            }
        }

        protected virtual void OnDisable()
        {
            SetHighlight(false);
        }
    }
}
