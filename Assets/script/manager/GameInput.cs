using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CleanBloom
{
    /// <summary>
    /// 새 Input System(Unity 6 기본)과 옛 Input Manager 둘 다 동작하도록 감싼 입력.
    /// 액션 에셋 없이 키보드/마우스를 직접 읽는다.
    /// </summary>
    public static class GameInput
    {
        /// <summary>숫자열과 숫자 패드의 1(봉투), 2(걸레), 3(물 분사기).</summary>
        public static ToolKind? ToolDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k == null) return null;
                if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return ToolKind.Hand;
                if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return ToolKind.Mop;
                if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return ToolKind.Spray;
#else
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return ToolKind.Hand;
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return ToolKind.Mop;
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return ToolKind.Spray;
#endif
                return null;
            }
        }

#if ENABLE_INPUT_SYSTEM
        public static Vector2 Move
        {
            get
            {
                var k = Keyboard.current;
                if (k == null) return Vector2.zero;
                float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
                float y = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
                return new Vector2(x, y);
            }
        }

        /// <summary>옛 Input의 Mouse X/Y 축과 비슷한 크기로 맞춘 마우스 이동량.</summary>
        public static Vector2 Look => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;

        public static bool PrimaryDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        /// <summary>왼쪽 버튼을 누르고 있는 동안 true (꾹 눌러 작업).</summary>
        public static bool PrimaryHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool SecondaryDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool PauseDown => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        public static Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        public static Vector2 Look => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        public static bool PrimaryDown => Input.GetMouseButtonDown(0);
        public static bool PrimaryHeld => Input.GetMouseButton(0);
        public static bool SecondaryDown => Input.GetMouseButtonDown(1);
        public static bool PauseDown => Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
