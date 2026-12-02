// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow : EditorWindow
    {
        private const string WindowTitle = "Swarm Control Center · Lite Edition";
        [SerializeField] private SwarmSystem controller;
        [SerializeField] private int activeTab;
        [SerializeField] private bool lightTheme;
        private const string ThemeKey = "SkulmovskiStudio.Swarm.ControlCenter.LightTheme";
        private const string HintsKey = "SkulmovskiStudio.Swarm.ControlCenter.ShowBehaviourHints";
        private bool _showHints;
        private const int FullVersionCategory = 7;
        private Button _hintsButton, _restartButton, _findButton;
        private Label _hintsButtonLabel, _footerLabel;
        private SerializedObject _settings;
        private VisualElement _root, _content;
        private ScrollView _scroll;
        private ObjectField _targetField;
        private Button[] _tabs;
        private string _uiPath;
        private StyleSheet _activeTheme;
        private IVisualElementScheduledItem _updater;
        private readonly List<Action> _refresh = new();
        public readonly List<Action> ClosePopups = new();

        private static readonly string[] Categories =
        {
            "Overview",
            "Setup",
            "Behaviour",
            "Space",
            "Environment",
            "Population",
            "Visuals",
            "Full Version"
        };

        private static readonly string[] CategoryDescriptions =
        {
            "Swarm Summary",
            "VFX & Mesh",
            "Motion & Presets",
            "Habitat & Boundaries",
            "World & Obstacles",
            "Count, Speed & Lifetime",
            "Appearance & Animation",
            "Explore More Possibilities"
        };

        [MenuItem(
            SwarmPaths.ControlCenterMenu,
            false, 100)]
        public static void Open() => Open(null);

        public static void Open(SwarmSystem selectedController)
        {
            var window = GetWindow<SwarmControlCenterWindow>(false, WindowTitle, true);

            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = new Vector2(600, 480);

            if (!window.docked)
            {
                var main = EditorGUIUtility.GetMainWindowPosition();

                window.position = new Rect(main.center.x - 300, main.center.y - 400, 600, 800);
            }

            window.Show();

            if (selectedController != null)
            {
                window.controller = selectedController;

                if (window._targetField != null)
                    window.SetController(selectedController);
            }

            window.Focus();
        }

        public void CreateGUI()
        {
            InitializeControlCenter();
            BuildStudioBar();
            BuildWindowHeader();
            BuildControllerSelector();
            BuildWorkspace();
            BuildWindowFooter();
            ApplyTheme();
            SelectInitialController();
            _updater = rootVisualElement.schedule.Execute(UpdateStatus).Every(250);
        }

        private void AddStyle(string path)
        {
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);

            if (sheet)
                _root.styleSheets.Add(sheet);
            else
                Debug.LogError("Swarm window stylesheet missing: " + path);
        }

        private void ApplyTheme()
        {
            if (_activeTheme)
                _root.styleSheets.Remove(_activeTheme);

            _activeTheme =
                AssetDatabase.LoadAssetAtPath<StyleSheet>(_uiPath + SwarmPaths.ThemesFolder +
                                                          (lightTheme ? SwarmPaths.LightTheme : SwarmPaths.DarkTheme));

            if (_activeTheme)
                _root.styleSheets.Add(_activeTheme);

            _root.EnableInClassList("swarm-light", lightTheme);
            _root.Q("theme-icon-light")?.EnableInClassList("theme-toggle-icon--active", lightTheme);
            _root.Q("theme-icon-dark")?.EnableInClassList("theme-toggle-icon--active", !lightTheme);
            _root.Query<SwarmCategoryIcon>().ForEach(icon => icon.MarkDirtyRepaint());
        }

        private void Navigate(int category)
        {
            activeTab = category;
            BuildContent();
        }

        private void FrameController()
        {
            if (!controller)
                return;

            Selection.activeGameObject = controller.gameObject;
            EditorGUIUtility.PingObject(controller.gameObject);
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        private void SetController(SwarmSystem value)
        {
            ClearContent();
            _settings?.Dispose();
            _settings = null;
            controller = value;
            _targetField.SetValueWithoutNotify(value);

            if (value)
                _settings = new SerializedObject(value);

            BuildContent();
        }

        private void BuildContent()
        {
            ClearContent();
            _scroll.scrollOffset = Vector2.zero;

            for (var i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].EnableInClassList("swarm-ui-action-button--primary", i == activeTab);
                _tabs[i].Q<SwarmCategoryIcon>()?.MarkDirtyRepaint();
            }

            _targetField.EnableInClassList("swarm-controller-required",
                !controller && activeTab != FullVersionCategory);

            if (activeTab == FullVersionCategory)
            {
                BuildFullVersion();
            }
            else if (!controller)
            {
                var notice = Element(_content, "swarm-controller-notice");

                Text(notice, "Select a Swarm Controller", "swarm-controller-notice-title");
                Text(notice, "Drag a GameObject with a Swarm System component" +
                             " from the Hierarchy into the Controller field above," +
                             " or use the circle button in that field to choose" +
                             " one.", "swarm-controller-notice-description");
                Text(notice, "The swarm settings will appear here once a " +
                             "controller is assigned.", "swarm-controller-notice-description");
            }
            else
            {
                _settings.UpdateIfRequiredOrScript();

                switch (activeTab)
                {
                    case 0:
                        BuildOverview();
                        break;
                    case 1:
                        BuildSetup();
                        break;
                    case 2:
                        BuildPreset();
                        BuildMovement();
                        break;
                    case 3:
                        BuildSpatial();
                        BuildGuides();
                        break;
                    case 4:
                        BuildWorld();
                        break;
                    case 5:
                        BuildPopulation();
                        break;
                    case 6:
                        BuildVisualSettings();
                        break;
                }
            }

            UpdateStatus();
        }

        private void ClearContent()
        {
            CloseDropdowns();
            ClosePopups.Clear();
            _refresh.Clear();

            if (_content == null)
                return;

            _content.Unbind();
            _content.Clear();
        }

        private void CloseDropdowns()
        {
            foreach (var close in ClosePopups)
                close();
        }

        private void UpdateStatus()
        {
            if (_footerLabel == null)
                return;

            if (!controller)
            {
                if (_settings != null)
                {
                    SetController(null);
                    return;
                }

                _footerLabel.text = "Select a Swarm controller to begin.";
            }
            else if (_settings != null)
            {
                _settings.UpdateIfRequiredOrScript();
                _footerLabel.text = controller.name + "  ·  " + controller.AliveBoidCount +
                                    " / " + controller.SpawnCapacity + " alive";

                foreach (var action in _refresh)
                    action();
            }

            _restartButton.SetEnabled(CanRestartSwarm());
            _findButton.SetEnabled(CanFindControllerInScene());
        }

        private void Release()
        {
            _updater?.Pause();
            ClearContent();
            _settings?.Dispose();
            _settings = null;
        }

        private void OnDisable() => Release();

        private bool IsControllerInactive() => !controller || !controller.isActiveAndEnabled;

        private bool CanRestartSwarm() =>
            controller && controller.isActiveAndEnabled && !EditorUtility.IsPersistent(controller);

        private bool CanFindControllerInScene() => controller && !EditorUtility.IsPersistent(controller);

        private void InitializeControlCenter()
        {
            titleContent = new GUIContent(WindowTitle);
            Release();
            minSize = new Vector2(600, 480);
            rootVisualElement.Clear();
            _root = Element(rootVisualElement, "root", "swarm-root");
            var directory = Path.GetDirectoryName(AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this)))
                ?.Replace('\\', '/');

            _uiPath = directory + "/";
            AddStyle(_uiPath + SwarmPaths.CommonStyle);
            AddStyle(_uiPath + SwarmPaths.ControlCenterStyle);
            lightTheme = EditorPrefs.GetBool(ThemeKey, lightTheme);
            _showHints = EditorPrefs.GetBool(HintsKey, true);
            ApplyTheme();
        }

        private void BuildStudioBar()
        {
            var brand = Element(_root, "studio-bar");

            Icon(brand, "studio-logo", SwarmPaths.StudioLogo);
            Text(brand, "Skulmovski Studio", "studio-name");
            Element(brand, "spacer");
            var theme = Element(brand, "theme-toggle");

            theme.tooltip = "Switch light / dark theme";
            Icon(theme, "theme-toggle-icon", SwarmPaths.LightThemeIcon).name = "theme-icon-light";
            Icon(theme, "theme-toggle-icon", SwarmPaths.DarkThemeIcon).name = "theme-icon-dark";
            theme.RegisterCallback<ClickEvent>(_ => ToggleTheme());
        }

        private void BuildWindowHeader()
        {
            var header = Element(_root, "header");
            var heading = Element(header, "header-text");

            Text(heading, WindowTitle, "title");
            Text(heading, "Navigation, behaviour & visual setup", "subtitle");
            _restartButton = new Button(RestartSwarm)
            {
                text = "Restart Swarm",
                tooltip =
                    "Restart the simulation and VFX using the current settings. Spawning begins again from the first batch."
            };
            _restartButton.AddToClassList("swarm-ui-primary-button");
            header.Add(_restartButton);
        }

        private void BuildControllerSelector()
        {
            var targetBar = Element(_root, "swarm-target-bar");
            var targetRow = Element(targetBar, "swarm-field-row");

            Text(targetRow, "Controller", "swarm-field-label");
            _targetField = new ObjectField
            {
                objectType = typeof(SwarmSystem),
                allowSceneObjects = true
            };
            _targetField.RegisterCallback<TooltipEvent>(evt => evt.StopImmediatePropagation(), TrickleDown.TrickleDown);
            _targetField.AddToClassList("swarm-input");
            _targetField.SetValueWithoutNotify(controller);
            _targetField.RegisterValueChangedCallback(evt => SetController(evt.newValue as SwarmSystem));
            targetRow.Add(_targetField);
            _findButton = new Button(FrameController)
            {
                text = "Find in Scene"
            };
            _findButton.AddToClassList("swarm-ui-action-button");
            _findButton.AddToClassList("swarm-find-button");
            targetRow.Add(_findButton);
        }

        private void BuildWorkspace()
        {
            var workspace = Element(_root, "swarm-workspace");
            var navigation = Element(workspace, "swarm-navigation");

            BuildCategoryNavigation(navigation);

            BuildContentArea(workspace);
        }

        private void BuildWindowFooter()
        {
            var footer = Element(_root, "footer");

            Text(
                footer,
                "This editor window was tested on Unity 6000.0.77f1." +
                " Its interface may behave differently in other" +
                " Unity versions.",
                "footer-disclaimer"
            );
            var footerRow = Element(footer, "footer-buttons-row");

            _footerLabel = Text(footerRow, "Select a Swarm controller to begin.",
                "swarm-ui-summary-text");
            Element(footerRow, "spacer");
            BuildHintsButton(footerRow);
            UpdateHintsButton();
            var close = new Button(Close)
            {
                text = "Close"
            };

            close.AddToClassList("footer-button");
            footerRow.Add(close);
        }

        private void SelectInitialController()
        {
            SetController(controller);

            if (!controller && Selection.activeGameObject)
            {
                var selected = Selection.activeGameObject.GetComponent<SwarmSystem>();

                if (selected)
                    SetController(selected);
            }
        }

        private void BuildCategoryNavigation(VisualElement navigation)
        {
            var categories = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden
            };

            categories.AddToClassList("swarm-category-list");
            navigation.Add(categories);
            _tabs = new Button[Categories.Length];
            activeTab = Mathf.Clamp(activeTab, 0, Categories.Length - 1);

            for (var i = 0; i < Categories.Length; i++)
            {
                var index = i;

                _tabs[i] = new Button(() => Navigate(index));
                _tabs[i].AddToClassList("swarm-ui-action-button");
                _tabs[i].AddToClassList("swarm-category-button");
                var categoryHeading = Element(_tabs[i], "swarm-category-heading");

                categoryHeading.pickingMode = PickingMode.Ignore;
                categoryHeading.Add(new SwarmCategoryIcon(i));
                Text(categoryHeading, Categories[i], "swarm-category-title").pickingMode =
                    PickingMode.Ignore;
                Text(_tabs[i], CategoryDescriptions[i], "swarm-category-description")
                    .pickingMode = PickingMode.Ignore;
                categories.Add(_tabs[i]);
            }
        }

        private void BuildContentArea(VisualElement workspace)
        {
            _scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden
            };
            _scroll.AddToClassList("swarm-scroll");
            _scroll.verticalScroller.valueChanged += _ => CloseDropdowns();
            workspace.Add(_scroll);
            _content = Element(_scroll, "swarm-ui-tool-body", "swarm-body");
        }

        private void ToggleTheme()
        {
            lightTheme = !lightTheme;
            EditorPrefs.SetBool(ThemeKey, lightTheme);
            ApplyTheme();
        }

        private void RestartSwarm()
        {
            if (IsControllerInactive())
                return;

            if (controller.IsPlaying)
                controller.Reinitialize();
            else
                controller.Play();
        }
    }
}
#endif
