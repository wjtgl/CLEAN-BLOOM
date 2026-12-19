using UnityEngine;

namespace CleanBloom
{
<<<<<<< HEAD
    /// <summary>
    /// 1인칭 손 연출. (새 방식 useNewViewmodel: 손이 도구를 실제로 쥐고 HandAnimator가 두 손을 움직인다)
    /// - 손(장갑)은 항상 보인다.
    /// - 작업 중에도 숫자키로 고른 도구(봉투 / 걸레 / 물 분사기)를 그대로 든다.
    /// - 작업 중에는 손이 그 동작을 한다: 줍기 = 뻗어서 쥐기, 걸레 = 좌우로 문지르기,
    ///   분사 = 손잡이 당기기, 화로/급수대 = 앞으로 내밀기.
    /// - 봉투는 담은 쓰레기만큼 부푼다.
    /// </summary>
=======
    /// <summary>1인칭 양손과 장비의 표시만 담당한다. 도구 선택과 판정은 PlayerInteractor에 있다.</summary>
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
    public class ToolHolder : MonoBehaviour
    {
        public PlayerInteractor interactor;
        public PlayerEquipment equipment;
        public GameObject hand, handAndBag, mop, sprayer;
        // 기존 씬 생성기가 연결하는 기본 손 참조.
        [HideInInspector] public Transform[] fingers;
        [HideInInspector] public Transform thumb;
        [HideInInspector] public GameObject idle;

        [Header("1인칭 동작")]
        [Range(.3f, 2f)] public float wipeSpeed = 1.15f;
        [Range(.3f, 2f)] public float pumpSpeed = 1.25f;
        [Range(0, 1)] public float stepMotion = .65f;

<<<<<<< HEAD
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

        [Header("1인칭 손 애니메이션(새 방식)")]
        [Tooltip("손이 도구를 실제로 쥐고, 손의 움직임이 도구를 움직이는 방식(걷기 흔들림·도구 바꾸기·줍기·던지기 포함). 끄면 예전 방식")]
        public bool useNewViewmodel = true;
        [Tooltip("빈손(줍기) 자세: 카메라 기준 위치(m)·회전(도), 손가락·엄지를 쥐는 정도")]
        public HandPose poseEmpty = new HandPose(new Vector3(0.25f, -0.10f, 0.40f), new Vector3(-25f, -28f, -30f), 26f, 16f, false);
        [Tooltip("분사기를 쥔 자세(주먹 기본 자세 위에 회전을 더함)")]
        public HandPose poseSpray = new HandPose(new Vector3(0.26f, -0.05f, 0.42f), new Vector3(-24f, -16f, 4f), 56f, 40f, true);
        [Tooltip("걸레를 쥔 자세")]
        public HandPose poseMop = new HandPose(new Vector3(0.27f, -0.02f, 0.40f), new Vector3(-58f, -22f, 0f), 70f, 45f, true);
        [Tooltip("왼손(봉투) 자세를 '오른손이라면' 값으로 적음 → 좌우가 뒤집혀 화면 왼쪽에 나옴")]
        public HandPose poseBag = new HandPose(new Vector3(0.41f, -0.07f, 0.50f), new Vector3(-38f, -24f, 0f), 68f, 42f, true);
        [Tooltip("손 안에서 도구가 돌아간 정도(도): 분사기는 노즐이 앞을 보도록")]
        public float sprayTwist = 16f;
        public float mopTwist = 0f;
        [Tooltip("분사기를 손잡이 축보다 앞으로 숙인 각도(권총 손잡이처럼). 노즐이 앞을 보게 함")]
        public float nozzlePitch = 22f;
        public float bagSize = 1.1f;
        public float sprayerSize = 1.2f;
        public float padSize = 1.45f;
        public float mopStickLength = 0.62f;
        [Tooltip("걸을 때 손이 8자로 흔들림")] public bool walkBob = true;
        [Tooltip("시선을 돌릴 때 손이 살짝 늦게 따라옴")] public bool lookSway = true;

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
        // 새 방식
        HandAnimator anim;
        ViewmodelMotion motion;
        Transform gripMop, gripSpray, padVisual;
        GameObject carried;
        Trash carriedFrom;
        Renderer[] carriedHidden;
        bool pickupDone, camStarted;
        Vector3 lastCamPos;
        float lastYaw, lastPitch;
        int lastBagCount;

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
            if (useNewViewmodel && hand != null && transform.parent != null)
            {
                SetupViewmodel();
                return;
            }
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
=======
        HandModel hands;
        ToolArt tools;
        Transform leftRig;
        MopWipeEffect wipe;
        WaterSprayEffect spray;
        CleanFinishEffect finish;
        Interactable lastWork;
        ToolKind selected;
        float workTime, age, stride, walking, change;
        Transform carried;
        Pose cupHome;
        Vector3 cupScale, cupInView, reachOffset;
        Quaternion cupToGrip;

