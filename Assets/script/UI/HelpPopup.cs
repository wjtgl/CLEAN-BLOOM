using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CleanBloom
{
    /// <summary>
    /// 글자 없는 조작 도움말 팝업. 실행 중에 Art/Resources/UI/Help 그림으로 만든다.
    /// 윗줄: WASD → 이동 / ← 마우스 → + 눈 → 둘러보기 / Esc → 일시정지
    /// 아랫줄: 왼쪽 클릭 → 줍기 · 걸레질 · 물 뿌리기
    /// 여는 곳: 메인 화면·일시정지 창의 도움말 버튼, H 키. 닫기: X 또는 Esc.
    /// </summary>
    public class HelpPopup : MonoBehaviour
    {
        static HelpPopup instance;

        public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

        /// <summary>도움말 단축키 H (F1은 치트: 시간 1분 감소).</summary>
        public static bool HotkeyDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.H);
#endif
            }
        }

        /// <summary>도움말 여는 버튼 그림(물음표 책 Help_Icon). 없으면 펼친 책 → 마우스 순.</summary>
        public static Sprite ButtonSprite => UIArt.Get("Help/Help_Icon") ?? UIArt.Get("Help/Common/Book") ?? UIArt.Get("Help/Help_Mouse");

        public static void Open()
        {
            if (instance == null) instance = Build();
            if (instance == null) return;
            instance.gameObject.SetActive(true);
            instance.transform.SetAsLastSibling();
        }

        public static void Close()
        {
            if (instance != null) instance.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        static Sprite H(string name) => UIArt.Get("Help/Help_" + name);

        // ───── 두 쪽 아트 (Art/Resources/UI/Help/Page1·2_NoButtons + Common/*, Layout.csv 좌표 1536×1056) ─────
        // 1쪽: 조작(WASD·마우스·Esc / 클릭 → 줍기·걸레·분사)  2쪽: 청소 순서(컵→봉투→화로, 걸레→수도→깨끗,
        // 빈 분사기→수도→가득) · 길안내 · 5분 → 꽃 메달. X / 이전·다음(끝 쪽은 회색) / 쪽수(1/2, 2/2)는 실제 버튼.
        const float PageW = 1536f, PageH = 1056f;
        static Vector2 LP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - PageW * 0.5f, PageH * 0.5f - (y + h * 0.5f));

        Image pageImage, indexImage;
        Button prevButton, nextButton;
        Sprite[] pages, indexes;
        Sprite prevOn, prevOff, nextOn, nextOff;
        int page;

        static Sprite C(string n) => UIArt.Get("Help/Common/" + n);

        static HelpPopup BuildPaged(Canvas canvas)
        {
            var p1 = UIArt.Get("Help/Page1_NoButtons");
            var p2 = UIArt.Get("Help/Page2_NoButtons");
            if (p1 == null || p2 == null || C("Close") == null || C("Next") == null || C("Previous") == null) return null;

            var root = NewDim(canvas);
            var popup = root.AddComponent<HelpPopup>();
            var panel = UIArt.NewRect(root.transform, "HelpPanel", Vector2.zero, new Vector2(PageW, PageH));
            panel.localScale = Vector3.one * 0.95f;

            popup.pages = new[] { p1, p2 };
            popup.indexes = new[] { C("Index1"), C("Index2") };
            popup.prevOn = C("Previous"); popup.prevOff = C("Previous_Disabled");
            popup.nextOn = C("Next"); popup.nextOff = C("Next_Disabled");

            popup.pageImage = UIArt.NewImage(panel, "Page", p1, Vector2.zero, new Vector2(PageW, PageH), true);
            popup.pageImage.preserveAspect = false;

            var close = UIArt.NewButton(panel, "Close", C("Close"), LP(1356f, 75f, 138f, 138f), new Vector2(138f, 138f));
            close.onClick.AddListener(Close);
            popup.prevButton = UIArt.NewButton(panel, "Previous", popup.prevOn, LP(518f, 852f, 104f, 104f), new Vector2(104f, 104f));
            popup.prevButton.onClick.AddListener(() => popup.SetPage(popup.page - 1));
            popup.nextButton = UIArt.NewButton(panel, "Next", popup.nextOn, LP(914f, 852f, 104f, 104f), new Vector2(104f, 104f));
            popup.nextButton.onClick.AddListener(() => popup.SetPage(popup.page + 1));
            popup.indexImage = UIArt.NewImage(panel, "Index", popup.indexes[0], LP(668f, 859f, 200f, 90f), new Vector2(200f, 90f));

            popup.SetPage(0);
            root.SetActive(false);
            return popup;
        }

        void SetPage(int i)
        {
            if (pages == null) return;
            page = Mathf.Clamp(i, 0, pages.Length - 1);
            pageImage.sprite = pages[page];
            if (indexImage != null && indexes != null && page < indexes.Length && indexes[page] != null) indexImage.sprite = indexes[page];
            bool canPrev = page > 0, canNext = page < pages.Length - 1;
            SetArrow(prevButton, canPrev, prevOn, prevOff);
            SetArrow(nextButton, canNext, nextOn, nextOff);
        }

        static void SetArrow(Button b, bool on, Sprite onS, Sprite offS)
        {
            if (b == null) return;
            b.interactable = on;
            var img = (Image)b.targetGraphic;
            if (onS != null && offS != null) img.sprite = on ? onS : offS;
            img.color = Color.white;
        }

        void OnEnable()
        {
            if (pages != null) SetPage(0); // 열 때마다 1쪽부터
        }

        void Update()
        {
            if (pages == null) return;
            // 키보드로도 넘기기: ← → / A D
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return;
            if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) SetPage(page - 1);
            if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) SetPage(page + 1);
