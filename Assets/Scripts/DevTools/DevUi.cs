using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CountingStar.DevTools
{
    /// <summary>Builds plain uGUI widgets from code, so developer panels need no scene set-up.</summary>
    public class DevUi
    {
        static readonly Color PanelColor = new(0.05f, 0.06f, 0.09f, 0.85f);
        static readonly Color ButtonColor = new(0.22f, 0.26f, 0.35f, 1f);
        static readonly Color FieldColor = new(0.12f, 0.14f, 0.19f, 1f);
        const float FontSize = 20f;
        const float RowHeight = 34f;

        readonly TMP_FontAsset font;
        readonly Transform canvas;

        public DevUi(Transform parent, TMP_FontAsset font)
        {
            this.font = font;
            var go = new GameObject("Dev Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 1000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvas = go.transform;
        }

        /// <summary>Box that stacks its children and grows with them.</summary>
        /// <param name="corner">Screen corner it sticks to, e.g. (0, 1) = top left.</param>
        public RectTransform Panel(string name, Vector2 corner, Vector2 offset, float width, bool blocksClicks)
        {
            var go = new GameObject(name, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvas, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(width, 0f);
            var image = go.GetComponent<Image>();
            image.color = PanelColor;
            image.raycastTarget = blocksClicks;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rect;
        }

        public RectTransform Row(Transform parent)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            return (RectTransform)go.transform;
        }

        /// <param name="width">Fixed width, or 0 to fill the rest of the row.</param>
        public TMP_Text Text(Transform parent, string content, float width = 0f, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject("Text", typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = FontSize;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = content;
            SetWidth(go, width);
            return text;
        }

        public Button Button(Transform parent, string label, Action onClick, float width = 0f)
        {
            var go = new GameObject(label, typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            var button = go.GetComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None }; // WASD must not move the selection
            button.onClick.AddListener(() => onClick());
            SetWidth(go, width).minHeight = RowHeight;
            var labelRect = (RectTransform)Text(go.transform, label, 0f, TextAlignmentOptions.Center).transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Whole-number text box. <paramref name="onCommit"/> runs on Enter or when it loses focus.</summary>
        public TMP_InputField NumberField(Transform parent, float width, Action<int> onCommit)
        {
            GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = FieldColor;
            var field = go.GetComponent<TMP_InputField>();
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            field.fontAsset = font;
            field.pointSize = FontSize;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.textComponent.color = Color.white;
            field.textComponent.alignment = TextAlignmentOptions.Center;
            field.customCaretColor = true;
            field.caretColor = Color.white;
            ((TMP_Text)field.placeholder).text = "";
            field.onEndEdit.AddListener(s => { if (int.TryParse(s, out int value)) onCommit(value); });
            SetWidth(go, width).minHeight = RowHeight;
            return field;
        }

        static LayoutElement SetWidth(GameObject go, float width)
        {
            var element = go.AddComponent<LayoutElement>();
            if (width > 0f) element.minWidth = element.preferredWidth = width;
            else element.flexibleWidth = 1f;
            return element;
        }
    }
}
