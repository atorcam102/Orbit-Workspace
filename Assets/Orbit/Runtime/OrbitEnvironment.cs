using System;
using UnityEngine;

namespace Orbit.Runtime
{
    internal sealed class OrbitEnvironment : IDisposable
    {
        private readonly Camera camera;
        private readonly Material original;
        private readonly Material lake;
        private readonly AudioSource sound;
        private AudioClip alert;
        private int current = -1;
        public bool Room { get; private set; }

        public OrbitEnvironment(Camera camera, Material original)
        {
            this.camera = camera;
            this.original = original;
            lake = new Material(Resources.Load<Shader>("Lake"));
            camera.gameObject.AddComponent<AudioListener>();
            sound = camera.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0;
        }

        public void SetSky(int environment)
        {
            if (environment == current) return;
            current = environment;
            if (environment == 2) RenderSettings.skybox = original;
            else
            {
                lake.SetTexture("_Panorama", Resources.Load<Texture2D>(
                    environment == 0 ? "lakeside_night" : "lakeside_dawn"));
                lake.SetFloat("_Day", environment);
                RenderSettings.skybox = lake;
            }
        }

        public void SetRoom(bool show)
        {
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            if (Room == show) return;
            Room = show;
            camera.backgroundColor = Color.clear;
            camera.clearFlags = show ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = show;
#endif
        }

        public void Notify()
        {
            if (alert == null)
            {
                // Short synthesized bell, with a soft attack to avoid clicks in earphones.
                const int rate = 24000;
                float[] pcm = new float[rate];
                for (int i = 0; i < pcm.Length; i++)
                {
                    float t = (float)i / rate;
                    float a = 2 * Mathf.PI * 740 * t;
                    float envelope = (1 - Mathf.Exp(-120 * t)) * Mathf.Exp(-6 * t);
                    pcm[i] = .25f * envelope * (Mathf.Sin(a) + .27f * Mathf.Sin(2.03f * a));
                }
                alert = AudioClip.Create("Timer finished", pcm.Length, 1, rate, false);
                alert.SetData(pcm, 0);
            }
            sound.PlayOneShot(alert);
        }

        public void Dispose()
        {
            SetRoom(false);
            if (RenderSettings.skybox == lake) RenderSettings.skybox = null;
            UnityEngine.Object.Destroy(lake);
            if (alert != null) UnityEngine.Object.Destroy(alert);
        }
    }
}
