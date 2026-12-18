using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>
    /// 재시작/집/종료를 한 번 더 묻는 창. 글자 대신 동작 아이콘 + 체크(확인) / X(취소).
    /// 이 컴포넌트는 항상 켜져 있는 오브젝트에 두고, 실제 창은 자식(root)으로 둔다.
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [Tooltip("켜고 끌 창(자식). 비우면 첫 번째 자식")]
        public GameObject root;
        public Image actionIcon;
        [Tooltip("창 바탕(비우면 root 아래 'Box'). 팝업 테두리 그림으로 바꿔 씀")]
        public Image box;
        [Tooltip("팝업 테두리 모서리 크기(클수록 작아짐)")]
        public float popupCornerScale = 1.6f;
        public Button yesButton;
        public Button noButton;

        Action onYes;
        Action onNo;

        public bool IsOpen => root != null && root.activeSelf;

        void Awake()
        {
            if (root == null && transform.childCount > 0) root = transform.GetChild(0).gameObject;
            if (!ApplyConfirmArt()) ApplyPopupBase(); // 확인 창 아트가 있으면 그걸로, 없으면 팝업 테두리만
            yesButton.onClick.AddListener(Yes);
            noButton.onClick.AddListener(Cancel);
            root.SetActive(false);
        }

        // ───── 확인 창 아트 (Art/Resources/UI/Confirm, Layout.csv WithQuestion 768×544) ─────
        // 판 + [집 / 다시 / 종료 그림] + ? + 초록 체크(확인) · 주황 X(취소).
        // 어떤 그림을 띄울지는 Show에 넘어온 아이콘 이름(home / restart·retry / exit)으로 고른다.
        bool artMode;
        const float CfW = 768f, CfH = 544f;
        static Vector2 CP(float x, float y, float w, float h) => new Vector2(x + w * 0.5f - CfW * 0.5f, CfH * 0.5f - (y + h * 0.5f));
        static Sprite Cf(string n) => UIArt.Get("Confirm/" + n);

        bool ApplyConfirmArt()
        {
            if (root == null || Cf("Panel") == null || Cf("Yes") == null || Cf("No") == null || Cf("Home") == null) return false;

            foreach (Transform c in root.transform) c.gameObject.SetActive(false); // 예전 상자·버튼 숨김
            var art = UIArt.NewRect(root.transform, "ArtConfirm", Vector2.zero, new Vector2(CfW, CfH));
            art.localScale = Vector3.one * 0.9f;
            UIArt.NewImage(art, "Panel", Cf("Panel"), Vector2.zero, new Vector2(CfW, CfH), true).preserveAspect = false;
            actionIcon = UIArt.NewImage(art, "Action", Cf("Home"), CP(257f, 62f, 176f, 176f), new Vector2(176f, 176f));
            if (Cf("Question") != null)
                UIArt.NewImage(art, "Question", Cf("Question"), CP(436f, 67f, 104f, 166f), new Vector2(104f, 166f));
            yesButton = UIArt.NewButton(art, "Yes", Cf("Yes"), CP(96f, 229f, 256f, 256f), new Vector2(256f, 256f));
            noButton = UIArt.NewButton(art, "No", Cf("No"), CP(416f, 229f, 256f, 256f), new Vector2(256f, 256f));
            artMode = true;
            return true;
        }

        static Sprite ArtIconFor(Sprite icon)
        {
            string n = icon != null ? icon.name.ToLowerInvariant() : "";
            if (n.Contains("exit") || n.Contains("quit")) return Cf("Exit");
            if (n.Contains("restart") || n.Contains("retry")) return Cf("Retry");
            if (n.Contains("home")) return Cf("Home");
            return null; // 모르는 아이콘이면 넘어온 그림 그대로
        }

        /// <summary>바탕을 초록 테두리 팝업 그림(Art/Resources/UI/Popup/Popup_Base)으로. 그림이 없으면 그대로.</summary>
        void ApplyPopupBase()
        {
            if (box == null && root != null)
            {
                var t = root.transform.Find("Box");
                if (t != null) box = t.GetComponent<Image>();
            }
            if (box == null) return;
            var tex = Resources.Load<Texture2D>("UI/Popup/Popup_Base");
            if (tex == null) return;
            box.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(140f, 140f, 140f, 140f));
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = popupCornerScale;
            box.color = Color.white;
        }

        public void Show(Sprite icon, Action yes, Action no = null)
        {
            if (actionIcon != null)
            {
                var art = artMode ? ArtIconFor(icon) : null;
                actionIcon.sprite = art != null ? art : icon;
                actionIcon.enabled = actionIcon.sprite != null;
            }
            onYes = yes;
            onNo = no;
            root.SetActive(true);
            transform.SetAsLastSibling();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(noButton.gameObject);
        }

        void Yes()
        {
            var a = onYes;
            Close();
            a?.Invoke();
        }

        public void Cancel()
        {
            var a = onNo;
            Close();
            a?.Invoke();
        }

        void Close()
        {
            onYes = null;
            onNo = null;
            root.SetActive(false);
        }
    }
}
