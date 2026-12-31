using System;
using System.IO;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal static class DeveloperTools
    {
        public static void Editor(VisualElement parent, CodeBuffer file, bool canSave)
        {
            var code = Ui.Add(parent, new TextField
            {
                multiline = true, maxLength = CodeBuffer.Limit, value = file.Text,
                verticalScrollerVisibility = ScrollerVisibility.Auto
            }, "code");
            var row = Ui.Box(parent, "footer");
            var summary = Ui.Label(row, "", "summary");
            var status = Ui.Label(row, "", "status");

            void Refresh()
            {
                summary.text = file.Summary;
                status.text = !canSave ? "Read error • saving disabled" : file.Dirty ? "Unsaved" : "Saved";
            }
            void Save()
            {
                if (!canSave) return;
                try
                {
                    file.Save();
                    Refresh();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                           ex is NotSupportedException)
                {
                    status.text = "Save failed";
                    Debug.LogWarning(ex.Message);
                }
            }

            Ui.Button(row, "Save", Save).SetEnabled(canSave);
            code.RegisterValueChangedCallback(e =>
            {
                file.Text = e.newValue;
                Refresh();
            });
            code.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.S || !(e.ctrlKey || e.commandKey)) return;
                e.StopPropagation();
                Save();
            }, TrickleDown.TrickleDown);
            Refresh();
        }

        public static void Terminal(VisualElement parent, CodeBuffer file)
        {
            var log = Ui.History(parent);
            Ui.Append(log, "orbit  ~/workspace", "command");
            Ui.Append(log, "Simulated shell. Type help to see commands.", "output");
            Ui.Append(log, "$ ls", "command");
            Ui.Append(log, DemoTools.Command("ls", file), "output");
            Ui.Prompt(parent, "Type a command", "Run", text =>
            {
                if (text.Equals("clear", StringComparison.OrdinalIgnoreCase))
                {
                    log.contentContainer.Clear();
                    return;
                }
                Ui.Append(log, "$ " + text, "command");
                Ui.Append(log, DemoTools.Command(text, file), "output");
            });
        }
    }
}