#else
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) SetPage(page - 1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) SetPage(page + 1);
#endif
        }

        static GameObject NewDim(Canvas canvas)
        {
            var root = new GameObject("HelpPopup", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            var rrt = (RectTransform)root.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            return root;
        }

        static HelpPopup Build()
        {
            var cv = UIArt.TopCanvas();
            if (cv != null)
            {
                var paged = BuildPaged(cv); // 두 쪽 아트가 있으면 그것으로
                if (paged != null) return paged;
            }
            // (아래는 낱개 그림으로 만드는 예전 한 쪽 도움말: 두 쪽 아트가 없을 때만 사용)
            var canvas = UIArt.TopCanvas();
            if (canvas == null || UIArt.Get("Popup/Popup_Base", UIArt.PopupBorder) == null || H("Mouse") == null)
            {
                Debug.LogWarning("[CleanBloom] 도움말 그림(Art/Resources/UI/Help, Popup)이 없어서 도움말을 열 수 없어요.");
                return null;
            }

            // 화면 전체를 덮는 어두운 판
            var root = new GameObject("HelpPopup", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);
            var rrt = (RectTransform)root.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            var dim = root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            var popup = root.AddComponent<HelpPopup>();

            var box = UIArt.PopupBase(root.transform, new Vector2(1500f, 900f), 1f).transform;

            // ── 윗줄: 이동 / 둘러보기 / 일시정지
            float y1 = 215f;
            UIArt.NewImage(box, "W", H("W"), new Vector2(-560f, y1 + 60f), new Vector2(100f, 100f));
            UIArt.NewImage(box, "A", H("A"), new Vector2(-670f, y1 - 50f), new Vector2(100f, 100f));
            UIArt.NewImage(box, "S", H("S"), new Vector2(-560f, y1 - 50f), new Vector2(100f, 100f));
            UIArt.NewImage(box, "D", H("D"), new Vector2(-450f, y1 - 50f), new Vector2(100f, 100f));
            UIArt.NewImage(box, "Move", H("Move"), new Vector2(-310f, y1), new Vector2(150f, 150f));

            UIArt.NewImage(box, "LookLeft", H("Left"), new Vector2(-160f, y1), new Vector2(70f, 70f));
            UIArt.NewImage(box, "Mouse", H("Mouse"), new Vector2(-60f, y1), new Vector2(110f, 165f));
            UIArt.NewImage(box, "LookRight", H("Right"), new Vector2(40f, y1), new Vector2(70f, 70f));
            UIArt.NewImage(box, "Look", H("Look"), new Vector2(180f, y1), new Vector2(150f, 120f));

            UIArt.NewImage(box, "Esc", H("Esc"), new Vector2(400f, y1), new Vector2(175f, 105f));
            UIArt.NewImage(box, "Pause", H("Pause"), new Vector2(590f, y1), new Vector2(140f, 140f));

            // ── 아랫줄: 왼쪽 클릭 → 줍기 / 걸레질 / 물 뿌리기 (도구는 자동으로 골라짐)
            float y2 = -160f;
            UIArt.NewImage(box, "Click", H("Click"), new Vector2(-620f, y2), new Vector2(115f, 175f));
            UIArt.NewImage(box, "ClickRays", H("ClickRays"), new Vector2(-545f, y2 + 95f), new Vector2(80f, 50f));
            UIArt.NewImage(box, "ActionArrow", H("ActionArrow"), new Vector2(-480f, y2), new Vector2(85f, 90f));
            UIArt.NewImage(box, "Pickup", H("Pickup"), new Vector2(-235f, y2), new Vector2(320f, 282f));
            UIArt.NewImage(box, "Wipe", H("Wipe"), new Vector2(110f, y2), new Vector2(330f, 275f));
            UIArt.NewImage(box, "Spray", H("Spray"), new Vector2(455f, y2), new Vector2(325f, 278f));

            // ── 닫기
            var close = UIArt.NewButton(box, "CloseButton", UIArt.Get("Popup/Popup_Close"), new Vector2(690f, 400f), new Vector2(110f, 110f));
            close.onClick.AddListener(Close);

            root.SetActive(false);
            return popup;
        }
    }
}
