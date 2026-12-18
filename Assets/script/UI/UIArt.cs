using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CleanBloom
{
    /// <summary>
    /// 실행 중에 Resources(Assets/Art/Resources/UI/...) 그림으로 UI를 만드는 공용 도우미.
    /// 씬을 다시 만들지 않아도 새 아트를 붙일 수 있게 한다.
    /// </summary>
    public static class UIArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Font font;

        public static readonly Color DarkGreen = new Color(6f / 255f, 77f / 255f, 67f / 255f);
        public static readonly Vector4 PopupBorder = new Vector4(140f, 140f, 140f, 140f);

        /// <summary>Resources/UI/{path}.png 를 Sprite로. border가 있으면 9-slice.</summary>
        public static Sprite Get(string path) => Get(path, Vector4.zero);

        public static Sprite Get(string path, Vector4 border)
        {
            string key = path + "|" + border;
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            var tex = Resources.Load<Texture2D>("UI/" + path);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
            cache[key] = s;
            return s;
        }

        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>부모 가운데 기준으로 놓는 RectTransform.</summary>
        public static RectTransform NewRect(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image NewImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, bool raycast = false)
        {
            var img = NewRect(parent, name, pos, size).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = raycast;
            return img;
        }

        public static Button NewButton(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var img = NewImage(parent, name, sprite, pos, size, true);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.highlightedColor = new Color(1f, 1f, 0.88f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            cb.selectedColor = Color.white;
            b.colors = cb;
            return b;
        }

        public static Text NewText(Transform parent, string name, string text, int size, Vector2 pos, Vector2 box, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = NewRect(parent, name, pos, box).gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontStyle = FontStyle.Bold;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>초록 테두리 팝업 바탕(9-slice). cornerScale이 클수록 모서리가 작아짐.</summary>
        public static Image PopupBase(Transform parent, Vector2 size, float cornerScale)
        {
            var s = Get("Popup/Popup_Base", PopupBorder);
            var img = NewImage(parent, "PopupBase", s, Vector2.zero, size, true);
            img.preserveAspect = false;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = cornerScale;
            return img;
        }

        /// <summary>기존 바탕 Image를 팝업 그림으로 바꾼다.</summary>
        public static void ApplyPopup(Image box, float cornerScale)
        {
            if (box == null) return;
            var s = Get("Popup/Popup_Base", PopupBorder);
            if (s == null) return;
            box.sprite = s;
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = cornerScale;
            box.color = Color.white;
        }

        /// <summary>화면 맨 위에 그려지는 캔버스(Overlay 중 sortingOrder가 가장 높은 것).</summary>
        public static Canvas TopCanvas()
        {
            Canvas best = null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || !c.isActiveAndEnabled) continue;
                if (best == null || c.sortingOrder > best.sortingOrder) best = c;
            }
            return best;
        }

        /// <summary>패널 안에서 바탕 Image(Box/Base/PopupBase)를 찾는다.</summary>
        public static Image FindBox(GameObject panel)
        {
            if (panel == null) return null;
            foreach (var n in new[] { "Box", "Base", "PopupBase" })
            {
                var t = panel.transform.Find(n);
                if (t != null)
                {
                    var img = t.GetComponent<Image>();
                    if (img != null) return img;
                }
            }
            return null;
        }
    }
}
