using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orbit.Tests
{
    public partial class WorkspaceSmokeTests
    {
        private sealed class HandRays
        {
            private readonly object pointer;
            private readonly System.Reflection.MethodInfo step;
            private readonly Transform eye = Camera.main.transform;
            public int Gathers { get; private set; }

            public HandRays()
            {
                var app = GameObject.Find("Orbit Workspace").GetComponent("Workspace");
                var type = app.GetType().Assembly.GetType("Orbit.Runtime.SpatialPointer");
                var panels = app.GetType().GetField("panels",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(app);
                pointer = System.Activator.CreateInstance(type, app.transform, eye, panels,
                    (System.Action)(() => Gathers++));
                step = type.GetMethod("Step");
            }

            public Ray To(string name, string control = null)
            {
                var doc = GameObject.Find("Orbit Workspace").transform.Find(name).GetComponent<UIDocument>();
                var frame = doc.rootVisualElement.Q(className: "frame");
                VisualElement target = control == null ? frame.Q(className: "header") : frame.Q<Button>(control);
                Assert.IsNotNull(target, control);
                var center = target.ChangeCoordinatesTo(frame, target.contentRect.center) - frame.contentRect.center;
                var point = doc.transform.TransformPoint(new Vector3(center.x, -center.y, 0) / 100);
                return new Ray(eye.position, point - eye.position);
            }

            public void Send(Ray? left, bool leftDown, Ray? right, bool rightDown, float time)
            {
                Physics.SyncTransforms();
                step.Invoke(pointer, new object[] {left, leftDown, right, rightDown, time});
            }
        }

        [UnityTest]
        public IEnumerator LeftAndRightPinchesUseTheSameControlsAndCancelCleanly()
        {
            yield return OpenBoard();
            var hand = new HandRays();
            var note = hand.To("Launcher", "new-note");
            var timer = hand.To("Launcher", "new-timer");
            hand.Send(timer, false, note, false, 0);
            hand.Send(timer, true, note, false, .1f);
            yield return null;
            var menu = PanelRoot("Launcher");
            Assert.IsTrue(menu.Q<Button>("new-timer").ClassListContains("targeted"));
            Assert.IsTrue(menu.Q(className: "pinch-cursor").ClassListContains("pressing"));
            hand.Send(null, false, note, true, .2f);
            hand.Send(timer, true, note, true, .3f);
            hand.Send(timer, false, note, false, .4f);
            yield return null;
            Assert.IsNotNull(menu.Q<Button>("new-note"), "Tracking loss must not create either card");
            hand.Send(timer, true, note, false, .5f);
            hand.Send(timer, false, note, true, .6f);
            yield return null;
            yield return null;
            var root = PanelRoot("Panel 1");
            var start = root.Q<Button>("toggle");
            Assert.IsNotNull(start);
            var play = hand.To("Panel 1", "toggle");
            hand.Send(null, false, play, false, .7f);
            hand.Send(null, false, play, true, .8f);
            hand.Send(null, false, hand.To("Panel 1", "plus"), false, .9f);
            Assert.IsFalse(root.Q<Button>("reset").enabledInHierarchy, "Release elsewhere cancels the press");
            hand.Send(null, false, play, true, 1);
            hand.Send(null, false, play, false, 1.1f);
            yield return null;
            Assert.IsTrue(root.Q<Button>("reset").enabledInHierarchy, "Right hand starts the same timer");
        }

        [UnityTest]
        public IEnumerator InterruptedHandDragAndTwoHandGatherCannotMoveAPanel()
        {
            yield return OpenBoard();
            yield return Tap("new-timer", "Launcher");
            var hand = new HandRays();
            var target = GameObject.Find("Orbit Workspace").transform.Find("Panel 1");
            var home = target.localPosition;
            var ray = hand.To("Panel 1");
            var away = new Ray(ray.origin, ray.direction + Vector3.right * .16f);
            var sky = new Ray(ray.origin, Vector3.up);
            hand.Send(ray, false, null, false, 0);
            hand.Send(ray, true, null, false, .1f);
            hand.Send(away, true, null, false, .2f);
            Assert.Greater(Vector3.Distance(home, target.localPosition), .1f);
            hand.Send(null, false, sky, false, .3f);
            Assert.AreEqual(home, target.localPosition);
            hand.Send(sky, false, sky, true, .4f);
            hand.Send(sky, false, sky, false, .5f);
            hand.Send(sky, true, sky, false, .6f);
            Assert.AreEqual(0, hand.Gathers, "Alternating hands cannot trigger gather");
            hand.Send(sky, false, sky, false, .7f);
            hand.Send(sky, true, sky, false, .8f);
            hand.Send(sky, true, sky, false, .9f);
            Assert.AreEqual(1, hand.Gathers);
        }
    }
}
