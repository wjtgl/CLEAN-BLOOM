using System;
using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 화면 가운데 조준점으로 대상을 찾고, 좌클릭 한 번으로 작업을 끝까지 진행한다.
    /// - 쓰레기: 줍기 / 얼룩: 걸레 또는 분사 / 화로: 봉투 비우기 / 급수대: 걸레 세척 + 물 보충
    /// - 도구를 바꾸거나 범위 밖으로 나가면 중단(얼룩은 닦은 양 유지, 시설은 취소)
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera cam;
        public PlayerEquipment equipment;
        [Tooltip("레이 최대 거리(대상별 interactRange가 실제 판정)")]
        public float maxRayDistance = 3f;
        [Tooltip("작업 중 이만큼 더 멀어지면 중단")]
        public float cancelExtraDistance = 0.4f;
        public LayerMask mask = ~0;

        public Interactable Hovered { get; private set; }
        public Interactable Current { get; private set; }
        public float CurrentProgress => Current != null ? Mathf.Clamp01(Current.progress) : 0f;

        /// <summary>레벨 시작 시 봉투를 들고, 숫자키로만 도구를 바꾼다.</summary>
        public ToolKind ActiveTool { get; private set; } = ToolKind.Hand;

        /// <summary>작업을 못 할 때: HUD가 필요한 시설 아이콘을 깜박이고 장비 칸을 흔든다.</summary>
        public event Action<Interactable, NeedHint> OnBlocked;
        /// <summary>도구를 바꾸거나 멀어져서 작업이 멈췄을 때.</summary>
        public event Action<Interactable> OnCancelled;
        public event Action<Interactable> OnCompleted;

        void Awake()
        {
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (equipment == null) equipment = GetComponent<PlayerEquipment>();
        }

        void Update()
        {
            var lm = LevelManager.Instance;
            bool canPlay = (lm == null || lm.CanPlay) && !PlayerController.InputLocked;
            if (!canPlay)
            {
                SetHovered(null);
                return;
            }

            if (GameInput.ToolDown is ToolKind next && next != ActiveTool)
            {
                if (Current != null) Cancel(Current);
                ActiveTool = next;
            }
            UpdateHover();

            if (Current != null)
                Work();
            else if (GameInput.PrimaryDown && Hovered != null)
                TryStart(Hovered);
        }

        void UpdateHover()
        {
            Interactable found = null;
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, mask, QueryTriggerInteraction.Ignore))
            {
                var it = hit.collider.GetComponentInParent<Interactable>();
                // 벽 너머는 레이가 벽에 먼저 맞으므로 자동으로 제외된다
                if (it != null && it.isActiveAndEnabled && hit.distance <= it.interactRange)
                    found = it;
            }
            SetHovered(found);
        }

        bool MatchesTool(ToolKind target) => target switch
        {
            ToolKind.Furnace => ActiveTool == ToolKind.Hand,
            ToolKind.WaterStation => ActiveTool == ToolKind.Mop || ActiveTool == ToolKind.Spray,
            _ => ActiveTool == target
        };

        void SetHovered(Interactable it)
        {
            if (Hovered != null && Hovered != it && Hovered != Current) Hovered.SetHighlight(false);
            Hovered = it;
            // 조준점에는 필요한 도구를 안내하되, 현재 도구와 맞는 대상만 강조한다.
            if (it != null) it.SetHighlight(MatchesTool(it.Tool));
        }

        void TryStart(Interactable it)
        {
            if (!MatchesTool(it.Tool)) return;

            if (it.CanInteract(equipment, out NeedHint need))
            {
                Current = it;
                if (!it.keepProgressWhenInterrupted) it.progress = 0f;
                it.SetHighlight(true);
                it.OnWorkStarted(equipment);
            }
            else
            {
                OnBlocked?.Invoke(it, need);
            }
        }

        void Work()
        {
            var it = Current;
            if (it == null || !it.isActiveAndEnabled)
            {
                Current = null;
                return;
            }

            float dist = Vector3.Distance(cam.transform.position, ClosestPoint(it));
            if (dist > it.interactRange + cancelExtraDistance)
            {
                Cancel(it);
                return;
            }

            float duration = Mathf.Max(0.05f, it.GetDuration(equipment));
            it.progress += Time.deltaTime / duration;
            it.OnWorkProgress(Mathf.Clamp01(it.progress));

            if (it.progress >= 1f)
            {
                Current = null;
                it.progress = 0f;
                if (it != Hovered) it.SetHighlight(false);
                it.OnWorkCompleted(equipment);
                OnCompleted?.Invoke(it);
            }
        }

        void Cancel(Interactable it)
        {
            Current = null;
            it.OnWorkCancelled();
            if (!it.keepProgressWhenInterrupted) it.progress = 0f;
            if (it != Hovered) it.SetHighlight(false);
            OnCancelled?.Invoke(it);
        }

        Vector3 ClosestPoint(Interactable it)
        {
            var col = it.GetComponentInChildren<Collider>();
            return col != null ? col.bounds.ClosestPoint(cam.transform.position) : it.transform.position;
        }
    }
}
