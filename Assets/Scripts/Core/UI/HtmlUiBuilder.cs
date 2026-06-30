using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using BurgerSim.Core.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BurgerSim.Core.UI
{
    public static class HtmlUiBuilder
    {
        private sealed class MenuBuildContext
        {
            public UIHandler Handler;
            public Font Font;
            public Color TextColor;
            public Color PanelColor;
            public Color ButtonColor;
        }

        public static RectTransform Build(string markup, UIHandler handler, RectTransform parent, string generatedRootName)
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));
            if (parent == null)
                throw new ArgumentNullException(nameof(parent));
            if (string.IsNullOrWhiteSpace(markup))
                throw new ArgumentException("Markup cannot be empty.", nameof(markup));

            EnsureEventSystem();

            var rootGo = new GameObject(string.IsNullOrWhiteSpace(generatedRootName) ? "GeneratedHtmlUi" : generatedRootName, typeof(RectTransform));
            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.SetParent(parent, false);
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var xml = new XmlDocument();
            xml.LoadXml(markup);

            var documentNode = xml.DocumentElement;
            if (documentNode == null)
                return rootRt;

            var children = documentNode.Name.Equals("ui", StringComparison.OrdinalIgnoreCase)
                ? documentNode.ChildNodes
                : xml.ChildNodes;

            foreach (XmlNode node in children)
            {
                if (node.NodeType != XmlNodeType.Element)
                    continue;

                BuildNode(node, rootRt, handler, font);
            }

            return rootRt;
        }

        private static void BuildNode(XmlNode node, RectTransform parent, UIHandler handler, Font font)
        {
            switch (node.Name.ToLowerInvariant())
            {
                case "panel":
                case "div":
                    BuildPanel(node, parent, handler, font);
                    break;

                case "text":
                    BuildText(node, parent, handler, font);
                    break;

                case "button":
                    BuildButton(node, parent, handler, font, null);
                    break;

                case "menu":
                    BuildMenu(node, parent, handler, font);
                    break;
            }
        }

        private static RectTransform BuildPanel(XmlNode node, RectTransform parent, UIHandler handler, Font font)
        {
            var id = GetAttribute(node, "id", "Panel");
            var panelGo = new GameObject(id, typeof(RectTransform), typeof(Image));
            var rt = panelGo.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            var image = panelGo.GetComponent<Image>();
            ApplyBackground(node, image);
            ApplyLayout(node, rt, new Vector2(400f, 240f));

            handler.RegisterElement(id, panelGo);

            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element)
                    continue;

                BuildNode(child, rt, handler, font);
            }

            return rt;
        }

        private static void BuildText(XmlNode node, RectTransform parent, UIHandler handler, Font font)
        {
            var id = GetAttribute(node, "id", "Text");
            var go = new GameObject(id, typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);

            ApplyLayout(node, rt, new Vector2(320f, 80f));

            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = GetAttribute(node, "value", node.InnerText ?? string.Empty);
            text.color = ParseColor(GetAttribute(node, "color", "#FFFFFFFF"), Color.white);
            text.fontSize = ParseInt(GetAttribute(node, "fontSize", "28"), 28);
            text.alignment = ParseTextAnchor(GetAttribute(node, "align", "middle-center"));
            text.raycastTarget = false;

            handler.RegisterElement(id, go);
        }

        private static Button BuildButton(XmlNode node, RectTransform parent, UIHandler handler, Font font, Action onClickOverride)
        {
            var id = GetAttribute(node, "id", "Button");
            var go = new GameObject(id, typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            ApplyLayout(node, rt, new Vector2(240f, 72f));

            var img = go.GetComponent<Image>();
            img.color = ParseColor(GetAttribute(node, "buttonColor", "#2A2A2AE6"), new Color(0.16f, 0.16f, 0.16f, 0.9f));

            var btn = go.GetComponent<Button>();
            var label = CreateCenteredLabel(go.transform, font, GetAttribute(node, "text", id));
            label.color = ParseColor(GetAttribute(node, "textColor", "#FFFFFFFF"), Color.white);

            var eventId = GetAttribute(node, "event", string.Empty);

            btn.onClick.AddListener(() =>
            {
                onClickOverride?.Invoke();

                if (!string.IsNullOrWhiteSpace(eventId))
                {
                    var arg = new AppEventArg()
                        .Add("elementId", id)
                        .Add("eventId", eventId);

                    AppEvents.Publish(eventId, arg);
                }
            });

            handler.RegisterElement(id, go);
            return btn;
        }

        private static void BuildMenu(XmlNode node, RectTransform parent, UIHandler handler, Font font)
        {
            var id = GetAttribute(node, "id", "Menu");
            var menuRootGo = new GameObject(id, typeof(RectTransform));
            var menuRoot = menuRootGo.GetComponent<RectTransform>();
            menuRoot.SetParent(parent, false);
            ApplyLayout(node, menuRoot, new Vector2(360f, 700f));

            handler.RegisterElement(id, menuRootGo);

            var toggleButtonGo = new GameObject($"{id}_Toggle", typeof(RectTransform), typeof(Image), typeof(Button));
            var toggleRt = toggleButtonGo.GetComponent<RectTransform>();
            toggleRt.SetParent(menuRoot, false);
            toggleRt.anchorMin = new Vector2(0f, 1f);
            toggleRt.anchorMax = new Vector2(0f, 1f);
            toggleRt.pivot = new Vector2(0f, 1f);
            toggleRt.anchoredPosition = Vector2.zero;
            toggleRt.sizeDelta = new Vector2(ParseFloat(GetAttribute(node, "buttonWidth", "160"), 160f), ParseFloat(GetAttribute(node, "buttonHeight", "64"), 64f));

            var toggleImage = toggleButtonGo.GetComponent<Image>();
            toggleImage.color = ParseColor(GetAttribute(node, "buttonColor", "#243A5AE6"), new Color(0.14f, 0.23f, 0.35f, 0.9f));

            var toggleButton = toggleButtonGo.GetComponent<Button>();
            CreateCenteredLabel(toggleButtonGo.transform, font, GetAttribute(node, "buttonText", "Menu"));

            var dropdownGo = new GameObject($"{id}_Dropdown", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var dropdownRt = dropdownGo.GetComponent<RectTransform>();
            dropdownRt.SetParent(menuRoot, false);
            dropdownRt.anchorMin = new Vector2(0f, 1f);
            dropdownRt.anchorMax = new Vector2(0f, 1f);
            dropdownRt.pivot = new Vector2(0f, 1f);
            dropdownRt.anchoredPosition = new Vector2(0f, -toggleRt.sizeDelta.y - 8f);
            dropdownRt.sizeDelta = new Vector2(ParseFloat(GetAttribute(node, "menuWidth", "320"), 320f), 0f);

            var dropdownImage = dropdownGo.GetComponent<Image>();
            dropdownImage.color = ParseColor(GetAttribute(node, "menuColor", "#000000B3"), new Color(0f, 0f, 0f, 0.7f));

            var layout = dropdownGo.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = dropdownGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            dropdownGo.SetActive(false);
            toggleButton.onClick.AddListener(() => dropdownGo.SetActive(!dropdownGo.activeSelf));

            handler.RegisterElement($"{id}_Toggle", toggleButtonGo);
            handler.RegisterElement($"{id}_Dropdown", dropdownGo);

            var ctx = new MenuBuildContext
            {
                Handler = handler,
                Font = font,
                TextColor = Color.white,
                PanelColor = new Color(0f, 0f, 0f, 0.6f),
                ButtonColor = new Color(0.2f, 0.2f, 0.2f, 0.95f)
            };

            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element || !child.Name.Equals("item", StringComparison.OrdinalIgnoreCase))
                    continue;

                BuildMenuItem(child, dropdownRt, ctx, 0);
            }
        }

        private static void BuildMenuItem(XmlNode itemNode, RectTransform parent, MenuBuildContext ctx, int depth)
        {
            var id = GetAttribute(itemNode, "id", "Item");
            var text = GetAttribute(itemNode, "text", id);
            var eventId = GetAttribute(itemNode, "event", string.Empty);

            var containerGo = new GameObject($"{id}_Container", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var containerRt = containerGo.GetComponent<RectTransform>();
            containerRt.SetParent(parent, false);

            var vertical = containerGo.GetComponent<VerticalLayoutGroup>();
            vertical.spacing = 6f;
            vertical.childControlHeight = true;
            vertical.childControlWidth = true;
            vertical.childForceExpandHeight = false;
            vertical.padding = new RectOffset(18 * depth, 0, 0, 0);

            var fitter = containerGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var buttonGo = new GameObject(id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            var buttonRt = buttonGo.GetComponent<RectTransform>();
            buttonRt.SetParent(containerRt, false);
            buttonRt.sizeDelta = new Vector2(0f, 54f);

            var layoutElement = buttonGo.GetComponent<LayoutElement>();
            layoutElement.preferredHeight = 54f;

            var image = buttonGo.GetComponent<Image>();
            image.color = ctx.ButtonColor;

            var button = buttonGo.GetComponent<Button>();
            var label = CreateCenteredLabel(buttonGo.transform, ctx.Font, text);
            label.alignment = TextAnchor.MiddleLeft;
            label.color = ctx.TextColor;
            label.rectTransform.offsetMin = new Vector2(18f, 0f);

            ctx.Handler.RegisterElement(id, buttonGo);

            var childItems = new List<XmlNode>();
            foreach (XmlNode child in itemNode.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element && child.Name.Equals("item", StringComparison.OrdinalIgnoreCase))
                    childItems.Add(child);
            }

            if (childItems.Count == 0)
            {
                button.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrWhiteSpace(eventId))
                    {
                        var arg = new AppEventArg()
                            .Add("elementId", id)
                            .Add("eventId", eventId)
                            .Add("text", text);

                        AppEvents.Publish(eventId, arg);
                    }
                });

                return;
            }

            label.text = $"> {text}";

            var childPanelGo = new GameObject($"{id}_Children", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            var childPanelRt = childPanelGo.GetComponent<RectTransform>();
            childPanelRt.SetParent(containerRt, false);

            var childPanelImage = childPanelGo.GetComponent<Image>();
            childPanelImage.color = ctx.PanelColor;

            var childLayout = childPanelGo.GetComponent<VerticalLayoutGroup>();
            childLayout.spacing = 5f;
            childLayout.padding = new RectOffset(8, 8, 8, 8);
            childLayout.childControlHeight = true;
            childLayout.childControlWidth = true;
            childLayout.childForceExpandHeight = false;

            var childFitter = childPanelGo.GetComponent<ContentSizeFitter>();
            childFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            childPanelGo.SetActive(false);
            button.onClick.AddListener(() => childPanelGo.SetActive(!childPanelGo.activeSelf));

            ctx.Handler.RegisterElement($"{id}_Children", childPanelGo);

            foreach (var child in childItems)
                BuildMenuItem(child, childPanelRt, ctx, depth + 1);
        }

        private static Text CreateCenteredLabel(Transform parent, Font font, string value)
        {
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.SetParent(parent, false);
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            var text = labelGo.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = 26;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static void ApplyBackground(XmlNode node, Image image)
        {
            var background = GetAttribute(node, "background", "transparent");
            if (background.Equals("transparent", StringComparison.OrdinalIgnoreCase))
            {
                image.color = new Color(0f, 0f, 0f, 0f);
            }
            else
            {
                image.color = ParseColor(background, new Color(0f, 0f, 0f, 0.35f));
            }

            var imagePath = GetAttribute(node, "backgroundImage", string.Empty);
            if (!string.IsNullOrWhiteSpace(imagePath))
            {
                var sprite = Resources.Load<Sprite>(imagePath);
                if (sprite != null)
                {
                    var preserveAspect = GetAttribute(node, "backgroundImagePreserveAspect", "false")
                        .Trim()
                        .ToLowerInvariant() == "true";
                    var tint = ParseColor(GetAttribute(node, "backgroundImageTint", "#FFFFFFFF"), Color.white);

                    image.sprite = sprite;
                    image.preserveAspect = preserveAspect;
                    image.type = Image.Type.Simple;
                    image.color = tint;
                }
            }
        }

        private static void ApplyLayout(XmlNode node, RectTransform rt, Vector2 defaultSize)
        {
            var anchor = GetAttribute(node, "anchor", "middle-center");
            var anchorPoint = ParseAnchor(anchor);
            rt.anchorMin = anchorPoint;
            rt.anchorMax = anchorPoint;
            rt.pivot = anchorPoint;

            var widthPercentText = GetAttribute(node, "widthPercent", string.Empty);
            if (!string.IsNullOrWhiteSpace(widthPercentText))
            {
                var widthPercent = Mathf.Clamp01(ParseFloat(widthPercentText, 1f));
                var left = 0.5f - (widthPercent * 0.5f);
                var right = 0.5f + (widthPercent * 0.5f);

                rt.anchorMin = new Vector2(left, anchorPoint.y);
                rt.anchorMax = new Vector2(right, anchorPoint.y);
                rt.pivot = new Vector2(0.5f, anchorPoint.y);
                rt.sizeDelta = new Vector2(0f, ParseFloat(GetAttribute(node, "height", defaultSize.y.ToString(CultureInfo.InvariantCulture)), defaultSize.y));
            }
            else
            {
                rt.sizeDelta = new Vector2(
                    ParseFloat(GetAttribute(node, "width", defaultSize.x.ToString(CultureInfo.InvariantCulture)), defaultSize.x),
                    ParseFloat(GetAttribute(node, "height", defaultSize.y.ToString(CultureInfo.InvariantCulture)), defaultSize.y));
            }

            rt.anchoredPosition = new Vector2(
                ParseFloat(GetAttribute(node, "x", "0"), 0f),
                ParseFloat(GetAttribute(node, "y", "0"), 0f));
        }

        private static Vector2 ParseAnchor(string value)
        {
            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "top-left": return new Vector2(0f, 1f);
                case "top-center": return new Vector2(0.5f, 1f);
                case "top-right": return new Vector2(1f, 1f);
                case "middle-left": return new Vector2(0f, 0.5f);
                case "middle-right": return new Vector2(1f, 0.5f);
                case "bottom-left": return new Vector2(0f, 0f);
                case "bottom-center": return new Vector2(0.5f, 0f);
                case "bottom-right": return new Vector2(1f, 0f);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        private static TextAnchor ParseTextAnchor(string value)
        {
            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "upper-left": return TextAnchor.UpperLeft;
                case "upper-center": return TextAnchor.UpperCenter;
                case "upper-right": return TextAnchor.UpperRight;
                case "middle-left": return TextAnchor.MiddleLeft;
                case "middle-right": return TextAnchor.MiddleRight;
                case "lower-left": return TextAnchor.LowerLeft;
                case "lower-center": return TextAnchor.LowerCenter;
                case "lower-right": return TextAnchor.LowerRight;
                default: return TextAnchor.MiddleCenter;
            }
        }

        private static string GetAttribute(XmlNode node, string key, string defaultValue)
        {
            var value = node.Attributes?[key]?.Value;
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        private static int ParseInt(string raw, int defaultValue)
        {
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : defaultValue;
        }

        private static float ParseFloat(string raw, float defaultValue)
        {
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? value
                : defaultValue;
        }

        private static Color ParseColor(string raw, Color defaultColor)
        {
            if (ColorUtility.TryParseHtmlString(raw, out var color))
                return color;

            return defaultColor;
        }

        private static void EnsureEventSystem()
        {
            var existingSystems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (existingSystems.Length > 0)
            {
                var primarySystem = existingSystems[0];

                for (var index = 1; index < existingSystems.Length; index++)
                {
                    if (existingSystems[index] != null)
                        UnityEngine.Object.Destroy(existingSystems[index].gameObject);
                }

                var currentGameObject = primarySystem.gameObject;
                var legacyModule = currentGameObject.GetComponent<StandaloneInputModule>();
                if (legacyModule != null)
                    UnityEngine.Object.Destroy(legacyModule);

                if (currentGameObject.GetComponent<InputSystemUIInputModule>() == null)
                    currentGameObject.AddComponent<InputSystemUIInputModule>();

                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }
    }
}

