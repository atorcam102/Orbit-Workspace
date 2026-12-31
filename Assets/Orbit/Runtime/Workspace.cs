using System;
using System.IO;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    public sealed class Workspace : MonoBehaviour
    {
        [SerializeField] private string ollamaModel = "qwen2.5-coder:3b";
        [SerializeField] private bool developerMode = false;
        private RoutineView routines;
        private WorkspaceSession session;
        private QuickBoard board;
        private VisualElement desktop;
        private SpatialPanel[] routinePanels;
        private bool inRoutines;
        private Camera view;
        private PanelSettings world, overlay;
        private StyleSheet style;
        private Material sky;
        private SpatialPanel[] panels;
        private AssistantView assistant;
        private float aspect;

        private void Start()
        {
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            view = PicoHandInput.TakeCamera();
#else
            view = new GameObject("Desktop camera") { tag = "MainCamera" }.AddComponent<Camera>();
#endif
            view.transform.SetParent(transform, false);
            view.transform.localPosition = Vector3.up * 1.5f;
            view.nearClipPlane = 0.05f;
            view.clearFlags = CameraClearFlags.Skybox;
            sky = new Material(Resources.Load<Shader>("Twilight"));
            RenderSettings.skybox = sky;
            FitView();

            var input = gameObject.AddComponent<PanelInputConfiguration>();
            input.processWorldSpaceInput = true;
            input.defaultEventCameraIsMainCamera = true;
            input.interactionLayers = Physics.DefaultRaycastLayers;

            style = Resources.Load<StyleSheet>("Orbit");
            var theme = Resources.Load<ThemeStyleSheet>("OrbitTheme");
            // The serialized settings keep the world-space UI shaders and text data in players.
            world = Instantiate(Resources.Load<PanelSettings>("OrbitSpatial"));

            if (developerMode) CreateDeveloperTools();
            else
            {
                routinePanels = new[]
                {
                    new SpatialPanel(transform, world, style, "Timer A", "A", "ORBIT", -1, "Daily"),
                    new SpatialPanel(transform, world, style, "Orbit", "O", "DAILY", 0, "Daily"),
                    new SpatialPanel(transform, world, style, "Timer B", "B", "ORBIT", 1, "Daily")
                };
                session = new WorkspaceSession(view, sky, world);
                routines = new RoutineView(routinePanels, session, ResetLayout, () => SwitchView(false));
                board = new QuickBoard(transform, world, style, session, () => SwitchView(true));
                SwitchView(false);
            }
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            gameObject.AddComponent<PicoHandInput>().Initialize(view, panels, ResetLayout);
#else
#if ENABLE_INPUT_SYSTEM
            // Use one explicit desktop event system for the dock and all 3D surfaces.
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                gameObject.AddComponent<UnityEngine.EventSystems.EventSystem>();
                gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
#endif
            CreateDock(theme);
#endif
        }

        private void SwitchView(bool showRoutines)
        {
            inRoutines = showRoutines;
            panels = showRoutines ? routinePanels : board.Panels;
            routines.SetActive(showRoutines);
            board.SetActive(!showRoutines);
            UpdateDock();
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            GetComponent<PicoHandInput>()?.Initialize(view, panels, ResetLayout);
#endif
        }

        private void UpdateDock()
        {
            if (desktop == null) return;
            if (inRoutines) routines.BuildDock(desktop, Focus);
            else board.BuildDock(desktop);
        }

        private void CreateDeveloperTools()
        {
            panels = new[]
            {
                new SpatialPanel(transform, world, style, "Terminal", ">_", "SIMULATED", -1),
                new SpatialPanel(transform, world, style, CodeBuffer.FileName, "C#", "EDITOR", 0),
                new SpatialPanel(transform, world, style, "Orbit", "AI", "ASSISTANT", 1)
            };

            CodeBuffer file;
            bool canSave = true;
            try { file = new CodeBuffer(Application.persistentDataPath); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is InvalidDataException)
            {
                Debug.LogWarning(ex.Message);
                file = new CodeBuffer();
                canSave = false;
            }
            DeveloperTools.Terminal(panels[0].Body, file);
            DeveloperTools.Editor(panels[1].Body, file, canSave);
            assistant = new AssistantView(panels[2].Body, file, ollamaModel);
        }

        private void CreateDock(ThemeStyleSheet theme)
        {
            overlay = ScriptableObject.CreateInstance<PanelSettings>();
            overlay.themeStyleSheet = theme;
            overlay.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            overlay.referenceResolution = new Vector2Int(1600, 900);
            overlay.match = developerMode ? .5f : 1f;
            var go = new GameObject("Desktop controls");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = overlay;
            go.SetActive(true);
            var hud = doc.rootVisualElement;
            hud.styleSheets.Add(style);
            hud.AddToClassList("hud");
            hud.pickingMode = PickingMode.Ignore;
            if (!developerMode)
            {
                hud.styleSheets.Add(Resources.Load<StyleSheet>("Daily"));
                hud.styleSheets.Add(Resources.Load<StyleSheet>("Board"));
                desktop = hud;
                UpdateDock();
                return;
            }
            Ui.Label(hud, "O R B I T   /   WORKSPACE", "brand");
            var dock = Ui.Box(hud, "dock");
            Ui.Button(dock, "Terminal", () => Focus(0));
            Ui.Button(dock, "Editor", () => Focus(1));
            Ui.Button(dock, "Assistant", () => Focus(2));
            Ui.Button(dock, "Reset layout", ResetLayout).AddToClassList("reset");
            Ui.Label(hud, "Drag a title bar to move   •   Scroll for depth   •   Click a tool twice to return", "hint");
        }

        private void Focus(int index)
        {
            bool focus = !panels[index].IsFocused;
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].SetFocused(focus && i == index);
                if (!developerMode) panels[i].SetVisible(!focus || i == index);
            }
            routines?.LayoutChanged();
        }

        private void ResetLayout()
        {
            if (!developerMode && !inRoutines)
            {
                board.Gather();
                return;
            }
            foreach (var panel in panels)
            {
                panel.SetVisible(true);
                panel.Reset(session?.Room != null ? view.transform : null);
            }
            routines?.LayoutChanged();
            PlayerPrefs.Save();
        }

        private void Update()
        {
            if (!view.stereoEnabled && !Mathf.Approximately(view.aspect, aspect)) FitView();
            routines?.Tick(inRoutines);
            board?.Tick(!inRoutines);
        }

        private void FitView()
        {
            aspect = view.aspect;
            float halfHeight = developerMode ? Mathf.Max(.5f, .85f / Mathf.Max(aspect, .1f))
                : Mathf.Max(.448f, .815f / Mathf.Max(aspect, .1f));
            view.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(halfHeight);
            board?.FitDesktop();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                board?.InterruptAudio();
                PlayerPrefs.Save();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) board?.InterruptAudio();
        }

        private void OnDestroy()
        {
            PlayerPrefs.Save();
            assistant?.Dispose();
            board?.Dispose();
            routines?.Dispose();
            session?.Dispose();
            if (RenderSettings.skybox == sky) RenderSettings.skybox = null;
            Destroy(sky);
            Destroy(world);
            Destroy(overlay);
        }
    }
}
