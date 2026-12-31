#if ORBIT_VERIFY_WINDOWS && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Threading.Tasks;
using Orbit.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.PlayerChecks
{
    // Test the placement UI against deterministic device responses without a PICO runtime.
    internal static class PlacementRecovery
    {
        private sealed class Room : IRoomTracking
        {
            public Guid saved;
            public bool visible;
            public Vector3 point;
            public int requests, saves;
            public Quaternion rotation = Quaternion.identity;
            public CardTracking Cards { get; set; }
            public Task<Guid> SaveAsync(Pose pose)
            {
                saves++;
                return Task.FromResult(saved);
            }
            public Task<bool> ForgetAsync(Guid id) => Task.FromResult(false);
            public bool TryLocate(Guid id, out Pose pose)
            {
                pose = new Pose(point, rotation);
                return id == saved && visible;
            }
            public void RequestCards() => requests++;
            public bool TryFindCard(int index, out Vector3 position)
            {
                position = point;
                return index == 1 && Cards == CardTracking.Ready && visible;
            }
            public void Tick(bool needsCards) { }
            public void Dispose() { }
        }

        private static void CheckBoardDrop(PanelSettings settings, GameObject root, Room room)
        {
            const string key = "Orbit.BoardPlace.v1.pico.1";
            PlayerPrefs.DeleteKey(key);
            var card = new SpatialPanel(root.transform, settings, Resources.Load<StyleSheet>("Orbit"),
                "Moving note", "", "", 0, "Quick");
            using (var place = new PanelPlacement(card, 1, room, Camera.main.transform, (en, es) => en, () => { }, true))
            {
                place.InstallPin();
                room.saved = Guid.NewGuid();
                int initialSaves = room.saves;
                var start = card.Surface.localPosition;
                card.FinishHandMove(start, true);
                if (card.IsPinned || PlayerPrefs.HasKey(key)) throw new InvalidOperationException("A tap saved a room anchor.");
                card.MoveByHand(new Vector3(1.2f, 1.5f, -1), Vector3.up * 1.5f);
                card.FinishHandMove(start, false);
                if (card.IsPinned || PlayerPrefs.HasKey(key)) throw new InvalidOperationException("Lost tracking saved a room anchor.");
                if (card.Surface.localPosition != start) throw new InvalidOperationException("Lost tracking moved a free note.");
                card.MoveByHand(start + Vector3.right * .01f, Vector3.up * 1.5f);
                card.FinishHandMove(start, true);
                if (card.Surface.localPosition != start || room.saves != initialSaves) throw new InvalidOperationException("A small tremor moved a free note.");
                card.MoveByHand(new Vector3(1.2f, 1.5f, -1), Vector3.up * 1.5f);
                card.FinishHandMove(start, true);
                if (!card.IsPinned || !PlayerPrefs.HasKey(key) || !PlayerPrefs.GetString(key).Contains(room.saved.ToString("N")))
                    throw new InvalidOperationException("Hand drop failed to retain the anchor UUID.");
            }
            var expectedOffset = Pose.identity;
            int saves = room.saves;
            var restored = new SpatialPanel(root.transform, settings, Resources.Load<StyleSheet>("Orbit"),
                "Restored note", "", "", 0, "Quick");
            using (var place = new PanelPlacement(restored, 1, room, Camera.main.transform, (en, es) => en, () => { }, true))
            {
                room.visible = true;
                room.point = new Vector3(-1.3f, 1.8f, -1.7f);
                place.Tick();
                if (!restored.IsPinned || restored.Surface.position != room.point)
                    throw new InvalidOperationException("Reloaded note missed the simulated room location.");
                var previous = restored.Surface.localPosition;
                var target = new Vector3(-.25f, 1.4f, -1.45f);
                var firstRecord = PlayerPrefs.GetString(key);
                restored.MoveByHand(target, Vector3.up * 1.5f);
                place.Tick();
                if (restored.Surface.localPosition != target)
                    throw new InvalidOperationException("Anchor tracking fought the user's grab.");
                restored.FinishHandMove(previous, false);
                if (restored.Surface.localPosition != previous || PlayerPrefs.GetString(key) != firstRecord)
                    throw new InvalidOperationException("Losing the hand destroyed a saved location.");
                restored.MoveByHand(target, Vector3.up * 1.5f);
                restored.FinishHandMove(previous, true);
                if (restored.Surface.localPosition != target || room.saves != saves)
                    throw new InvalidOperationException("Moving the same note allocated another anchor.");
                expectedOffset = new Pose(target - previous, restored.Surface.localRotation);
            }
            var moved = new SpatialPanel(root.transform, settings, Resources.Load<StyleSheet>("Orbit"),
                "Moved note", "", "", 0, "Quick");
            using (var place = new PanelPlacement(moved, 1, room, Camera.main.transform, (en, es) => en, () => { }, true))
            {
                room.rotation = Quaternion.Euler(0, -65, 0);
                room.point = new Vector3(.9f, 1.1f, 1.75f);
                place.Tick();
                var expected = expectedOffset.GetTransformedBy(new Pose(room.point, room.rotation));
                if (moved.Surface.localPosition != expected.position ||
                    Quaternion.Angle(moved.Surface.localRotation, expected.rotation) > .05f)
                    throw new InvalidOperationException("Moved panel did not follow the saved reference after restart.");
                var before = PlayerPrefs.GetString(key);
                moved.MoveByHand(Vector3.forward, Vector3.up * 1.5f);
                room.visible = false;
                moved.FinishHandMove(expected.position, true);
                if (moved.Surface.localPosition != expected.position || PlayerPrefs.GetString(key) != before)
                    throw new InvalidOperationException("A missing anchor changed the saved panel.");
            }
            PlayerPrefs.DeleteKey(key);
            Debug.Log("Orbit simulated board drop PASS");
        }

        public static void Check(PanelSettings settings)
        {
            const string key = "Orbit.Place.v1.pico.1";
            PlayerPrefs.DeleteKey(key);
            var room = new Room();
            var root = new GameObject("Test room");
            var panel = new SpatialPanel(root.transform, settings, Resources.Load<StyleSheet>("Orbit"),
                "Test guide", "O", "", 0, "Daily");
            var placement = new PanelPlacement(panel, 1, room, Camera.main.transform, (en, es) => en, () => { });
            placement.InstallPin();
            void Expect(bool ok, string action)
            {
                if (!ok) throw new InvalidOperationException("Placement recovery failed at " + action);
            }
            void Press(string id)
            {
                var button = panel.Surface.GetComponent<UIDocument>().rootVisualElement.Q<Button>(id);
                Expect(button != null, id);
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = button;
                    button.SendEvent(submit);
                }
            }

            try
            {
                Press("placement");
                Press("pin-here");
                Expect(!panel.IsPinned && !PlayerPrefs.HasKey(key), "failed save");
                Press("link-card");
                room.Cards = CardTracking.PermissionNeeded;
                placement.Tick();
                var description = panel.Surface.GetComponent<UIDocument>().rootVisualElement
                    .Q<Label>(className: "place-description");
                Expect(description.text.Contains("spatial data"), "permission guidance");
                Press("retry-card");
                room.Cards = CardTracking.Unavailable;
                placement.Tick();
                Press("retry-card");
                Expect(room.requests == 3, "permission retries");
                room.Cards = CardTracking.Ready;
                room.point = new Vector3(.3f, .8f, 1.2f);
                room.visible = true;
                placement.Tick();
                Expect(!panel.HasOptions && panel.IsPinned && panel.Surface.position.y > room.point.y,
                    "first detection");
                var tracked = panel.Surface.position;
                room.visible = false;
                room.point += Vector3.right;
                placement.Tick();
                Expect(panel.Surface.position == tracked, "lost card");
                room.visible = true;
                placement.Tick();
                Expect(panel.Surface.position == tracked + Vector3.right, "reacquired card");
                Press("placement");
                Press("unpin");
                Expect(panel.CanMove && !PlayerPrefs.HasKey(key), "release card");

                room.saved = Guid.NewGuid();
                Press("placement");
                Press("pin-here");
                Expect(panel.IsPinned && PlayerPrefs.HasKey(key), "saved anchor");
                placement.Tick();
                Expect(panel.Surface.position == room.point, "anchor resolution");
                var viewer = new GameObject("Turned viewer").transform;
                viewer.SetParent(root.transform, false);
                viewer.SetLocalPositionAndRotation(new Vector3(3, 1.65f, -2), Quaternion.Euler(12, 125, 0));
                var ahead = viewer.localPosition + Quaternion.Euler(0, 125, 0) * Vector3.forward * 2;
                panel.Reset(viewer);
                Expect(panel.IsGathered && PlayerPrefs.HasKey(key), "gather");
                Expect(Vector3.Distance(panel.Surface.localPosition, ahead) < .001f, "gather after turning");
                Expect(Vector3.Distance(panel.LayoutPose.position, ahead) < .001f, "visible gathered location");
                Expect(panel.RestingPose.position == room.point, "gather preserved original anchor");
                panel.ReturnToPlacement();
                Expect(panel.Surface.localPosition == room.point, "return after turning");
                panel.Reset(viewer);
                Press("placement");
                Press("unpin");
                Expect(panel.IsPinned && PlayerPrefs.HasKey(key), "preserve after device error");
                Press("forget-link");
                Expect(panel.CanMove && !PlayerPrefs.HasKey(key), "forget local link");
                CheckBoardDrop(settings, root, room);
                Debug.Log("Orbit simulated device recovery PASS");
            }
            finally
            {
                placement.Dispose();
                room.Dispose();
                UnityEngine.Object.Destroy(root);
                PlayerPrefs.DeleteKey(key);
            }
        }
    }
}
#endif
