#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ByteDance.PICO.XR;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace Orbit.Runtime
{
    // PICO's AR Foundation loader owns the anchor provider and its start/stop lifecycle.
    // These are local anchors. Only their UUIDs are saved by the workspace.
    internal sealed class PicoRoomTracking : IRoomTracking
    {
        private const string SpatialPermission = "com.picovr.permission.SPATIAL_DATA";
        private readonly Camera camera;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly Dictionary<Guid, ulong> handles = new Dictionary<Guid, ulong>();
        private readonly Dictionary<Guid, Task<ulong>> queries = new Dictionary<Guid, Task<ulong>>();
        private readonly Dictionary<Guid, float> retry = new Dictionary<Guid, float>();
        private readonly Dictionary<TrackableId, XRTrackedImage> images = new Dictionary<TrackableId, XRTrackedImage>();
        private PicoHandInput head;
        private XRReferenceImageLibrary library;
        private XRImageTrackingSubsystem tracker;
        private bool requesting, cardError, permissionChecked;
        private bool granted;
        private bool disposed, anchorWarning;

        public PicoRoomTracking(Camera camera) => this.camera = camera;
        private bool Tracked => head != null && head.Tracked;
        private bool AnchorReady => Tracked && PXR_MixedReality.GetSenseDataProviderState(
            PxrSenseDataProviderType.SpatialAnchor, out var state) == PxrResult.SUCCESS &&
            state == PxrSenseDataProviderState.Running;

        public async Task<Guid> SaveAsync(Pose pose)
        {
            if (!AnchorReady || !RoomSpace.Valid(pose)) return Guid.Empty;
            var raw = RoomSpace.ToTracking(pose, head.Origin);
            var created = await PXR_MixedReality.CreateSpatialAnchorAsync(
                raw.position, raw.rotation, lifetime.Token);
            if (created.result != PxrResult.SUCCESS || created.anchorHandle == 0) return Guid.Empty;
            bool retained = false;
            try
            {
                if (disposed || created.uuid == Guid.Empty) return Guid.Empty;
                var result = await PXR_MixedReality.PersistSpatialAnchorAsync(created.anchorHandle, lifetime.Token);
                if (result != PxrResult.SUCCESS) return Guid.Empty;
                if (!disposed)
                {
                    handles[created.uuid] = created.anchorHandle;
                    retained = true;
                }
                return created.uuid;
            }
            finally
            {
                if (!retained) PXR_MixedReality.DestroyAnchor(created.anchorHandle);
            }
        }

        // Query only the saved UUID and verify the returned handle before using it.
        // Concurrent UI and recovery requests share a single lookup per anchor.
        private async Task<ulong> Resolve(Guid id)
        {
            if (handles.TryGetValue(id, out ulong handle)) return handle;
            if (queries.TryGetValue(id, out var loading)) return await loading;
            try
            {
                var query = Fetch(id);
                queries[id] = query;
                return await query;
            }
            finally { queries.Remove(id); }
        }

        private async Task<ulong> Fetch(Guid id)
        {
            try
            {
                var result = await PXR_MixedReality.QuerySpatialAnchorAsync(new[] { id }, lifetime.Token);
                if (result.result != PxrResult.SUCCESS || result.anchorHandleList == null) return 0;
                foreach (var handle in result.anchorHandleList)
                {
                    if (handle == 0 || handles.ContainsValue(handle)) continue;
                    if (!disposed && !handles.ContainsKey(id) &&
                        PXR_MixedReality.GetAnchorUuid(handle, out var uuid) == PxrResult.SUCCESS && uuid == id)
                        handles[id] = handle;
                    else PXR_MixedReality.DestroyAnchor(handle);
                }
                return handles.TryGetValue(id, out ulong found) ? found : 0;
            }
            catch (OperationCanceledException) { return 0; }
            catch (Exception)
            {
                Debug.LogWarning("Orbit could not query a local anchor. Retrying when tracking is available.");
                return 0;
            }
        }

        public bool TryLocate(Guid id, out Pose pose)
        {
            pose = Pose.identity;
            try { return TryLocateTracked(id, out pose); }
            catch (Exception)
            {
                if (!anchorWarning) Debug.LogWarning("Local anchor tracking is unavailable. The saved link is unchanged.");
                anchorWarning = true;
                return false;
            }
        }

        private bool TryLocateTracked(Guid id, out Pose pose)
        {
            pose = Pose.identity;
            if (disposed || !AnchorReady) return false;
            if (!handles.TryGetValue(id, out var handle))
            {
                if (!queries.ContainsKey(id) && (!retry.TryGetValue(id, out var time) || Time.unscaledTime >= time))
                {
                    retry[id] = Time.unscaledTime + 3f;
                    _ = Resolve(id);
                }
                return false;
            }
            var result = PXR_MixedReality.LocateAnchor(handle, out var point, out var rotation);
            if (result == PxrResult.ERROR_HANDLE_INVALID) handles.Remove(id);
            if (result != PxrResult.SUCCESS) return false;
            pose = new Pose(point, rotation).GetTransformedBy(head.Origin);
            anchorWarning = false;
            return RoomSpace.Valid(pose);
        }

        public async Task<bool> ForgetAsync(Guid id)
        {
            if (!AnchorReady) return false;
            ulong handle = await Resolve(id);
            if (disposed || handle == 0) return false;
            var result = await PXR_MixedReality.UnPersistSpatialAnchorAsync(handle, lifetime.Token);
            if (result != PxrResult.SUCCESS) return false;
            if (handles.Remove(id)) PXR_MixedReality.DestroyAnchor(handle);
            retry.Remove(id);
            return true;
        }

        public CardTracking Cards
        {
            get
            {
                if (cardError) return CardTracking.Unavailable;
                if (!Tracked || requesting || !permissionChecked) return CardTracking.Starting;
                if (!granted) return CardTracking.PermissionNeeded;
                return tracker != null && tracker.running ? CardTracking.Ready : CardTracking.Starting;
            }
        }

        public void RequestCards()
        {
            if (requesting || disposed) return;
            requesting = true;
            cardError = false;
            void Answer(bool allowed)
            {
                requesting = false;
                permissionChecked = true;
                granted = allowed;
            }
            try
            {
                PXR_PermissionRequest.RequestUserPermissionMR(_ => Answer(false), _ => Answer(true), _ => Answer(false));
            }
            catch (Exception)
            {
                requesting = false;
                cardError = true;
            }
        }

        public void Tick(bool needsCards)
        {
            if (head == null) head = camera.GetComponentInParent<PicoHandInput>();
            if (!needsCards || !Tracked)
            {
                if (tracker != null) StopTracking();
                permissionChecked = false;
                return;
            }
            if (requesting || cardError) return;
            try
            {
                if (!permissionChecked)
                {
                    // A restart never raises an unexpected Android permission prompt.
                    granted = Permission.HasUserAuthorizedPermission(SpatialPermission);
                    permissionChecked = true;
                }
                if (!granted) return;
                if (Cards != CardTracking.Ready)
                {
                    var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
                    tracker = loader?.GetLoadedSubsystem<XRImageTrackingSubsystem>();
                    if (tracker == null) throw new InvalidOperationException();
                    library = Resources.Load<XRReferenceImageLibrary>("OrbitCards");
                    if (library == null || library.count != 3) throw new InvalidOperationException();
                    PXR_SpatialImageTracking.SetTrackingMode(PXR_ImageTrackingMode.Tracking);
                    tracker.requestedMaxNumberOfMovingImages = library.count;
                    tracker.imageLibrary = tracker.CreateRuntimeLibrary(library);
                    tracker.Start();
                    if (!tracker.running) throw new InvalidOperationException();
                }
                using (var changes = tracker.GetChanges(Allocator.Temp))
                {
                    foreach (var id in changes.removed) images.Remove(id);
                    foreach (var image in changes.added) images[image.trackableId] = image;
                    foreach (var image in changes.updated) images[image.trackableId] = image;
                }
            }
            catch (Exception)
            {
                cardError = true;
                StopTracking();
                Debug.LogWarning("Card tracking unavailable. Fixed placement is still independent of image tracking.");
            }
        }

        public bool TryFindCard(int index, out Vector3 point)
        {
            point = default;
            if (Cards != CardTracking.Ready || library == null) return false;
            Guid expected = library[index].guid;
            foreach (var image in images.Values)
            {
                if (image.sourceImageId != expected || image.trackingState != TrackingState.Tracking ||
                    !RoomSpace.Valid(image.pose)) continue;
                point = image.pose.GetTransformedBy(head.Origin).position;
                return true;
            }
            return false;
        }

        private void StopTracking()
        {
            images.Clear();
            var current = tracker;
            tracker = null;
            try
            {
                if (current != null && current.running) current.Stop();
            }
            catch (Exception) { Debug.LogWarning("PICO image tracking stopped during a session change."); }
        }

        public void Dispose()
        {
            disposed = true;
            lifetime.Cancel();
            StopTracking();
            foreach (ulong handle in handles.Values) PXR_MixedReality.DestroyAnchor(handle);
            handles.Clear();
            lifetime.Dispose();
        }
    }
}
#endif
