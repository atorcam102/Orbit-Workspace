using System;
using UnityEngine;

namespace Orbit.Runtime
{
    // Both keys contain the same committed revision. Deleting a note must also
    // remove its text from the recovery copy. Both stay on this device.
    internal static class LocalSnapshot
    {
        private const string Mirror = ".mirror";

        public static bool Exists(string key) =>
            PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(key + Mirror);

        public static void Write<T>(string key, T state)
        {
            string json = JsonUtility.ToJson(state);
            PlayerPrefs.SetString(key + Mirror, json);
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
        }

        public static T Read<T>(string key, Func<T, bool> valid) where T : class
        {
            if (!Exists(key)) return null;
            var main = PlayerPrefs.GetString(key, "");
            var mirror = PlayerPrefs.GetString(key + Mirror, "");
            var state = Decode(main, valid);
            if (state != null)
            {
                if (main != mirror) Write(key, state);
                return state;
            }
            state = Decode(mirror, valid);
            if (state != null)
            {
                Write(key, state);
                Debug.LogWarning("Orbit repaired an unreadable local save from its recovery copy.");
                return state;
            }

            // Preserve a previously unknown format separately without logging
            // private text. Leave both original keys untouched until an edit.
            if (!PlayerPrefs.HasKey(key + ".unreadable"))
            {
                PlayerPrefs.SetString(key + ".unreadable", main.Length > 0 ? main : mirror);
                PlayerPrefs.Save();
            }
            Debug.LogWarning("Orbit could not read either local copy. Preserved the original data.");
            return null;
        }

        private static T Decode<T>(string json, Func<T, bool> valid) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var value = JsonUtility.FromJson<T>(json);
                return value != null && valid(value) ? value : null;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
