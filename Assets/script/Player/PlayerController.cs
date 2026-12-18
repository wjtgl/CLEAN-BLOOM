using UnityEngine;

namespace CleanBloom
{
    /// <summary>
    /// 1인칭 이동(WASD) + 마우스 시점. CharacterController 사용.
    /// 구조: Player(이 스크립트, CharacterController) └ CameraPivot(Camera, 눈높이 1.6m)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        /// <summary>메뉴/일시정지/결과 화면에서 true → 이동·시점·클릭 정지.</summary>
        public static bool InputLocked;

        [Header("참조")]
        public Transform cameraPivot;

        [Header("이동")]
        public float moveSpeed = 4f;
        public float gravity = -20f;
        [Tooltip("청소·줍기·화로·급수대 작업 중에는 제자리에 멈춤")]
        public bool lockMoveWhileWorking = true;
        [Tooltip("작업 중에 시점(마우스)도 고정할지")]
        public bool lockLookWhileWorking = false;

        [Header("시점")]
        public float mouseSensitivity = 2f;
        public bool invertY = false;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        CharacterController cc;
        PlayerInteractor interactor;
        float pitch;
        float verticalVelocity;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            interactor = GetComponent<PlayerInteractor>();
            if (cameraPivot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
            if (cameraPivot != null)
            {
                pitch = cameraPivot.localEulerAngles.x;
                if (pitch > 180f) pitch -= 360f;
            }
        }

        void Update()
        {
            if (InputLocked || Time.timeScale == 0f) return;

            bool working = interactor != null && interactor.Current != null;

            // 시점
            Vector2 look = (working && lockLookWhileWorking) ? Vector2.zero : GameInput.Look * mouseSensitivity;
            transform.Rotate(0f, look.x, 0f, Space.Self);
            pitch += invertY ? look.y : -look.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            // 이동
            Vector2 input = (working && lockMoveWhileWorking) ? Vector2.zero : Vector2.ClampMagnitude(GameInput.Move, 1f);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * moveSpeed;

            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;

            cc.Move(move * Time.deltaTime);
        }

        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void OnApplicationFocus(bool focus)
        {
            // 창을 다시 눌렀을 때 플레이 중이면 커서를 다시 잠근다
            if (focus && !InputLocked) LockCursor(true);
        }
    }
}
