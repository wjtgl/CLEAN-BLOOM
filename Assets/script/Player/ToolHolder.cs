using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 1인칭 손 연출.
    /// - 손(장갑)은 항상 보인다.
    /// - 작업 중에도 숫자키로 고른 도구(봉투 / 걸레 / 물 분사기)를 그대로 든다.
    /// - 작업 중에는 손이 그 동작을 한다: 줍기 = 뻗어서 쥐기, 걸레 = 좌우로 문지르기,
    ///   분사 = 손잡이 당기기, 화로/급수대 = 앞으로 내밀기.
    /// - 봉투는 담은 쓰레기만큼 부푼다.
    /// </summary>
    public class ToolHolder : MonoBehaviour
    {
        public PlayerInteractor interactor;
        public PlayerEquipment equipment;

        [Header("손")]
        [Tooltip("항상 보이는 손(장갑)")]
        public GameObject hand;
        public bool alwaysShowHand = true;
        [Tooltip("손가락 관절(접히는 축 = 로컬 X)")]
        public Transform[] fingers;
        public Transform thumb;

        [Header("도구")]
        [Tooltip("쓰레기 줍기/화로(봉투)")] public GameObject handAndBag;
        [Tooltip("걸레 얼룩/급수대")] public GameObject mop;
        [Tooltip("분사 얼룩/급수대")] public GameObject sprayer;
        [Tooltip("플레이어 참조가 없을 때 보여 줄 도구(비우면 봉투)")] public GameObject idle;

        [Header("봉투 부풀기")]
        [Tooltip("쓰레기를 담을수록 커지는 봉투(비우면 handAndBag)")]
        public Transform bagSwell;
        public float emptyBagScale = 0.75f;
        public float fullBagScale = 1.25f;

        [Header("동작 크기")]
        public float reach = 0.08f;      // 줍기/시설: 앞으로 뻗기
        public float wipeWidth = 0.06f;  // 걸레: 좌우
        public float motionSpeed = 9f;
        public float curlOpen = 10f;     // 빈손일 때 손가락 각도
        public float curlHold = 55f;     // 도구를 쥐었을 때
        public float curlGrab = 85f;     // 줍는 순간

        Vector3 baseLocalPos;
        Quaternion[] fingerBase;
        Quaternion thumbBase;
        float curl;
        MopWipeEffect mopWipe;
        WaterSprayEffect waterSpray;
        CleanFinishEffect finishEffect;

        void Awake()
        {
            if (interactor == null) interactor = GetComponentInParent<PlayerInteractor>();
            if (equipment == null) equipment = GetComponentInParent<PlayerEquipment>();
            if (idle == null) idle = handAndBag;
            if (bagSwell == null && handAndBag != null) bagSwell = handAndBag.transform;
            baseLocalPos = transform.localPosition;

            if (fingers != null)
            {
                fingerBase = new Quaternion[fingers.Length];
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingerBase[i] = fingers[i].localRotation;
            }
            if (thumb != null) thumbBase = thumb.localRotation;
            curl = curlOpen;
        }

        void OnEnable()
        {
            if (interactor != null) interactor.OnCompleted += ShowCompletion;
        }

        void OnDisable()
        {
            if (interactor != null) interactor.OnCompleted -= ShowCompletion;
            mopWipe?.Stop(immediate: true);
            waterSpray?.Stop();
        }

        void ShowCompletion(Interactable item)
        {
            if (item is WaterStation) return;
            finishEffect ??= new CleanFinishEffect(transform);
            finishEffect.Play(item, interactor.cam.transform);
            if (item is Stain && LevelManager.Instance != null && LevelManager.Instance.FloorClean)
                StartCoroutine(finishEffect.SweepFloor());
        }

        void LateUpdate()
        {
            if (hand != null && hand.activeSelf != alwaysShowHand) hand.SetActive(alwaysShowHand);

            // 손에 든 모델은 선택한 도구로만 결정한다.
            GameObject show = interactor == null ? idle : interactor.ActiveTool switch
            {
                ToolKind.Hand => handAndBag,
                ToolKind.Mop => mop,
                ToolKind.Spray => sprayer,
                _ => idle
            };
            Set(handAndBag, show);
            Set(mop, show);
            Set(sprayer, show);

            // 봉투 부풀기
            if (bagSwell != null && equipment != null)
            {
                float t = equipment.BagCapacity > 0 ? (float)equipment.BagCount / equipment.BagCapacity : 0f;
                float target = Mathf.Lerp(emptyBagScale, fullBagScale, t);
                float s = Mathf.Lerp(bagSwell.localScale.x, target, Mathf.Clamp01(Time.deltaTime * 10f));
                bagSwell.localScale = new Vector3(s, s, s);
            }

            // 작업 동작
            var work = interactor != null ? interactor.Current : null;
            float phase = Time.time * motionSpeed;
            float wave = Mathf.Sin(phase);
            Vector3 offset = Vector3.zero;
            float targetCurl = (show == mop || show == sprayer) ? curlHold : curlOpen;

            if (work != null)
            {
                switch (work.Tool)
                {
                    case ToolKind.Hand: // 뻗어서 쥐었다 폈다
                        offset = new Vector3(-0.04f, -0.03f, 0f) + Vector3.forward * (Mathf.Abs(wave) * reach);
                        targetCurl = Mathf.Lerp(curlOpen, curlGrab, Mathf.Abs(wave));
                        break;
                    case ToolKind.Mop: // 좌우로 문지르기
                        offset = new Vector3(wave * wipeWidth, -0.02f, 0.02f);
                        targetCurl = curlHold;
                        break;
                    case ToolKind.Spray: // 손잡이 당기기
                        offset = new Vector3(0f, Mathf.Abs(wave) * 0.01f, -Mathf.Abs(wave) * 0.015f);
                        targetCurl = Mathf.Lerp(curlHold, curlGrab, Mathf.Abs(wave));
                        break;
                    case ToolKind.Furnace:      // 봉투를 앞으로 내밀기
                    case ToolKind.WaterStation: // 걸레 세척 / 물 보충
                        offset = Vector3.forward * (reach * 0.8f) + new Vector3(-0.03f, wave * 0.015f, 0f);
                        targetCurl = curlHold;
                        break;
                }
            }

            // 도구 끝이 화면 아래 장비 칸에 가리지 않도록 길이에 맞춰 손을 올린다.
            if (show == mop) offset.y += 0.21f;
            else if (show == handAndBag) offset.y += 0.14f;
            else if (show == sprayer) offset.y += 0.08f;

            transform.localPosition = Vector3.Lerp(transform.localPosition, baseLocalPos + offset, Mathf.Clamp01(Time.deltaTime * 14f));
            curl = Mathf.Lerp(curl, targetCurl, Mathf.Clamp01(Time.deltaTime * 14f));
            ApplyCurl();

            if (work is Stain stain && stain.Tool == ToolKind.Mop && mop != null)
            {
                mopWipe ??= new MopWipeEffect(mop);
                mopWipe.WipeAt(stain, interactor.cam.transform, phase);
            }
            else mopWipe?.Stop(immediate: show != mop);

            if (work != null && work.Tool == ToolKind.Spray && sprayer != null)
            {
                waterSpray ??= new WaterSprayEffect(sprayer);
                waterSpray.SprayAt(work);
            }
            else waterSpray?.Stop();
        }

        void ApplyCurl()
        {
            if (fingers != null && fingerBase != null)
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingers[i].localRotation = fingerBase[i] * Quaternion.Euler(curl, 0f, 0f);
            if (thumb != null) thumb.localRotation = thumbBase * Quaternion.Euler(0f, curl * 0.5f, 0f);
        }

        static void Set(GameObject go, GameObject show)
        {
            if (go != null && go.activeSelf != (go == show)) go.SetActive(go == show);
        }
    }
}