        void Awake()
        {
            if (!interactor) interactor = GetComponentInParent<PlayerInteractor>();
            if (!equipment) equipment = GetComponentInParent<PlayerEquipment>();
            // 두 손의 기준점이 카메라다. 예전 오른손 오프셋을 한 번 더 더하지 않는다.
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var shader = Resources.Load<Shader>("Models/FirstPerson/FirstPerson");
            hands = new HandModel(transform, shader);
            hand.SetActive(false);
            leftRig = ArtKit.Group("LeftHandRig", transform);
            handAndBag.transform.SetParent(leftRig, false);
            handAndBag.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            handAndBag.SetActive(true);
            tools = new ToolArt(handAndBag, mop, sprayer, equipment, shader);
            mop.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            sprayer.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            wipe = new MopWipeEffect(mop);
            spray = new WaterSprayEffect(sprayer);
            selected = interactor.ActiveTool;
            ApplyPose(0);
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
        }

        void OnEnable()
        {
            if (interactor) interactor.OnCompleted += ShowCompletion;
        }

        void OnDisable()
        {
            if (interactor) interactor.OnCompleted -= ShowCompletion;
            RestoreCup();
            wipe?.Stop(true);
            spray?.Stop();
        }

        void OnDestroy()
        {
            hands?.Dispose();
            tools?.Dispose();
        }

        void ShowCompletion(Interactable item)
        {
<<<<<<< HEAD
            if (anim != null)
            {
                if (item is Trash) { pickupDone = true; TossCarried(item); }
                else if (item is Furnace && handAndBag != null) StartCoroutine(TrashBitsToFurnace(item.transform, lastBagCount));
            }
            else if (item is Trash && bagInLeftHand && handAndBag != null) StartCoroutine(TossToBag(item.transform));
=======
            if (item is Trash)
            {
                RestoreCup();
                tools.Receive();
            }
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
            if (item is WaterStation) return;
            finish ??= new CleanFinishEffect(transform);
            finish.Play(item, interactor.cam.transform);
            if (item is Stain && LevelManager.Instance != null && LevelManager.Instance.FloorClean)
                StartCoroutine(finish.SweepFloor());
        }

        void LateUpdate()
        {
<<<<<<< HEAD
            if (anim != null)
            {
                ViewmodelUpdate();
                return;
            }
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
=======
            if (Time.deltaTime > 0f) ApplyPose(Time.deltaTime);
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
        }

