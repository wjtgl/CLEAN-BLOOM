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
        [Tooltip("손 모델(Art/Resources/Models/Hand/Hand.fbx)이 있으면 도형 손 대신 사용")]
        public bool useHandModel = true;
        [Tooltip("손 모델 크기: 손가락 끝 ~ 손목 커프 길이(m)")]
        public float handModelLength = 0.24f;
        [Tooltip("손 모델 손가락 끝 위치(손 기준 앞쪽, m)")]
        public float handModelTip = 0.09f;
        [Tooltip("손 모델 손가락이 접히는 배율(손가락 각도 대비)")]
        public float handModelFingerBend = 1.3f;
        [Tooltip("손 모델 엄지가 접히는 배율")]
        public float handModelThumbBend = 0.6f;
        [Tooltip("쥘 때 손 모델 손목이 살짝 숙여지는 정도")]
        public float handModelGrabTilt = 0.08f;

        [Header("도구")]
        [Tooltip("봉투·걸레·분사기를 4면도 모양(ToolArt)으로 다시 조립")]
        public bool useToolArt = true;
        [Tooltip("쓰레기 줍기/화로(봉투)")] public GameObject handAndBag;
        [Tooltip("걸레 얼룩/급수대")] public GameObject mop;
        [Tooltip("분사 얼룩/급수대")] public GameObject sprayer;
        [Tooltip("플레이어 참조가 없을 때 보여 줄 도구(비우면 봉투)")] public GameObject idle;

        [Header("손 자세(도구마다 쥐는 모양)")]
        [Tooltip("걸레·분사기를 쥘 때 손을 옆으로 세워 손잡이를 감싼다")]
        public bool gripTools = true;
        [Tooltip("손 기준 손잡이 위치(손바닥 아래, 손가락 마디 근처)")]
        public Vector3 gripOffset = new Vector3(0f, -0.03f, 0.055f);
        [Tooltip("걸레 손잡이 위 끝에서 쥐는 곳까지 거리(m). 걸레를 뻗어도 손은 위 끝을 잡고 있음")]
        public float mopGripFromTop = 0.06f;
        [Tooltip("분사기에서 쥐는 높이(물통 기준, m)")]
        public float sprayGripHeight = 0.085f;
        public float handPoseSpeed = 16f;

        [Header("왼손 봉투")]
        [Tooltip("봉투를 왼손에 들고(항상 보임), 오른손이 주운 쓰레기를 왼쪽 봉투에 넣는다")]
        public bool bagInLeftHand = true;
        [Tooltip("주운 쓰레기가 봉투까지 날아가는 시간(초)")]
        public float tossTime = 0.35f;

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
        HandRig handModel;
        ToolArt toolArt;
        Vector3 handHomePos;
        Quaternion handHomeRot;
        Transform mopStick;
        Transform leftRig;           // 왼손 + 봉투(카메라 기준 왼쪽 아래)
        GameObject leftHand;
        HandRig leftModel;
        Vector3 leftBase;
        float leftCurl, bagPunch;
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
            if (bagInLeftHand) BuildLeftHand();
            if (useHandModel) handModel = HandModel.Attach(hand, handModelLength, handModelTip);
            if (useHandModel && leftHand != null) leftModel = HandModel.Attach(leftHand, handModelLength, handModelTip);
            leftCurl = curlHold;
            if (useToolArt) toolArt = ToolArt.Build(handAndBag, mop, sprayer, equipment);
            if (hand != null)
            {
                handHomePos = hand.transform.localPosition;
                handHomeRot = hand.transform.localRotation;
            }
            if (mop != null) mopStick = mop.transform.Find("Stick");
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

        /// <summary>
        /// 왼쪽 아래에 '왼손 + 봉투'를 만든다. 왼손은 오른손을 좌우로 뒤집어 복사한 것(손 모델도 같이 붙음).
        /// 봉투는 원래 자리(오른손)에서 왼손 쪽으로 옮긴다.
        /// </summary>
        void BuildLeftHand()
        {
            if (transform.parent == null) return;
            leftRig = new GameObject("LeftHandRig").transform;
            leftRig.SetParent(transform.parent, false);
            leftRig.gameObject.layer = gameObject.layer;
            leftBase = new Vector3(-baseLocalPos.x, baseLocalPos.y, baseLocalPos.z);
            leftRig.localPosition = leftBase;
            leftRig.localRotation = Quaternion.Euler(transform.localEulerAngles.x, -transform.localEulerAngles.y, -transform.localEulerAngles.z);

            if (hand != null)
            {
                var mirror = new GameObject("Mirror").transform; // 좌우 뒤집기(오른손 → 왼손)
                mirror.SetParent(leftRig, false);
                mirror.gameObject.layer = gameObject.layer;
                mirror.localScale = new Vector3(-1f, 1f, 1f);
                leftHand = Instantiate(hand, mirror, false);
                leftHand.name = "LeftHand";
                leftHand.SetActive(true);
            }
            if (handAndBag != null)
            {
                var t = handAndBag.transform;
                t.SetParent(leftRig, false); // 같은 로컬 자리 그대로 왼쪽으로
                handAndBag.SetActive(true);
            }
        }

        void ShowCompletion(Interactable item)
        {
            if (item is Trash && bagInLeftHand && handAndBag != null) StartCoroutine(TossToBag(item.transform));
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
            // 왼손 봉투 모드: 오른손은 빈손(줍기) / 걸레 / 분사기, 봉투는 왼손에 항상.
            GameObject bagSlot = bagInLeftHand ? null : handAndBag;
            GameObject show = interactor == null ? (bagInLeftHand ? null : idle) : interactor.ActiveTool switch
            {
                ToolKind.Hand => bagSlot,
                ToolKind.Mop => mop,
                ToolKind.Spray => sprayer,
                _ => bagInLeftHand ? null : idle
            };
            if (!bagInLeftHand) Set(handAndBag, show);
            else if (handAndBag != null && !handAndBag.activeSelf) handAndBag.SetActive(true);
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
                        if (bagInLeftHand)
                        {
                            // 오른손이 쓰레기 쪽으로 뻗어 집고(진행 절반) → 왼쪽 봉투로 가져감. 손 위치는 UpdateHandPose
                            float p = interactor.CurrentProgress;
                            targetCurl = Mathf.Lerp(curlOpen, curlGrab, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.5f, p)));
                            break;
                        }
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
                        if (bagInLeftHand) break; // 왼손이 봉투를 내밈(UpdateLeftHand)
                        offset = Vector3.forward * (reach * 0.8f) + new Vector3(-0.03f, wave * 0.015f, 0f);
                        targetCurl = curlHold;
                        break;
                    case ToolKind.WaterStation: // 걸레 세척 / 물 보충
                        offset = Vector3.forward * (reach * 0.8f) + new Vector3(-0.03f, wave * 0.015f, 0f);
                        targetCurl = curlHold;
                        break;
                }
            }

            // 도구 끝이 화면 아래 장비 칸에 가리지 않도록 길이에 맞춰 손을 올린다.
            if (show == mop) offset.y += 0.21f;
            else if (show == handAndBag) offset.y += 0.14f;
            else if (show == null && bagInLeftHand) offset.y += 0.06f; // 빈손
            else if (show == sprayer) offset.y += 0.08f;

            transform.localPosition = Vector3.Lerp(transform.localPosition, baseLocalPos + offset, Mathf.Clamp01(Time.deltaTime * 14f));
            curl = Mathf.Lerp(curl, targetCurl, Mathf.Clamp01(Time.deltaTime * 14f));
            ApplyCurl();
            if (toolArt != null)
            {
                if (work != null) toolArt.Animate(work.Tool, wave, transform);
                else toolArt.Animate(null, 0f, transform);
            }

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

            UpdateHandPose(show, work != null ? (int)work.Tool : -1, wave);
            UpdateLeftHand(work != null ? (int)work.Tool : -1, wave);
        }

        /// <summary>왼손 + 봉투: 걷는 대로 따라오고, 화로에서는 봉투를 앞으로 내밀어 기울이고, 쓰레기가 들어오면 꽉 쥠.</summary>
        void UpdateLeftHand(int workTool, float wave)
        {
            if (leftRig == null) return;
            float w = Mathf.Abs(wave);
            Vector3 target = leftBase + new Vector3(0f, 0.14f, 0f);
            Quaternion tilt = Quaternion.identity;
            float curlTarget = curlHold;
            if (workTool == (int)ToolKind.Furnace)
            {
                target += new Vector3(0.06f, 0.02f + w * 0.02f, reach * 1.2f);      // 화로 쪽(가운데 앞)으로 내밀기
                tilt = Quaternion.Euler(25f + w * 15f, 0f, -10f - w * 10f);         // 기울여 털어 넣기
                curlTarget = curlHold;
            }
            bagPunch = Mathf.MoveTowards(bagPunch, 0f, Time.deltaTime * 4f);
            if (bagPunch > 0f) curlTarget = Mathf.Lerp(curlHold, curlGrab, bagPunch);
            target += Vector3.down * (Mathf.Sin(bagPunch * Mathf.PI) * 0.025f);   // 받는 순간 살짝 출렁

            float k = Mathf.Clamp01(Time.deltaTime * 12f);
            leftRig.localPosition = Vector3.Lerp(leftRig.localPosition, target, k);
            var baseRot = Quaternion.Euler(transform.localEulerAngles.x, -transform.localEulerAngles.y, -transform.localEulerAngles.z);
            leftRig.localRotation = Quaternion.Slerp(leftRig.localRotation, baseRot * tilt, k);
            leftCurl = Mathf.Lerp(leftCurl, curlTarget, k);
            if (leftModel != null) leftModel.SetCurl(leftCurl * handModelFingerBend, leftCurl * handModelThumbBend);
        }

        /// <summary>주운 쓰레기(컵 모양)가 작게 줄어들며 왼쪽 봉투 입구로 포물선을 그리며 날아 들어간다.</summary>
        System.Collections.IEnumerator TossToBag(Transform trash)
        {
            Transform art = trash != null ? trash.Find("CupArt") : null;
            GameObject fly;
            if (art != null)
            {
                fly = Instantiate(art.gameObject);
                fly.transform.SetPositionAndRotation(art.position, art.rotation);
            }
            else
            {
                fly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var c = fly.GetComponent<Collider>();
                if (c != null) Destroy(c);
                fly.transform.position = trash != null ? trash.position : transform.position;
                fly.transform.localScale = Vector3.one * 0.1f;
            }
            fly.name = "TossedTrash";
            foreach (var c in fly.GetComponentsInChildren<Collider>()) Destroy(c);
            Vector3 startScale = art != null ? Vector3.one : fly.transform.localScale;
            fly.transform.localScale = startScale;
            Vector3 from = fly.transform.position;
            Quaternion fromRot = fly.transform.rotation;
            float spin = Random.Range(-540f, 540f);

            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, tossTime))
            {
                if (handAndBag == null) break;
                Vector3 to = handAndBag.transform.TransformPoint(new Vector3(0f, -0.01f, 0.03f)); // 봉투 입구
                float e = t * t * (3f - 2f * t);
                Vector3 p = Vector3.Lerp(from, to, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f);
                fly.transform.SetPositionAndRotation(p, fromRot * Quaternion.Euler(0f, spin * t, spin * 0.3f * t));
                fly.transform.localScale = startScale * Mathf.Lerp(1f, 0.25f, e);
                yield return null;
            }
            Destroy(fly);
            bagPunch = 1f; // 봉투가 받으며 출렁 + 왼손이 꽉 쥠
        }

        /// <summary>
        /// 들고 있는 도구에 맞춰 손을 세우고 돌린다.
        /// 봉투 = 손등이 위, 매듭을 집음 / 걸레·분사기 = 손을 옆으로 세워(엄지 위) 손잡이를 감쌈.
        /// 걸레 손잡이가 바닥 쪽으로 기울면 손목도 따라 돌아간다.
        /// </summary>
        void UpdateHandPose(GameObject show, int workTool, float wave)
        {
            if (hand == null || !gripTools) return;
            float w = Mathf.Abs(wave);
            Vector3 pos = handHomePos;
            Quaternion rot = handHomeRot;

            if (show == mop && mopStick != null)
            {
                Vector3 axis = transform.InverseTransformDirection(mopStick.up).normalized;
                Vector3 topWorld = mopStick.TransformPoint(0f, 1f, 0f);
                Vector3 grip = transform.InverseTransformPoint(topWorld - mopStick.up * mopGripFromTop);
                rot = GripRotation(axis);
                if (workTool == (int)ToolKind.Mop) rot *= Quaternion.Euler(0f, 0f, wave * 10f);              // 문지를 때 손목 비틀기
                if (workTool == (int)ToolKind.WaterStation) rot *= Quaternion.Euler(-w * 12f, 0f, 0f);       // 헹굴 때 위아래
                pos = grip - rot * gripOffset;
            }
            else if (show == sprayer && sprayer != null)
            {
                Vector3 axis = transform.InverseTransformDirection(sprayer.transform.up).normalized;
                Vector3 grip = transform.InverseTransformPoint(sprayer.transform.TransformPoint(0f, sprayGripHeight, 0f));
                rot = GripRotation(axis);
                if (workTool == (int)ToolKind.Spray) rot *= Quaternion.Euler(0f, -w * 6f, 0f);              // 손잡이를 당길 때 손목이 살짝 접힘
                pos = grip - rot * gripOffset;
            }
            else if (bagInLeftHand && show == null)
            {
                // 빈 오른손: 쓰레기 쪽으로 뻗어 집고 → 왼쪽 봉투 쪽으로 가져감
                if (workTool == (int)ToolKind.Hand && interactor != null && interactor.Current != null)
                {
                    float p = interactor.CurrentProgress;
                    float outT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.45f, p)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.9f, p)));
                    float carryT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, p));
                    Vector3 toTrash = transform.InverseTransformPoint(interactor.Current.transform.position) - handHomePos;
                    toTrash = Vector3.ClampMagnitude(toTrash, 0.28f);
                    Vector3 toBag = leftRig != null
                        ? transform.InverseTransformPoint(leftRig.position) - handHomePos + new Vector3(0.12f, 0.1f, 0f)
                        : new Vector3(-0.3f, 0.05f, 0f);
                    toBag = Vector3.ClampMagnitude(toBag, 0.4f);
                    pos = handHomePos + toTrash * outT + toBag * carryT * 0.6f;
                    rot = handHomeRot * Quaternion.Euler(40f * outT, -25f * carryT, -15f * outT + 35f * carryT);
                }
                else rot = handHomeRot * Quaternion.Euler(Mathf.Sin(Time.time * 1.6f) * 2f, 0f, 0f);
            }
            else
            {
                // 봉투: 손등이 위. 주울 때 손목을 숙여 집고, 화로에 넣을 때 앞으로 기울여 털어 넣음
                if (workTool == (int)ToolKind.Hand) rot = handHomeRot * Quaternion.Euler(35f * w, 0f, -12f * w);
                else if (workTool == (int)ToolKind.Furnace) rot = handHomeRot * Quaternion.Euler(25f * w, 0f, 20f * w);
                else rot = handHomeRot * Quaternion.Euler(Mathf.Sin(Time.time * 1.6f) * 2f, 0f, 0f); // 가만히 있을 때 살짝 숨쉬기
            }

            float k = Mathf.Clamp01(Time.deltaTime * handPoseSpeed);
            hand.transform.localPosition = Vector3.Lerp(hand.transform.localPosition, pos, k);
            hand.transform.localRotation = Quaternion.Slerp(hand.transform.localRotation, rot, k);
        }

        /// <summary>손잡이 축을 손가락이 감싸도록: 손 X축 = 손잡이 아래쪽, 손등 = 바깥(오른쪽), 엄지 = 위.</summary>
        static Quaternion GripRotation(Vector3 axis)
        {
            Vector3 back = Vector3.ProjectOnPlane(Vector3.right, axis);
            if (back.sqrMagnitude < 1e-4f) back = Vector3.ProjectOnPlane(Vector3.forward, axis);
            back.Normalize();
            Vector3 fingers = Vector3.Cross(back, axis);
            return Quaternion.LookRotation(fingers, back);
        }

        void ApplyCurl()
        {
            if (fingers != null && fingerBase != null)
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingers[i].localRotation = fingerBase[i] * Quaternion.Euler(curl, 0f, 0f);
            if (thumb != null) thumb.localRotation = thumbBase * Quaternion.Euler(0f, curl * 0.5f, 0f);
            // 손 모델: 뼈가 없어서 메시를 직접 휘어 손가락·엄지를 접는다
            if (handModel != null)
            {
                handModel.SetCurl(curl * handModelFingerBend, curl * handModelThumbBend); // 메시를 휘어 손가락을 접음
                handModel.pivot.localRotation = Quaternion.Euler((curl - curlOpen) * handModelGrabTilt, 0f, 0f);
            }
        }

        static void Set(GameObject go, GameObject show)
        {
            if (go != null && go.activeSelf != (go == show)) go.SetActive(go == show);
        }
    }
}
