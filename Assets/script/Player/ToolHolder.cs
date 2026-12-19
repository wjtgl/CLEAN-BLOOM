using UnityEngine;

namespace CleanBloom
{
    /// <summary>1인칭 양손과 장비의 표시만 담당한다. 도구 선택과 판정은 PlayerInteractor에 있다.</summary>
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
        Vector3 cupScale;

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
            if (item is Trash)
            {
                RestoreCup();
                tools.Receive();
            }
            if (item is WaterStation) return;
            finish ??= new CleanFinishEffect(transform);
            finish.Play(item, interactor.cam.transform);
            if (item is Stain && LevelManager.Instance != null && LevelManager.Instance.FloorClean)
                StartCoroutine(finish.SweepFloor());
        }

        void LateUpdate()
        {
            if (Time.deltaTime > 0f) ApplyPose(Time.deltaTime);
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
            if (work is Trash) CarryCup(work.transform, p);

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

        // 판정 콜라이더는 제자리에 두고 컵 외형만 집어 올린다. 취소하면 원래 위치로 돌려놓는다.
        void CarryCup(Transform trash, float p)
        {
            if (p < .28f) return;
            if (!carried)
            {
                carried = trash.Find("CupArt");
                if (!carried) return;
                cupHome = new Pose(carried.localPosition, carried.localRotation);
                cupScale = carried.localScale;
            }
            float grab = Ease(.28f, .43f, p);
            float drop = Ease(.74f, .86f, p);
            var mouth = tools.Mouth;
            Vector3 caught = hands.Right.position + transform.up*.005f;
            Vector3 position = Vector3.Lerp(trash.TransformPoint(cupHome.position), caught, grab);
            position = Vector3.Lerp(position, mouth.position-mouth.up*.03f, drop);
            var rotation = Quaternion.Slerp(trash.rotation*cupHome.rotation, transform.rotation, grab);
            carried.SetPositionAndRotation(position, rotation);
            carried.localScale = cupScale * (Mathf.Lerp(1f, .39f, grab) * Mathf.Lerp(1f,.001f,drop));
        }

        void RestoreCup()
        {
            if (!carried) return;
            carried.SetLocalPositionAndRotation(cupHome.position, cupHome.rotation);
            carried.localScale = cupScale;
            carried = null;
        }
    }
}