        static float Ease(float from, float to, float p) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, p));

        void ApplyPose(float dt)
        {
            var work = interactor.Current;
            if (work != lastWork)
            {
                RestoreCup();
                workTime = 0f;
                lastWork = work;
            }
            if (selected != interactor.ActiveTool)
            {
                change = 1;
                selected = interactor.ActiveTool;
            }
            age += dt;
            workTime += dt;
            change = Mathf.MoveTowards(change, 0, dt / .22f);
            float p = interactor.CurrentProgress;
            bool wiping = work && work.Tool == ToolKind.Mop;
            bool pumping = work && work.Tool == ToolKind.Spray;
            float stroke = Mathf.Repeat(workTime * wipeSpeed, 1f);
            float pump = Mathf.Repeat(workTime * pumpSpeed, 1f);
            bool holdingMop = selected == ToolKind.Mop;
            bool holdingSpray = selected == ToolKind.Spray;
            if (mop.activeSelf != holdingMop) mop.SetActive(holdingMop);
            if (sprayer.activeSelf != holdingSpray) sprayer.SetActive(holdingSpray);

            if (work is Trash) hands.Sample("Collect", p, dt);
            else if (work is Furnace) hands.Sample("EmptyBag", p, dt);
            else if (wiping) hands.Sample("Wipe", stroke, dt);
            else if (pumping) hands.Sample("Pump", pump, dt);
            else hands.Sample(holdingMop ? "MopGrip" : holdingSpray ? "SprayGrip" : "Carry", 0, dt);

            walking = Mathf.MoveTowards(walking, work ? 0f : Mathf.Clamp01(GameInput.Move.magnitude), dt*6);
            stride += dt * 9 * walking;
            float step = Mathf.Sin(stride) * walking * stepMotion;
            float bob = Mathf.Sin(2*stride) * walking * stepMotion;
            transform.localPosition = new Vector3(.012f*step, .003f*Mathf.Sin(age*1.8f) + .007f*bob, 0);

            var right = hands.Right;
            float dip = .065f*Mathf.Sin(change*Mathf.PI);
            right.position += transform.up * (-dip - .005f*step);
            if (work is WaterStation)
            {
                float rinse = Mathf.Sin(p*Mathf.PI);
                right.position += transform.TransformDirection(new Vector3(-.09f, .045f*Mathf.Cos(6*Mathf.PI*p), .14f))*rinse;
            }

            leftRig.position = hands.Left.position;
            float pour = work is Furnace ? Ease(.08f,.48f,p)*(1-Ease(.76f,1,p)) : 0;
            tools.Carry(dt, step, 2*Mathf.Sin(age*1.6f), pour);
            if (work is Trash trash && trash.CupModel) CarryCup(trash.CupModel, p);

            mop.transform.SetPositionAndRotation(right.position, transform.rotation);
            float phase = stroke * 2 * Mathf.PI;
            if (wiping) wipe.WipeAt((Stain)work, interactor.cam.transform, -phase);
            else wipe.Stop(!holdingMop);
            if (holdingMop) hands.MatchGrip(tools.FitShaft(wiping ? Mathf.Sin(phase) : 0));

            if (holdingSpray)
            {
                // Blender 손뼈의 로컬 축을 분사기 손잡이 축에 맞춘다.
                Quaternion grip = right.rotation * Quaternion.Euler(-90, 180, 0);
                Quaternion orientation = grip * Quaternion.Euler(0,0,90);
                // 교체 직후 빈손의 회전이 물통을 옆으로 눕히지 않게 한다.
                orientation = Quaternion.Slerp(orientation, transform.rotation * Quaternion.Euler(-7,-35,3),
                    Ease(.3f,.85f,change));
                sprayer.transform.SetPositionAndRotation(right.position, orientation);
                float pull = pumping ? Ease(0,.34f,pump)*(1-Ease(.5f,.8f,pump)) : 0;
                tools.Squeeze(pull);
                if (pumping) spray.SprayAt(work, tools.Tip, pull);
            }
            if (!pumping) spray.Stop();
        }

        // 판정은 바닥에 유지하고, 화면에서 손이 컵에 닿은 뒤에만 외형을 집어 올린다.
        void CarryCup(Transform cup, float p)
        {
            const float lift = .28f, contact = .39f;
            var cam = interactor.cam.transform;
            var grip = hands.CupGrip;
            float grab = Ease(lift, contact, p);
            float close = Ease(.32f, contact, p);

            // 바닥 컵의 화면 위치와 크기를 그대로 유지하면서 손과 같은 깊이로 옮긴다.
            if (!carried)
            {
                cupInView = cam.InverseTransformPoint(cup.position);
                // 줍기 도중 고개를 돌려도 컵이 카메라 뒤를 통과하거나 과도하게 커지지 않게 한다.
                cupInView.z = Mathf.Max(cupInView.z, Mathf.Max(.5f, cupInView.magnitude * .75f));
            }
            var palm = cam.InverseTransformPoint(grip.position);
            float depthScale = palm.z / cupInView.z;
            var target = cupInView * depthScale;
            if (p <= contact) reachOffset = Vector3.ClampMagnitude(target - palm, .14f);

            // 손을 펼친 채 컵 위에서 접근한다. 잡은 뒤에는 시선을 돌려도 손과 컵이 함께 움직인다.
            float reach = Ease(.15f, lift, p) * (1 - Ease(contact, .54f, p));
            var offset = cam.TransformDirection(reachOffset) * reach;
            var approach = hands.Right.forward * (.08f * (1 - grab)) - hands.Right.up * (.045f * (1 - close));
            hands.Right.position += offset + approach * reach;
            grip.position += offset;
            if (p < lift) return;
            if (!carried)
            {
                carried = cup;
                cupHome = new Pose(carried.position, carried.rotation);
                cupScale = carried.localScale;
                // 손목이 돌아가며 180도를 지날 때 보간 방향이 뒤집히지 않도록 시작 각도를 고정한다.
                cupToGrip = Quaternion.Inverse(grip.rotation) * carried.rotation;
                tools.HoldCup(carried);
            }

            float drop = Ease(.76f, .85f, p);
            var mouth = tools.Mouth;
            var center = Vector3.Lerp(cam.TransformPoint(target), grip.position, grab);
            center = Vector3.Lerp(center, mouth.position - mouth.up * .06f, drop);
            var rotation = grip.rotation * Quaternion.Slerp(cupToGrip, Quaternion.identity, Ease(lift, .365f, p));
            rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(-mouth.forward, mouth.up), drop);
            float scale = Mathf.Lerp(depthScale, .54f, close) * (1f - Ease(.79f, .85f, p));
            carried.localScale = cupScale * scale;
            carried.SetPositionAndRotation(center, rotation);
        }

        void RestoreCup()
        {
<<<<<<< HEAD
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

        // ═════════════════════════ 새 방식: 손이 도구를 쥐고 움직임 ═════════════════════════

        /// <summary>
        /// 오른손 아래에 '쥐는 곳(Grip)'을 만들고 걸레·분사기를 거기에 붙인다(도구는 손을 따라감).
        /// 왼손은 오른손을 좌우로 뒤집어 복사, 봉투는 왼손 매듭에 매단다.
        /// </summary>
        void SetupViewmodel()
        {
            var cam = transform.parent;
            int layer = gameObject.layer;
            leftRig = new GameObject("LeftHandRig").transform;
            leftRig.SetParent(cam, false);
            leftRig.gameObject.layer = layer;
            var mirror = new GameObject("Mirror").transform;
            mirror.SetParent(leftRig, false);
            mirror.gameObject.layer = layer;
            mirror.localScale = new Vector3(-1f, 1f, 1f);
            leftHand = Instantiate(hand, mirror, false);
            leftHand.name = "LeftHand";
            leftHand.SetActive(true);
            if (useHandModel)
            {
                handModel = HandModel.Attach(hand, handModelLength, handModelTip);
                leftModel = HandModel.Attach(leftHand, handModelLength, handModelTip);
            }
            if (useToolArt) toolArt = ToolArt.Build(handAndBag, mop, sprayer, equipment, true, mopStickLength, nozzlePitch);

            gripMop = MakeGrip("GripMop", mopTwist);
            gripSpray = MakeGrip("GripSpray", sprayTwist);
            if (mop != null)
            {
                mop.transform.SetParent(gripMop, false);
                mop.transform.localPosition = Vector3.zero;
                mop.transform.localRotation = Quaternion.identity;
                mop.transform.localScale = Vector3.one;
                var pv = mop.GetComponentInChildren<EquipmentVisual>(true);
                if (pv != null)
                {
                    padVisual = pv.transform;
                    // 3D 모델 패드는 이미 손에 맞는 크기로 만들어짐
                    padVisual.localScale = Vector3.one * (toolArt != null && toolArt.MopModels ? 1f : padSize);
                    // 걸레를 들고 서 있을 때 패드가 화면 기준 수평이 되도록
                    padVisual.localRotation = Quaternion.Inverse(poseMop.Rotation * HandAnimator.ToolInHand(mopTwist));
                }
            }
            if (sprayer != null)
            {
                sprayer.transform.SetParent(gripSpray, false);
                sprayer.transform.localPosition = Vector3.zero;
                bool models = toolArt != null && toolArt.SprayerModels;
                // 3D 분사기: 머리가 물통에 붙어 있으므로 분사기 전체를 숙여서 노즐이 앞을 보게 함
                sprayer.transform.localRotation = models ? Quaternion.Euler(nozzlePitch, 0f, 0f) : Quaternion.identity;
                sprayer.transform.localScale = Vector3.one * (models ? 1f : sprayerSize);
            }
            if (handAndBag != null)
            {
                handAndBag.transform.SetParent(leftRig, false);
                handAndBag.transform.localRotation = Quaternion.identity;
                handAndBag.SetActive(true);
            }
            anim = new HandAnimator(poseEmpty, poseSpray, poseMop, poseBag, sprayTwist, mopTwist);
            motion = new ViewmodelMotion();
            ApplyViewmodel(0f);
        }

        Transform MakeGrip(string name, float twist)
        {
            var g = new GameObject(name).transform;
            g.SetParent(hand.transform, false);
            g.gameObject.layer = hand.layer;
            g.localPosition = HandAnimator.Grip;
            g.localRotation = HandAnimator.ToolInHand(twist);
            return g;
        }

        Vector3 LeftPivot => new Vector3(-poseBag.position.x, poseBag.position.y, poseBag.position.z);

        void ViewmodelUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // 일시정지
            var cam = transform.parent;

            anim.Wanted = interactor == null ? HeldTool.Empty
                : interactor.ActiveTool == ToolKind.Mop ? HeldTool.Mop
                : interactor.ActiveTool == ToolKind.Spray ? HeldTool.Spray
                : HeldTool.Empty;

            var work = interactor != null ? interactor.Current : null;
            HandWork hw = HandWork.None;
            Vector3 target = Vector3.zero;
            if (work != null)
            {
                switch (work.Tool)
                {
                    case ToolKind.Hand: hw = HandWork.Pickup; break;
                    case ToolKind.Mop: hw = HandWork.Mop; break;
                    case ToolKind.Spray: hw = HandWork.Spray; break;
                    case ToolKind.Furnace: hw = HandWork.Furnace; break;
                    default: hw = HandWork.Station; break;
                }
                target = cam.InverseTransformPoint(WorkPoint(work));
            }
            float progress = interactor != null ? interactor.CurrentProgress : 0f;
            bool hasPad = hw == HandWork.Mop && padVisual != null && mop != null && mop.activeInHierarchy;
            Vector3 pad = hasPad ? cam.InverseTransformPoint(padVisual.position) : Vector3.zero;

            anim.Step(dt, hw, progress, work != null, target, hasPad, pad, pickupDone);
            pickupDone = false;
            ApplyViewmodel(dt);

            // 봉투 부풀기(담은 만큼)
            if (bagSwell != null && equipment != null)
            {
                float t = equipment.BagCapacity > 0 ? (float)equipment.BagCount / equipment.BagCapacity : 0f;
                float size = Mathf.Lerp(emptyBagScale, fullBagScale, t) * bagSize;
                float s = Mathf.Lerp(bagSwell.localScale.x, size, Mathf.Clamp01(dt * 10f));
                bagSwell.localScale = new Vector3(s, s, s);
                lastBagCount = equipment.BagCount;
            }

            if (toolArt != null)
            {
                if (work != null) toolArt.Animate(work.Tool, Mathf.Sin(Time.time * motionSpeed), handAndBag != null ? handAndBag.transform : transform);
                else toolArt.Animate(null, 0f, handAndBag != null ? handAndBag.transform : transform);
            }

            // 팀 효과: 걸레 패드가 얼룩 위를 쓸기 / 물 분사
            if (work is Stain stain && stain.Tool == ToolKind.Mop && mop != null && anim.Shown == HeldTool.Mop)
            {
                mopWipe ??= new MopWipeEffect(mop);
                mopWipe.WipeAt(stain, interactor.cam.transform, Time.time * motionSpeed);
            }
            else mopWipe?.Stop(immediate: anim.Shown != HeldTool.Mop);

            if (work != null && work.Tool == ToolKind.Spray && sprayer != null && anim.Shown == HeldTool.Spray)
            {
                waterSpray ??= new WaterSprayEffect(sprayer);
                waterSpray.SprayAt(work);
            }
            else waterSpray?.Stop();

            UpdateCarry(work, progress);
        }

        void ApplyViewmodel(float dt)
        {
            if (hand != null && hand.activeSelf != alwaysShowHand) hand.SetActive(alwaysShowHand);
            Set(mop, anim.Shown == HeldTool.Mop ? mop : null);
            Set(sprayer, anim.Shown == HeldTool.Spray ? sprayer : null);

            // 손 자세는 카메라 기준 → 손 홀더 기준으로
            hand.transform.localPosition = anim.pos - baseLocalPos;
            hand.transform.localRotation = anim.rot;
            curl = anim.curl;
            if (handModel != null) handModel.SetCurl(anim.curl, anim.thumb);
            else ApplyProceduralFingers(anim.curl);
            if (leftHand != null)
            {
                leftHand.transform.localPosition = anim.lpos;
                leftHand.transform.localRotation = anim.lrot;
                if (leftModel != null) leftModel.SetCurl(anim.lcurl, anim.lthumb);
            }

            // 걷기 흔들림 · 숨쉬기 · 시선 따라오기(두 손 같이)
            if (dt > 0f)
            {
                CameraMotion(dt, out float speed, out float yawRate, out float pitchRate);
                motion.Step(dt, speed, yawRate, pitchRate, walkBob, lookSway);
            }
            transform.localPosition = baseLocalPos + motion.Offset;
            transform.localRotation = motion.Rotation;
            if (leftRig != null)
            {
                Vector3 pivot = LeftPivot;
                leftRig.localPosition = motion.Offset + (pivot - motion.Rotation * pivot);
                leftRig.localRotation = motion.Rotation;
            }

            // 봉투: 왼손 매듭에 매달린 추
            if (handAndBag != null && leftHand != null && leftRig != null)
            {
                Vector3 gripWorld = leftHand.transform.TransformPoint(HandAnimator.Grip);
                handAndBag.transform.localPosition = leftRig.InverseTransformPoint(gripWorld);
                if (dt > 0f)
                    handAndBag.transform.localRotation = anim.BagRotation(dt, transform.parent.InverseTransformPoint(gripWorld));
            }
            toolArt?.SetTrigger(anim.trigger);
        }

        void ApplyProceduralFingers(float c)
        {
            if (fingers != null && fingerBase != null)
                for (int i = 0; i < fingers.Length; i++)
                    if (fingers[i] != null) fingers[i].localRotation = fingerBase[i] * Quaternion.Euler(c, 0f, 0f);
            if (thumb != null) thumb.localRotation = thumbBase * Quaternion.Euler(0f, c * 0.5f, 0f);
        }

        /// <summary>카메라가 얼마나 빨리 걷고(수평 속도) 돌아가는지(도/초).</summary>
        void CameraMotion(float dt, out float speed, out float yawRate, out float pitchRate)
        {
            var cam = transform.parent;
            Vector3 f = cam.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 p = cam.position;
            if (!camStarted) { camStarted = true; lastYaw = yaw; lastPitch = pitch; lastCamPos = p; }
            Vector3 d = p - lastCamPos;
            d.y = 0f;
            speed = d.magnitude / dt;
            yawRate = Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw) / dt, -720f, 720f);
            pitchRate = Mathf.Clamp((pitch - lastPitch) / dt, -720f, 720f);
            lastYaw = yaw; lastPitch = pitch; lastCamPos = p;
            if (speed > 12f) speed = 0f; // 순간이동·씬 전환
        }

        /// <summary>손이 향할 작업 지점(월드).</summary>
        static Vector3 WorkPoint(Interactable work)
        {
            if (work is Stain)
            {
                var r = work.GetComponentInChildren<Renderer>();
                if (r != null) return r.bounds.center + Vector3.up * r.bounds.extents.y;
            }
            if (work is Trash) return work.transform.position + Vector3.up * 0.06f;
            if (work is Furnace) return work.transform.position + Vector3.up * 0.7f;
            return work.transform.position + Vector3.up * 0.75f;
        }

        // ── 줍기: 진행 절반에서 컵이 손으로 옮겨지고, 완료하면 왼쪽 봉투로 던짐 ──
        void UpdateCarry(Interactable work, float progress)
        {
            var trash = work as Trash;
            if (trash != null && carried == null && anim.Shown == HeldTool.Empty && progress >= 0.5f)
            {
                carriedFrom = trash;
                var art = trash.transform.Find("CupArt");
                carried = MakeCupCopy(art);
                carried.transform.SetParent(hand.transform, false);
                carried.transform.localPosition = HandAnimator.Grip + new Vector3(0f, -0.06f, 0.02f);
                carried.transform.localRotation = Quaternion.identity;
                carried.transform.localScale = Vector3.one * 0.55f;
                carriedHidden = (art != null ? art : trash.transform).GetComponentsInChildren<Renderer>();
                foreach (var r in carriedHidden) r.enabled = false;
            }
            else if (carried != null && (trash == null || trash != carriedFrom || progress < 0.45f))
            {
                // 중간에 손을 뗌: 컵을 바닥에 돌려놓음
                if (carriedHidden != null)
                    foreach (var r in carriedHidden) if (r != null) r.enabled = true;
                Destroy(carried);
                carried = null; carriedFrom = null; carriedHidden = null;
            }
        }

        GameObject MakeCupCopy(Transform art)
        {
            GameObject go;
            if (art != null) go = Instantiate(art.gameObject);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.transform.localScale = new Vector3(0.1f, 0.08f, 0.1f);
            }
            go.name = "CarriedCup";
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            SetLayer(go.transform, hand.layer);
            go.SetActive(true);
            return go;
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            foreach (Transform c in t) SetLayer(c, layer);
        }

        void TossCarried(Interactable item)
        {
            GameObject cup = carried;
            carried = null; carriedFrom = null; carriedHidden = null;
            if (cup == null)
            {
                // 아주 빨리 주워서 손으로 옮길 틈이 없었으면 바닥에서 바로 날아감
                var art = item.transform.Find("CupArt");
                cup = MakeCupCopy(art);
                cup.transform.position = art != null ? art.position : item.transform.position;
                cup.transform.localScale = Vector3.one * 0.55f;
            }
            cup.transform.SetParent(transform.parent, true);
            StartCoroutine(TossToBagFrom(cup));
        }

        System.Collections.IEnumerator TossToBagFrom(GameObject cup)
        {
            var cam = transform.parent;
            Vector3 from = cup.transform.localPosition;
            Quaternion fromRot = cup.transform.localRotation;
            Vector3 startScale = cup.transform.localScale;
            float spin = Random.Range(160f, 260f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, tossTime))
            {
                if (cup == null || handAndBag == null) break;
                Vector3 to = cam.InverseTransformPoint(handAndBag.transform.position) + new Vector3(0f, -0.02f, 0f);
                float k = Mathf.Clamp01(t);
                cup.transform.localPosition = Vector3.Lerp(from, to, k) + new Vector3(0f, 0.09f, 0f) * Mathf.Sin(k * Mathf.PI);
                cup.transform.localRotation = fromRot * Quaternion.Euler(0f, 0f, spin * k);
                cup.transform.localScale = startScale * (1f - 0.75f * k * k);
                yield return null;
            }
            if (cup != null) Destroy(cup);
            anim.punch = 1f; // 봉투가 받으며 출렁 + 왼손이 꽉 쥠
        }

        /// <summary>화로: 봉투에서 쓰레기 조각(작은 컵)이 날아가 화로로 들어간다.</summary>
        System.Collections.IEnumerator TrashBitsToFurnace(Transform furnace, int count)
        {
            int n = Mathf.Clamp(count, 1, 5);
            var bits = new Transform[n];
            var from = new Vector3[n];
            var spin = new Vector3[n];
            Vector3 start = handAndBag.transform.position;
            for (int i = 0; i < n; i++)
            {
                var g = new GameObject("TrashBit").transform;
                ArtKit.Part(PrimitiveType.Cylinder, "Cup", g, Vector3.zero, new Vector3(0.05f, 0.07f, 0.05f), ArtKit.Cream, default, false);
                ArtKit.Part(PrimitiveType.Cylinder, "Band", g, Vector3.zero, new Vector3(0.053f, 0.03f, 0.053f), ArtKit.Orange, default, false);
                bits[i] = g;
                from[i] = start + Random.insideUnitSphere * 0.05f;
                spin[i] = Random.insideUnitSphere * 720f;
                g.position = from[i];
            }
            Vector3 to = furnace.TransformPoint(new Vector3(0f, 0.9f, 0.3f));   // 화로 앞 투입구
            for (float t = 0f; t < 1.3f; t += Time.deltaTime / 0.5f)
            {
                for (int i = 0; i < n; i++)
                {
                    if (bits[i] == null) continue;
                    float k = Mathf.Clamp01(t - i * 0.07f);
                    bits[i].position = Vector3.Lerp(from[i], to, k) + Vector3.up * (0.35f * Mathf.Sin(k * Mathf.PI));
                    bits[i].rotation = Quaternion.Euler(spin[i] * k);
                    bits[i].localScale = Vector3.one * (1f - 0.7f * k);
                }
                yield return null;
            }
            foreach (var b in bits) if (b != null) Destroy(b.gameObject);
        }

        static void Set(GameObject go, GameObject show)
        {
            if (go != null && go.activeSelf != (go == show)) go.SetActive(go == show);
=======
            reachOffset = Vector3.zero;
            tools?.ReleaseCup();
            if (!carried) return;
            carried.SetPositionAndRotation(cupHome.position, cupHome.rotation);
            carried.localScale = cupScale;
            carried = null;
>>>>>>> 2ae6368f0ac12dfb0e05c157bb151e4aa6abb6b9
        }
    }
}
