using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Orbit.Core;
using UnityEngine;

namespace Orbit.Runtime
{
    // A named landmark is independent of panel slots. The desktop position never
    // becomes a room position. On PICO only the device's anchor UUID is saved.
    [Serializable]
    internal sealed class SavedPlace
    {
        public string name, anchor;
        public Vector3 desktop;
        public bool Valid(bool device) =>
            !string.IsNullOrWhiteSpace(name) && name.Length <= QuickCard.TitleLength &&
            (device ? Guid.TryParse(anchor, out var guid) && guid != Guid.Empty :
                string.IsNullOrEmpty(anchor) && desktop.sqrMagnitude < 100f);

        public static async Task<SavedPlace> Save(IRoomTracking room, string title, Pose pose)
        {
            if (!RoomSpace.Valid(pose) || string.IsNullOrWhiteSpace(title) ||
                title.Length > QuickCard.TitleLength) return null;
            if (room == null) return new SavedPlace {name = title, desktop = pose.position};
            try
            {
                Guid id = await room.SaveAsync(pose);
                return id == Guid.Empty ? null : new SavedPlace {name = title, anchor = id.ToString("N")};
            }
            catch (Exception) { return null; }
        }

        public bool Locate(IRoomTracking room, out Vector3 point)
        {
            point = default;
            if (!Valid(room != null)) return false;
            if (room == null) { point = desktop; return true; }
            if (!room.TryLocate(Guid.Parse(anchor), out var pose) || !RoomSpace.Valid(pose)) return false;
            point = pose.position;
            return true;
        }

        public async Task<bool> Forget(IRoomTracking room)
        {
            if (room == null) return true;
            try { return await room.ForgetAsync(Guid.Parse(anchor)); }
            catch (Exception) { return false; }
        }
    }

    [Serializable]
    internal sealed class PlaceBook
    {
        public const int Limit = 12;
        public List<SavedPlace> items = new List<SavedPlace>();
        internal bool Valid(bool device) => items != null && items.Count <= Limit &&
            items.TrueForAll(p => p != null && p.Valid(device));
    }
}
