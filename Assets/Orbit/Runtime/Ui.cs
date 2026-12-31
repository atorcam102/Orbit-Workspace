using System;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal static class Ui
    {
        public static T Add<T>(VisualElement parent, T element, string style) where T : VisualElement
        {
            element.AddToClassList(style);
            parent.Add(element);
            return element;
        }

        public static VisualElement Box(VisualElement parent, string style) =>
            Add(parent, new VisualElement(), style);

        public static Label Label(VisualElement parent, string text, string style) =>
            Add(parent, new Label(text) { enableRichText = false, pickingMode = PickingMode.Ignore }, style);

        public static Button Button(VisualElement parent, string text, Action action) =>
            Add(parent, new Button(action) { text = text }, "action");

        public static ScrollView History(VisualElement parent) =>
            Add(parent, new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto
            }, "history");

        public static Label Append(ScrollView history, string text, string style)
        {
            var entry = Label(history, text, style);
            var list = history.contentContainer;
            if (list.childCount > 40) list.RemoveAt(0);
            history.schedule.Execute(() => history.verticalScroller.value = history.verticalScroller.highValue);
            return entry;
        }

        public static TextField Prompt(VisualElement parent, string hint, string button, Action<string> submit)
        {
            var row = Box(parent, "prompt");
            var input = Add(row, new TextField { maxLength = 1000 }, "entry");
            input.textEdition.placeholder = hint;
            void Send()
            {
                string text = input.value.Trim();
                if (text.Length == 0) return;
                input.value = "";
                submit(text);
                if (row.enabledInHierarchy) input.Focus();
            }
            Button(row, button, Send).AddToClassList("primary");
            input.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != UnityEngine.KeyCode.Return && e.keyCode != UnityEngine.KeyCode.KeypadEnter) return;
                e.StopPropagation();
                Send();
            }, TrickleDown.TrickleDown);
            return input;
        }
    }
}
