using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BurgerSim.Core.Events;
using BurgerSim.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BurgerSim.Game.UI.Xml
{
    public sealed class KitchenXmlController : MonoBehaviour, IXmlUiController
    {
        private const string BurgerCatalogResource = "Data/burger";

        private static readonly string[] BunTypes =
        {
            "Normál zsömle",
            "Duplán vágott zsömle",
            "Royal zsömle",
            "BigMac zsömle",
            "Burgonyás zsömle",
            "Maestro zsömle",
            "Tortilla",
            "Big Tasty zsömle"
        };

        private UIHandler _uiHandler;
        private string _selectedBunType = "Normál zsömle";
        private string _pressBunType = string.Empty;
        private string _toastBunType = string.Empty;

        private readonly Dictionary<string, Image> _bunTypeImages = new Dictionary<string, Image>(StringComparer.Ordinal);
        private readonly Dictionary<string, Text> _bunTypeLabels = new Dictionary<string, Text>(StringComparer.Ordinal);

        public void Initialize(UIHandler uiHandler, string _)
        {
            _uiHandler = uiHandler;

            _uiHandler.SetVisible("KitchenDimOverlay", false);
            _uiHandler.SetVisible("KitchenMenuPanel", false);
            _uiHandler.SetVisible("RecipesPanel", false);
            _uiHandler.SetVisible("BunsStationPanel", true);
            _uiHandler.SetVisible("OtherStationsPlaceholder", false);

            UpdateOrderDisplay();
            BuildRecipesText();
            BuildBunPickerList();
            ConfigureBunDropZones();
            RefreshBunStatuses();
            SetStationButtonStyles("buns");

            AppEvents.Subscribe("ui.kitchen.menu.toggle", OnMenuToggleClicked);
            AppEvents.Subscribe("ui.kitchen.menu.continue", OnMenuContinueClicked);
            AppEvents.Subscribe("ui.kitchen.menu.recipes", OnMenuRecipesClicked);
            AppEvents.Subscribe("ui.kitchen.menu.backToMain", OnBackToMainClicked);
            AppEvents.Subscribe("ui.kitchen.recipes.back", OnRecipesBackClicked);

            AppEvents.Subscribe("ui.kitchen.station.buns", OnStationBunsClicked);
            AppEvents.Subscribe("ui.kitchen.station.package", OnStationOtherClicked);
            AppEvents.Subscribe("ui.kitchen.station.topping", OnStationOtherClicked);
            AppEvents.Subscribe("ui.kitchen.station.uhc", OnStationOtherClicked);

            AppEvents.Subscribe("ui.kitchen.buns.drop", OnBunDropped);
            AppEvents.Subscribe("ui.kitchen.machine.pull", OnBunPullClicked);
            AppEvents.Subscribe("ui.kitchen.toast.pull", OnToastPullClicked);
        }

        public void Teardown()
        {
            AppEvents.Unsubscribe("ui.kitchen.menu.toggle", OnMenuToggleClicked);
            AppEvents.Unsubscribe("ui.kitchen.menu.continue", OnMenuContinueClicked);
            AppEvents.Unsubscribe("ui.kitchen.menu.recipes", OnMenuRecipesClicked);
            AppEvents.Unsubscribe("ui.kitchen.menu.backToMain", OnBackToMainClicked);
            AppEvents.Unsubscribe("ui.kitchen.recipes.back", OnRecipesBackClicked);

            AppEvents.Unsubscribe("ui.kitchen.station.buns", OnStationBunsClicked);
            AppEvents.Unsubscribe("ui.kitchen.station.package", OnStationOtherClicked);
            AppEvents.Unsubscribe("ui.kitchen.station.topping", OnStationOtherClicked);
            AppEvents.Unsubscribe("ui.kitchen.station.uhc", OnStationOtherClicked);

            AppEvents.Unsubscribe("ui.kitchen.buns.drop", OnBunDropped);
            AppEvents.Unsubscribe("ui.kitchen.machine.pull", OnBunPullClicked);
            AppEvents.Unsubscribe("ui.kitchen.toast.pull", OnToastPullClicked);
        }

        private void OnMenuToggleClicked(AppEventArg _)
        {
            if (_uiHandler == null)
                return;

            var shouldOpen = !_uiHandler.IsVisible("KitchenMenuPanel");
            _uiHandler.SetVisible("RecipesPanel", false);
            _uiHandler.SetVisible("KitchenMenuPanel", shouldOpen);
            _uiHandler.SetVisible("KitchenDimOverlay", shouldOpen);
        }

        private void OnMenuContinueClicked(AppEventArg _)
        {
            _uiHandler?.SetVisible("KitchenDimOverlay", false);
            _uiHandler?.SetVisible("KitchenMenuPanel", false);
            _uiHandler?.SetVisible("RecipesPanel", false);
        }

        private void OnMenuRecipesClicked(AppEventArg _)
        {
            _uiHandler?.SetVisible("KitchenDimOverlay", true);
            _uiHandler?.SetVisible("KitchenMenuPanel", false);
            _uiHandler?.SetVisible("RecipesPanel", true);
        }

        private static void OnBackToMainClicked(AppEventArg _)
        {
            SceneNavigator.LoadFirstAvailable("MainMenu", "SampleScene");
        }

        private void OnRecipesBackClicked(AppEventArg _)
        {
            _uiHandler?.SetVisible("KitchenDimOverlay", true);
            _uiHandler?.SetVisible("RecipesPanel", false);
            _uiHandler?.SetVisible("KitchenMenuPanel", true);
        }

        private void OnStationBunsClicked(AppEventArg _)
        {
            _uiHandler?.SetVisible("BunsStationPanel", true);
            _uiHandler?.SetVisible("OtherStationsPlaceholder", false);
            SetStationButtonStyles("buns");
        }

        private void OnStationOtherClicked(AppEventArg eventArg)
        {
            _uiHandler?.SetVisible("BunsStationPanel", false);
            _uiHandler?.SetVisible("OtherStationsPlaceholder", true);

            var selected = "other";
            if (eventArg != null && eventArg.NamedParameters.TryGetValue("eventId", out var rawEvent) && rawEvent != null)
            {
                var id = rawEvent.ToString();
                if (id.Contains("package"))
                    selected = "package";
                else if (id.Contains("topping"))
                    selected = "topping";
                else if (id.Contains("uhc"))
                    selected = "uhc";
            }

            SetStationButtonStyles(selected);
        }

        private void OnBunDropped(AppEventArg eventArg)
        {
            if (eventArg == null)
                return;

            if (!eventArg.NamedParameters.TryGetValue("zone", out var zoneRaw) || zoneRaw == null)
                return;

            var droppedBun = _selectedBunType;
            if (eventArg.NamedParameters.TryGetValue("bunType", out var bunTypeRaw) && bunTypeRaw != null && !string.IsNullOrWhiteSpace(bunTypeRaw.ToString()))
                droppedBun = bunTypeRaw.ToString();

            var zone = zoneRaw.ToString();
            if (zone == "press")
            {
                _pressBunType = droppedBun;
                _uiHandler?.SetText("BunActionStatus", $"{droppedBun} behelyezve a lehúzós gépbe.");
            }
            else if (zone == "toast")
            {
                _toastBunType = droppedBun;
                _uiHandler?.SetText("BunActionStatus", $"{droppedBun} behelyezve a toast gépbe.");
            }

            RefreshBunStatuses();
        }

        private void OnBunPullClicked(AppEventArg _)
        {
            if (string.IsNullOrWhiteSpace(_pressBunType))
            {
                _uiHandler?.SetText("BunActionStatus", "Előbb húzz zsemlét a lehúzós gépre.");
                return;
            }

            _uiHandler?.SetText("BunActionStatus", $"Lehúzás kész: {_pressBunType}");
            _pressBunType = string.Empty;
            RefreshBunStatuses();
        }

        private void OnToastPullClicked(AppEventArg _)
        {
            if (string.IsNullOrWhiteSpace(_toastBunType))
            {
                _uiHandler?.SetText("BunActionStatus", "Előbb húzz zsemlét a toast gépre.");
                return;
            }

            _uiHandler?.SetText("BunActionStatus", $"Toast kész: {_toastBunType}");
            _toastBunType = string.Empty;
            RefreshBunStatuses();
        }

        private void BuildBunPickerList()
        {
            var viewportGo = _uiHandler?.GetElement("BunListViewport");
            if (viewportGo == null)
                return;

            var viewportRt = viewportGo.GetComponent<RectTransform>();
            if (viewportRt == null)
                return;

            var viewportImage = viewportGo.GetComponent<Image>();
            if (viewportImage == null)
                viewportImage = viewportGo.AddComponent<Image>();

            var mask = viewportGo.GetComponent<Mask>();
            if (mask == null)
                mask = viewportGo.AddComponent<Mask>();

            mask.showMaskGraphic = true;

            for (var i = viewportRt.childCount - 1; i >= 0; i--)
            {
                var child = viewportRt.GetChild(i);
                if (child != null)
                    Destroy(child.gameObject);
            }

            var contentGo = new GameObject("BunListContent", typeof(RectTransform));
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.SetParent(viewportRt, false);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var scrollRect = viewportGo.GetComponent<ScrollRect>();
            if (scrollRect == null)
                scrollRect = viewportGo.AddComponent<ScrollRect>();

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 30f;

            var layout = contentGo.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
                layout = contentGo.AddComponent<VerticalLayoutGroup>();

            layout.spacing = 8f;
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            if (fitter == null)
                fitter = contentGo.AddComponent<ContentSizeFitter>();

            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            _bunTypeImages.Clear();
            _bunTypeLabels.Clear();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (var i = 0; i < BunTypes.Length; i++)
            {
                var bunType = BunTypes[i];

                var buttonGo = new GameObject($"BunType_{SanitizeName(bunType)}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                var buttonRt = buttonGo.GetComponent<RectTransform>();
                buttonRt.SetParent(contentRt, false);
                buttonRt.sizeDelta = new Vector2(0f, 50f);

                var layoutElement = buttonGo.GetComponent<LayoutElement>();
                layoutElement.preferredHeight = 50f;

                var image = buttonGo.GetComponent<Image>();
                image.color = new Color32(244, 176, 0, 255);

                var button = buttonGo.GetComponent<Button>();
                var capturedBun = bunType;
                button.onClick.AddListener(() => SelectBunType(capturedBun));

                var dragItem = buttonGo.GetComponent<KitchenDragItem>();
                if (dragItem == null)
                    dragItem = buttonGo.AddComponent<KitchenDragItem>();
                dragItem.SetBunType(bunType);

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                var labelRt = labelGo.GetComponent<RectTransform>();
                labelRt.SetParent(buttonRt, false);
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.offsetMin = new Vector2(10f, 0f);
                labelRt.offsetMax = new Vector2(-10f, 0f);

                var label = labelGo.GetComponent<Text>();
                label.font = font;
                label.fontSize = 22;
                label.alignment = TextAnchor.MiddleLeft;
                label.color = new Color32(46, 34, 8, 255);
                label.raycastTarget = false;

                _bunTypeImages[bunType] = image;
                _bunTypeLabels[bunType] = label;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            scrollRect.verticalNormalizedPosition = 1f;
            RefreshBunPickerStyles();
        }

        private void ConfigureBunDropZones()
        {
            ConfigureDropZone("BunDropZone", "press");
            ConfigureDropZone("ToastDropZone", "toast");
        }

        private void ConfigureDropZone(string elementId, string zoneId)
        {
            var dropGo = _uiHandler?.GetElement(elementId);
            if (dropGo == null)
                return;

            var zone = dropGo.GetComponent<KitchenDropZone>();
            if (zone == null)
                zone = dropGo.AddComponent<KitchenDropZone>();

            zone.ZoneId = zoneId;
        }

        private void SelectBunType(string bunType)
        {
            if (string.IsNullOrWhiteSpace(bunType))
                return;

            _selectedBunType = bunType;
            _uiHandler?.SetText("BunActionStatus", $"Kiválasztva: {bunType}. Húzd a gépre.");
            RefreshBunPickerStyles();
        }

        private void RefreshBunPickerStyles()
        {
            foreach (var pair in _bunTypeImages)
            {
                var isSelected = string.Equals(pair.Key, _selectedBunType, StringComparison.Ordinal);
                pair.Value.color = isSelected ? new Color32(216, 74, 58, 255) : new Color32(244, 176, 0, 255);
            }

            foreach (var pair in _bunTypeLabels)
            {
                var isSelected = string.Equals(pair.Key, _selectedBunType, StringComparison.Ordinal);
                pair.Value.text = isSelected ? $"[Kiválasztva] {pair.Key}" : pair.Key;
                pair.Value.color = isSelected ? new Color32(255, 248, 231, 255) : new Color32(46, 34, 8, 255);
            }
        }

        private void RefreshBunStatuses()
        {
            var pressState = string.IsNullOrWhiteSpace(_pressBunType)
                ? "Állapot: üres"
                : $"Állapot: bent ({_pressBunType})";

            var toastState = string.IsNullOrWhiteSpace(_toastBunType)
                ? "Állapot: üres"
                : $"Állapot: bent ({_toastBunType})";

            _uiHandler?.SetText("BunMachineState", pressState);
            _uiHandler?.SetText("ToastMachineState", toastState);
        }

        private void SetStationButtonStyles(string selectedStation)
        {
            SetStationButtonStyle("StationBuns", selectedStation == "buns");
            SetStationButtonStyle("StationPackage", selectedStation == "package");
            SetStationButtonStyle("StationTopping", selectedStation == "topping");
            SetStationButtonStyle("StationUhc", selectedStation == "uhc");
        }

        private void SetStationButtonStyle(string id, bool selected)
        {
            var go = _uiHandler?.GetElement(id);
            if (go == null)
                return;

            var image = go.GetComponent<Image>();
            if (image != null)
                image.color = selected ? new Color32(216, 74, 58, 255) : new Color32(244, 176, 0, 255);

            var label = go.GetComponentInChildren<Text>(true);
            if (label != null)
                label.color = selected ? new Color32(255, 248, 231, 255) : new Color32(46, 34, 8, 255);
        }

        private void UpdateOrderDisplay()
        {
            if (_uiHandler == null)
                return;

            var burgers = KitchenSessionState.Burgers;
            if (burgers == null || burgers.Count == 0)
            {
                _uiHandler.SetText("OrderDisplayBody", "1) Sajtos McRoyal\n2) Chickenburger");
                return;
            }

            var sb = new StringBuilder();
            for (var i = 0; i < burgers.Count; i++)
            {
                sb.Append(i + 1);
                sb.Append(") ");
                sb.Append(burgers[i]);
                if (i < burgers.Count - 1)
                    sb.Append("\n");
            }

            _uiHandler.SetText("OrderDisplayBody", sb.ToString());
        }

        private void BuildRecipesText()
        {
            if (_uiHandler == null)
                return;

            var catalogAsset = Resources.Load<TextAsset>(BurgerCatalogResource);
            if (catalogAsset == null)
            {
                PopulateRecipesScroll("A burger adatforrás nem található.");
                return;
            }

            var selectedBurgers = KitchenSessionState.Burgers;
            if (selectedBurgers == null || selectedBurgers.Count == 0)
            {
                PopulateRecipesScroll("Nincs kiválasztott burger.");
                return;
            }

            var text = BuildRecipeListText(catalogAsset.text, selectedBurgers);
            PopulateRecipesScroll(text);
        }

        private void PopulateRecipesScroll(string fullText)
        {
            var viewportGo = _uiHandler?.GetElement("RecipesScrollViewport");
            if (viewportGo == null)
                return;

            var viewportRt = viewportGo.GetComponent<RectTransform>();
            if (viewportRt == null)
                return;

            var image = viewportGo.GetComponent<Image>();
            if (image == null)
                image = viewportGo.AddComponent<Image>();

            image.color = new Color(0f, 0f, 0f, 0f);

            var mask = viewportGo.GetComponent<Mask>();
            if (mask == null)
                mask = viewportGo.AddComponent<Mask>();

            mask.showMaskGraphic = false;

            for (var i = viewportRt.childCount - 1; i >= 0; i--)
            {
                var child = viewportRt.GetChild(i);
                if (child != null)
                    Destroy(child.gameObject);
            }

            var contentGo = new GameObject("RecipesScrollContent", typeof(RectTransform));
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.SetParent(viewportRt, false);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            var scrollRect = viewportGo.GetComponent<ScrollRect>();
            if (scrollRect == null)
                scrollRect = viewportGo.AddComponent<ScrollRect>();

            scrollRect.viewport = viewportRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 28f;

            var textGo = new GameObject("RecipesBody", typeof(RectTransform), typeof(Text), typeof(ContentSizeFitter));
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(contentRt, false);
            textRt.anchorMin = new Vector2(0f, 1f);
            textRt.anchorMax = new Vector2(1f, 1f);
            textRt.pivot = new Vector2(0.5f, 1f);
            textRt.anchoredPosition = Vector2.zero;
            textRt.sizeDelta = new Vector2(0f, 0f);

            var text = textGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 26;
            text.alignment = TextAnchor.UpperLeft;
            text.color = new Color32(226, 232, 240, 255);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = fullText ?? string.Empty;

            var fitter = textGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            scrollRect.verticalNormalizedPosition = 1f;
        }

        private static string BuildRecipeListText(string json, IReadOnlyList<string> selectedBurgers)
        {
            var sb = new StringBuilder();
            var printedAny = false;

            for (var i = 0; i < selectedBurgers.Count; i++)
            {
                var burgerName = selectedBurgers[i];
                if (string.IsNullOrWhiteSpace(burgerName))
                    continue;

                var escapedName = Regex.Escape(burgerName);
                var pattern = "\\\"name\\\"\\s*:\\s*\\\"" + escapedName + "\\\"[\\s\\S]*?\\\"recipe\\\"\\s*:\\s*\\[(?<recipe>[\\s\\S]*?)\\]";
                var match = Regex.Match(json, pattern, RegexOptions.Singleline);
                if (!match.Success)
                    continue;

                printedAny = true;
                sb.Append(burgerName);
                sb.Append(':');
                sb.Append('\n');

                var recipeBlock = match.Groups["recipe"].Value;
                var ingredientMatches = Regex.Matches(recipeBlock, "\\\"([^\\\"]+)\\\"");
                for (var ingredientIndex = 0; ingredientIndex < ingredientMatches.Count; ingredientIndex++)
                {
                    var ingredient = ingredientMatches[ingredientIndex].Groups[1].Value;
                    sb.Append("- ");
                    sb.Append(ingredient);
                    sb.Append('\n');
                }

                sb.Append('\n');
            }

            if (!printedAny)
                return "A kiválasztott burgerekhez nem található recept a burger.json fájlban.";

            return sb.ToString().TrimEnd();
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "Item";

            var chars = new List<char>(raw.Length);
            for (var i = 0; i < raw.Length; i++)
            {
                var ch = raw[i];
                if (char.IsLetterOrDigit(ch))
                    chars.Add(ch);
            }

            return chars.Count == 0 ? "Item" : new string(chars.ToArray());
        }
    }
}
