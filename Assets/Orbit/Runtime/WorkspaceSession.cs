using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // One session owns the camera environment, local preferences and room tracking.
    // Switching between cards and routines must not restart any of these services.
    internal sealed class WorkspaceSession : IDisposable
    {
        private const string Key = "Orbit.Routines.v2";
        private const string OldKey = "Orbit.Routines.v1";
        private readonly PanelSettings spatial;
        private TimerNotice notice;
        public RoutineState State { get; }
        public OrbitEnvironment Environment { get; }
        public IRoomTracking Room { get; }
        public Camera Camera { get; }
        internal PanelSettings Spatial => spatial;
        public string T(string en, string es) => State.spanish ? es : en;

        public WorkspaceSession(Camera camera, Material sky, PanelSettings spatial)
        {
            Camera = camera;
            this.spatial = spatial;
            State = Restore();
            Environment = new OrbitEnvironment(camera, sky);
            Environment.SetSky(State.environment);
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            Room = new PicoRoomTracking(camera);
#endif
        }

        private static RoutineState Restore()
        {
            if (LocalSnapshot.Exists(Key))
                return LocalSnapshot.Read<RoutineState>(Key, value => value.Valid) ?? NewState();
            string data = PlayerPrefs.GetString(OldKey, "");
            if (data.Length > 0)
            {
                try
                {
                    var value = JsonUtility.FromJson<RoutineState>(data);
                    if (value != null && value.UpgradeFromV1())
                    {
                        Store(value);
                        return value;
                    }
                }
                catch (ArgumentException) { }
                Debug.LogWarning("Cannot read the saved routine state. Opening the starter routines.");
            }
            return NewState();
        }

        private static RoutineState NewState() =>
            new RoutineState { spanish = Application.systemLanguage == SystemLanguage.Spanish };

        public void Save() => Store(State);

        private static void Store(RoutineState state) => LocalSnapshot.Write(Key, state);

        public void AddSettings(VisualElement body, Action redraw)
        {
            Ui.Label(body, T("ENVIRONMENT", "ENTORNO"), "overline");
            var row = Ui.Box(body, "pair");
            void EnvironmentChoice(int id, string label, Mark icon)
            {
                var choice = new Control(row, "sky-" + id, icon, label, () =>
                {
                    Environment.SetRoom(false);
                    State.environment = id;
                    Save();
                    Environment.SetSky(id);
                    redraw();
                });
                choice.EnableInClassList("selected", State.environment == id && !Environment.Room);
            }
            EnvironmentChoice(0, T("Night", "Noche"), Mark.Moon);
            EnvironmentChoice(1, T("Dawn", "Alba"), Mark.Sun);
            EnvironmentChoice(2, T("Twilight", "Ocaso"), Mark.Mountain);
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            var room = new Control(body, "passthrough", Mark.Eye, T("View my room", "Ver mi entorno"), () =>
            {
                Environment.SetRoom(!Environment.Room);
                redraw();
            }, "wide");
            room.EnableInClassList("selected", Environment.Room);
#endif
            new Control(body, "sound", State.muted ? Mark.Muted : Mark.Volume,
                State.muted ? T("Timer sound off", "Aviso sonoro desactivado") : T("Timer sound on", "Aviso sonoro activado"), () =>
                {
                    State.muted = !State.muted;
                    Save();
                    if (!State.muted) Environment.Notify();
                    redraw();
                }, "wide");
        }

        public void Notify(string title)
        {
            notice ??= new TimerNotice(Camera, spatial);
            if (notice.Show(title, State.spanish) && !State.muted) Environment.Notify();
        }

        public void Dispose()
        {
            Room?.Dispose();
            Environment.Dispose();
        }
    }
}
