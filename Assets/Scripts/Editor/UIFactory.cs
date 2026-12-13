using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SugarRushGirl.EditorTools
{
    static class UIFactory
    {
        public static readonly Color Pink = new Color(1f, 0.45f, 0.72f);
        public static readonly Color Plum = new Color(0.5f, 0.16f, 0.4f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static Font font;
        static Sprite buttonSprite;
        static Sprite panelSprite;

        public static Sprite PanelSprite => panelSprite;

        public static void LoadResources()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            buttonSprite = EditorUtil.LoadSprite("UI/ui_button");
            panelSprite = EditorUtil.LoadSprite("UI/ui_panel");
        }

        public static Canvas CreateCanvas(string name, Camera camera)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = ProjectLayers.UI };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject(nameof(EventSystem), typeof(EventSystem), typeof(StandaloneInputModule));
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = ProjectLayers.UI };
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? Center;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor alignment,
                                 Vector2 anchor, Vector2 position, Vector2 box, bool outline = true, Vector2? pivot = null)
        {
            var rt = Rect(name, parent, anchor, position, box, pivot);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = Plum;
                o.effectDistance = new Vector2(3f, -3f);
            }
            return label;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size, bool sliced = false)
        {
            var rt = Rect(name, parent, anchor, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.raycastTarget = false;
            return image;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size) =>
            CreateImage(parent, name, panelSprite, anchor, position, size, true);

        public static Image Dim(Transform parent, string name, float alpha)
        {
            var image = Stretch(name, parent).gameObject.AddComponent<Image>();
            image.color = new Color(0.25f, 0.05f, 0.25f, alpha);
            image.raycastTarget = true;
            return image;
        }

        public static Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, UnityAction onClick)
        {
            var image = CreateImage(parent, "Button_" + label, buttonSprite, anchor, position, size, true);
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.88f, 0.96f);
            colors.pressedColor = new Color(0.85f, 0.7f, 0.82f);
            button.colors = colors;

            Label(image.transform, "Label", label, 46, Color.white, TextAnchor.MiddleCenter, Center, new Vector2(0f, 4f), size);
            UnityEventTools.AddPersistentListener(button.onClick, onClick);
            return button;
        }
    }
}
