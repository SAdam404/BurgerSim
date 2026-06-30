using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BurgerSim.Core.Events;
using BurgerSim.Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BurgerSim.Game.UI.Xml
{
    public sealed class MainMenuXmlController : MonoBehaviour, IXmlUiController
    {
        private const string MainMenuResource = "UI/main_menu";
        private const string RoleSelectResource = "UI/role_select";
        private const string KitchenSetupResource = "UI/kitchen_setup";
        private const string BurgerSelectResource = "UI/burger_select";
        private const string BurgerCatalogResource = "Data/burger";

        private UIHandler _uiHandler;
        private readonly List<string> _availableBurgerNames = new List<string>();
        private readonly HashSet<string> _selectedBurgerNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Text> _burgerLabels = new Dictionary<string, Text>(StringComparer.Ordinal);
        private string _selectedDifficulty = "normal";

        public void Initialize(UIHandler uiHandler, string _)
        {
            _uiHandler = uiHandler;
            _uiHandler.SetVisible("SettingsPanel", false);

            AppEvents.Subscribe("ui.main.start", OnStartClicked);
            AppEvents.Subscribe("ui.main.settings.toggle", OnSettingsToggleClicked);
            AppEvents.Subscribe("ui.main.quit", OnQuitClicked);

            AppEvents.Subscribe("ui.role.konyha", OnRoleSelected);
            AppEvents.Subscribe("ui.role.back", OnRoleBackClicked);

            AppEvents.Subscribe("ui.setup.start", OnKitchenSetupStartClicked);
            AppEvents.Subscribe("ui.setup.back", OnKitchenSetupBackClicked);
            AppEvents.Subscribe("ui.setup.burgerpicker.open", OnBurgerPickerOpenClicked);
            AppEvents.Subscribe("ui.setup.diff.easy", OnDifficultyEasyClicked);
            AppEvents.Subscribe("ui.setup.diff.normal", OnDifficultyNormalClicked);
            AppEvents.Subscribe("ui.setup.diff.hard", OnDifficultyHardClicked);

            AppEvents.Subscribe("ui.burgerselect.back", OnBurgerSelectBackClicked);
        }

        public void Teardown()
        {
            AppEvents.Unsubscribe("ui.main.start", OnStartClicked);
            AppEvents.Unsubscribe("ui.main.settings.toggle", OnSettingsToggleClicked);
            AppEvents.Unsubscribe("ui.main.quit", OnQuitClicked);

            AppEvents.Unsubscribe("ui.role.konyha", OnRoleSelected);
            AppEvents.Unsubscribe("ui.role.back", OnRoleBackClicked);

            AppEvents.Unsubscribe("ui.setup.start", OnKitchenSetupStartClicked);
            AppEvents.Unsubscribe("ui.setup.back", OnKitchenSetupBackClicked);
            AppEvents.Unsubscribe("ui.setup.burgerpicker.open", OnBurgerPickerOpenClicked);
            AppEvents.Unsubscribe("ui.setup.diff.easy", OnDifficultyEasyClicked);
            AppEvents.Unsubscribe("ui.setup.diff.normal", OnDifficultyNormalClicked);
            AppEvents.Unsubscribe("ui.setup.diff.hard", OnDifficultyHardClicked);

            AppEvents.Unsubscribe("ui.burgerselect.back", OnBurgerSelectBackClicked);
        }

        private void OnStartClicked(AppEventArg _)
        {
            ShowUiResource(RoleSelectResource);
        }

        private void OnRoleSelected(AppEventArg _)
        {
            ShowKitchenSetupMenu();
        }

        private void OnRoleBackClicked(AppEventArg _)
        {
            ShowUiResource(MainMenuResource);
        }

        private void OnSettingsToggleClicked(AppEventArg _)
        {
            _uiHandler?.ToggleVisible("SettingsPanel");
        }

        private static void OnQuitClicked(AppEventArg _)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnKitchenSetupStartClicked(AppEventArg _)
        {
            Debug.Log($"[BurgerSim.UI] Kitchen setup start. Difficulty: {_selectedDifficulty}. Burgers: {string.Join(", ", _selectedBurgerNames)}");
            KitchenSessionState.SetSelection(_selectedBurgerNames, _selectedDifficulty);
            SceneNavigator.LoadFirstAvailable("Kitchen", "KitchenGameplay", "SampleScene");
        }

        private void OnKitchenSetupBackClicked(AppEventArg _)
        {
            ShowUiResource(RoleSelectResource);
        }

        private void OnBurgerPickerOpenClicked(AppEventArg _)
        {
            ShowBurgerSelectionMenu();
        }

        private void OnBurgerSelectBackClicked(AppEventArg _)
        {
            ShowKitchenSetupMenu();
        }

        private void OnDifficultyEasyClicked(AppEventArg _)
        {
            _selectedDifficulty = "easy";
            UpdateDifficultyButtons();
        }

        private void OnDifficultyNormalClicked(AppEventArg _)
        {
            _selectedDifficulty = "normal";
            UpdateDifficultyButtons();
        }

        private void OnDifficultyHardClicked(AppEventArg _)
        {
            _selectedDifficulty = "hard";
            UpdateDifficultyButtons();
        }

        private void ShowKitchenSetupMenu()
        {
            if (!ShowUiResource(KitchenSetupResource))
                return;

            LoadBurgerCatalogIfNeeded();
            UpdateDifficultyButtons();
        }

        private void ShowBurgerSelectionMenu()
        {
            if (!ShowUiResource(BurgerSelectResource))
                return;

            LoadBurgerCatalogIfNeeded();
            BuildBurgerButtons();
        }

        private bool ShowUiResource(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogWarning($"[BurgerSim.UI] Missing XML TextAsset in Resources/{resourcePath}");
                return false;
            }

            _uiHandler.ChangeHtml(asset, true);
            return true;
        }

        private void LoadBurgerCatalogIfNeeded()
        {
            if (_availableBurgerNames.Count > 0)
                return;

            var catalogAsset = Resources.Load<TextAsset>(BurgerCatalogResource);
            if (catalogAsset == null)
            {
                Debug.LogWarning($"[BurgerSim.UI] Missing burger catalog in Resources/{BurgerCatalogResource}.json");
                _availableBurgerNames.Add("Sajtos McRoyal");
                _availableBurgerNames.Add("Sajtburger");
                _availableBurgerNames.Add("Chickenburger");
            }
            else
            {
                var matches = Regex.Matches(catalogAsset.text, "\\\"name\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"");
                foreach (Match match in matches)
                {
                    if (!match.Success || match.Groups.Count < 2)
                        continue;

                    var burgerName = match.Groups[1].Value.Trim();
                    if (string.IsNullOrWhiteSpace(burgerName))
                        continue;

                    if (_availableBurgerNames.Contains(burgerName))
                        continue;

                    _availableBurgerNames.Add(burgerName);
                }
            }

            if (_selectedBurgerNames.Count == 0)
            {
                foreach (var burgerName in _availableBurgerNames)
                    _selectedBurgerNames.Add(burgerName);
            }
        }

        private void BuildBurgerButtons()
        {
            var viewportGo = _uiHandler.GetElement("BurgerScrollViewport");
            if (viewportGo == null)
                return;

            var viewportRt = viewportGo.GetComponent<RectTransform>();
            if (viewportRt == null)
                return;

            var image = viewportGo.GetComponent<Image>();
            if (image == null)
                image = viewportGo.AddComponent<Image>();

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

            var contentGo = new GameObject("BurgerScrollContent", typeof(RectTransform));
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

            var contentLayout = contentGo.GetComponent<VerticalLayoutGroup>();
            if (contentLayout == null)
                contentLayout = contentGo.AddComponent<VerticalLayoutGroup>();

            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(10, 10, 10, 10);
            contentLayout.childControlHeight = true;
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandHeight = false;

            var contentFitter = contentGo.GetComponent<ContentSizeFitter>();
            if (contentFitter == null)
                contentFitter = contentGo.AddComponent<ContentSizeFitter>();

            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            _burgerLabels.Clear();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var burgerName in _availableBurgerNames)
            {
                var buttonGo = new GameObject($"BurgerToggle_{SanitizeId(burgerName)}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                var rt = buttonGo.GetComponent<RectTransform>();
                rt.SetParent(contentRt, false);
                rt.sizeDelta = new Vector2(0f, 48f);

                var layoutElement = buttonGo.GetComponent<LayoutElement>();
                layoutElement.preferredHeight = 48f;

                var buttonImage = buttonGo.GetComponent<Image>();
                buttonImage.color = new Color32(244, 176, 0, 255);

                var button = buttonGo.GetComponent<Button>();
                var capturedBurgerName = burgerName;
                button.onClick.AddListener(() => ToggleBurgerSelection(capturedBurgerName));

                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                var labelRt = labelGo.GetComponent<RectTransform>();
                labelRt.SetParent(rt, false);
                labelRt.anchorMin = Vector2.zero;
                labelRt.anchorMax = Vector2.one;
                labelRt.offsetMin = new Vector2(10f, 0f);
                labelRt.offsetMax = new Vector2(-10f, 0f);

                var text = labelGo.GetComponent<Text>();
                text.font = font;
                text.fontSize = 20;
                text.alignment = TextAnchor.MiddleLeft;
                text.color = new Color32(74, 42, 7, 255);
                text.raycastTarget = false;

                _burgerLabels[capturedBurgerName] = text;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            scrollRect.verticalNormalizedPosition = 1f;

            RefreshBurgerButtonLabels();
        }

        private void ToggleBurgerSelection(string burgerName)
        {
            if (string.IsNullOrWhiteSpace(burgerName))
                return;

            if (_selectedBurgerNames.Contains(burgerName))
            {
                // Always keep at least one burger selected.
                if (_selectedBurgerNames.Count <= 1)
                    return;

                _selectedBurgerNames.Remove(burgerName);
            }
            else
            {
                _selectedBurgerNames.Add(burgerName);
            }

            RefreshBurgerButtonLabels();
        }

        private void RefreshBurgerButtonLabels()
        {
            foreach (var kvp in _burgerLabels)
            {
                var selected = _selectedBurgerNames.Contains(kvp.Key);
                var prefix = selected ? "[x]" : "[ ]";
                kvp.Value.text = $"{prefix} {kvp.Key}";
            }
        }

        private void UpdateDifficultyButtons()
        {
            SetDifficultyButtonStyle("DiffEasyButton", _selectedDifficulty == "easy");
            SetDifficultyButtonStyle("DiffNormalButton", _selectedDifficulty == "normal");
            SetDifficultyButtonStyle("DiffHardButton", _selectedDifficulty == "hard");
        }

        private void SetDifficultyButtonStyle(string id, bool selected)
        {
            var buttonGo = _uiHandler?.GetElement(id);
            if (buttonGo == null)
                return;

            var buttonImage = buttonGo.GetComponent<Image>();
            if (buttonImage != null)
                buttonImage.color = selected ? new Color32(244, 176, 0, 255) : new Color32(184, 176, 163, 255);

            var label = buttonGo.GetComponentInChildren<Text>(true);
            if (label != null)
                label.color = selected ? new Color32(74, 42, 7, 255) : new Color32(60, 54, 47, 255);
        }

        private static string SanitizeId(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return "Item";

            var chars = raw.Where(char.IsLetterOrDigit).ToArray();
            return chars.Length == 0 ? "Item" : new string(chars);
        }
    }
}
