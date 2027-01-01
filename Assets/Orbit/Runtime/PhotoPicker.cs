using System;
using System.IO;
using Orbit.Core;
using UnityEngine;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

namespace Orbit.Runtime
{
    internal sealed class PhotoPicker : IDisposable
    {
        public enum Result { Waiting, Selected, Cancelled, Unavailable }
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass bridge;
#endif

        public Result Open(out byte[] bytes)
        {
            bytes = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                bridge = new AndroidJavaClass("com.atorcam102.orbitworkspace.OrbitPhotoPicker");
                bridge.CallStatic("choose", UnityEngine.Android.AndroidApplication.currentActivity);
                return Result.Waiting;
            }
            catch (AndroidJavaException) { Dispose(); return Result.Unavailable; }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                string path = SelectImage();
                if (string.IsNullOrEmpty(path)) return Result.Cancelled;
                using (var stream = File.OpenRead(path))
                {
                    if (stream.Length < 24 || stream.Length > PhotoInfo.Limit) return Result.Unavailable;
                    using (var reader = new BinaryReader(stream))
                        bytes = reader.ReadBytes((int)stream.Length);
                }
                return Result.Selected;
            }
            catch (Exception ex) when (LocalMedia.FileError(ex) || ex is ArgumentException ||
                ex is DllNotFoundException || ex is EntryPointNotFoundException) { return Result.Unavailable; }
#else
            return Result.Unavailable;
#endif
        }

        public Result Poll(out byte[] bytes)
        {
            bytes = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge == null) return Result.Unavailable;
            try
            {
                int status = bridge.CallStatic<int>("state");
                if (status == 0) return Result.Waiting;
                if (status == 2) return Result.Cancelled;
                if (status != 1) return Result.Unavailable;
                var signed = bridge.CallStatic<sbyte[]>("take");
                if (signed == null || signed.Length > PhotoInfo.Limit) return Result.Unavailable;
                bytes = new byte[signed.Length];
                Buffer.BlockCopy(signed, 0, bytes, 0, signed.Length);
                return Result.Selected;
            }
            catch (AndroidJavaException) { return Result.Unavailable; }
#else
            return Result.Unavailable;
#endif
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bridge?.Dispose();
            bridge = null;
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFile
        {
            public int size;
            public IntPtr owner, instance, filter, customFilter;
            public int maxCustom, index;
            public IntPtr file;
            public int capacity;
            public IntPtr titleBuffer;
            public int titleLength;
            public IntPtr directory, title;
            public int flags;
            public ushort fileOffset, extensionOffset;
            public IntPtr extension, user, hook, template, reserved;
            public int reservedValue, flagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileNameW(ref OpenFile dialog);
        [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();

        private static string SelectImage()
        {
            var dialog = new OpenFile
            {
                size = Marshal.SizeOf(typeof(OpenFile)), owner = GetActiveWindow(), capacity = 32768,
                // Existing local file, no recent-items entry, don't change Unity's working directory.
                flags = 0x1000 | 0x800 | 0x80000 | 0x2000000 | 0x8 | 0x4,
                index = 1, filter = Marshal.StringToHGlobalUni("JPEG, PNG\0*.jpg;*.jpeg;*.png\0\0")
            };
            try
            {
                dialog.file = Marshal.AllocHGlobal(2 * dialog.capacity);
                Marshal.WriteInt16(dialog.file, 0);
                return GetOpenFileNameW(ref dialog) ? Marshal.PtrToStringUni(dialog.file) : null;
            }
            finally
            {
                Marshal.FreeHGlobal(dialog.file);
                Marshal.FreeHGlobal(dialog.filter);
            }
        }
#endif
    }
}
