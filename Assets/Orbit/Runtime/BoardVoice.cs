using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private readonly VoiceMemo audio = new VoiceMemo();
        private Action voiceFrame, resetVoice;
        private int speakingSlot = -1;

        public void InterruptAudio()
        {
            audio.Stop();
            voiceFrame = null;
            speakingSlot = -1;
            var reset = resetVoice;
            resetVoice = null;
            reset?.Invoke();
        }

        private void VoiceStudio(VoiceWave take = null)
        {
            var body = Page("voice-studio", T("Voice note", "Nota de voz"), Home);
            var box = Ui.Box(body, "voice-box");
            string privacy = T("On this device only", "Solo en este dispositivo");
            var status = Ui.Label(box, take == null ? privacy : T("Listen before saving", "Escucha antes de guardar"), "voice-status");
            var time = Ui.Label(box, take == null ? "00:00" : VoiceLength(take), "voice-time");
            var strip = new VoiceStrip(take);
            box.Add(strip);
            var tip = Ui.Label(body, take == null ? T("Up to 30 seconds. Recording starts when you press Record.",
                "Hasta 30 segundos. El micrófono se activa al pulsar Grabar.") : privacy, "board-tip");
            if (take != null)
            {
                var controls = Ui.Box(body, "pair");
                new Control(controls, "retry-voice", Mark.Reset, T("Retake", "Repetir"), () => VoiceStudio());
                Playback(controls, take, launcher, strip, time, -1);
                new Control(controls, "save-voice", Mark.Check, T("Save", "Guardar"), () =>
                {
                    if (!AddMedia(new QuickCard {kind = CardKind.Voice}, take.Encode()))
                        tip.text = T("Could not save. Check free space and try again.",
                            "No se pudo guardar. Comprueba el espacio disponible.");
                }, "primary");
                return;
            }

            Control toggle = null;
            void Finish()
            {
                var recording = audio.Finish();
                InterruptAudio();
                if (recording != null) VoiceStudio(recording);
                else tip.text = T("No audio captured. Check the microphone and try again.",
                    "No se grabó el audio. Comprueba el micrófono y vuelve a intentarlo.");
            }
            void Record()
            {
                if (audio.Recording) { Finish(); return; }
                var result = audio.Begin();
                if (result != VoiceMemo.Result.Started)
                {
                    tip.text = result == VoiceMemo.Result.Permission ?
                        T("Allow microphone access, then press Record again.", "Permite el acceso al micrófono y pulsa Grabar de nuevo.") :
                        T("Microphone unavailable. Check your permissions.", "Micrófono no disponible. Revisa los permisos.");
                    return;
                }
                toggle.Set(Mark.Stop, T("Stop", "Detener"));
                box.AddToClassList("recording");
                status.text = T("Recording", "Grabando");
                tip.text = T("Press Stop to listen. Back discards this take.",
                    "Pulsa Detener para escuchar. Al volver se descarta la grabación.");
                int visible = -1;
                voiceFrame = () =>
                {
                    if (audio.Finished()) { Finish(); return; }
                    int seconds = Mathf.FloorToInt(audio.Elapsed);
                    if (visible != seconds) time.text = FormatTime(visible = seconds);
                    strip.Seek(audio.Elapsed / VoiceWave.Limit);
                };
                resetVoice = () =>
                {
                    box.RemoveFromClassList("recording");
                    time.text = "00:00";
                    strip.Seek(-1);
                    status.text = privacy;
                    tip.text = T("Recording stopped. Press Record to try again.",
                        "Grabación interrumpida. Pulsa Grabar para repetir.");
                    toggle.Set(Mark.Mic, T("Record", "Grabar"));
                };
            }
            toggle = new Control(body, "record", Mark.Mic, T("Record", "Grabar"), Record, "record");
        }

        private static string VoiceLength(VoiceWave wave) => FormatTime(Mathf.CeilToInt(wave.Seconds));

        private void VoicePanel(VisualElement body, QuickCard card)
        {
            VoiceWave wave;
            try
            {
                wave = VoiceWave.Decode(LocalMedia.Read(Application.persistentDataPath, card.media, true, VoiceWave.MaxBytes));
            }
            catch (Exception ex) when (LocalMedia.FileError(ex))
            {
                Ui.Label(body, T("Recording unavailable", "Grabación no disponible"), "voice-status");
                new Control(body, "retry-media", Mark.Reset, T("Reload", "Recargar"), () => Draw(card.slot), "wide");
                return;
            }
            var box = Ui.Box(body, "voice-box");
            var strip = new VoiceStrip(wave);
            box.Add(strip);
            var time = Ui.Label(box, VoiceLength(wave), "voice-time");
            Playback(body, wave, Panels[card.slot], strip, time, card.slot);
        }

        private void Playback(VisualElement parent, VoiceWave wave, SpatialPanel panel, VoiceStrip strip, Label time, int slot)
        {
            Control toggle = null;
            string play = T("Play", "Escuchar");
            void Toggle()
            {
                bool wasPlaying = audio.Playing && speakingSlot == slot;
                InterruptAudio();
                if (wasPlaying || !audio.Play(wave, panel.Surface, slot >= 0)) return;
                speakingSlot = slot;
                toggle.Set(Mark.Stop, T("Stop", "Detener"));
                int visible = -1;
                voiceFrame = () =>
                {
                    if (audio.PlaybackEnded || !panel.IsVisible) { InterruptAudio(); return; }
                    int seconds = Mathf.CeilToInt(wave.Seconds - audio.Played);
                    if (visible != seconds) time.text = FormatTime(visible = seconds);
                    strip.Seek(audio.Played / wave.Seconds);
                };
                resetVoice = () =>
                {
                    toggle.Set(Mark.Play, play);
                    strip.Seek(-1);
                    time.text = VoiceLength(wave);
                };
            }
            toggle = new Control(parent, "play-voice", Mark.Play, play, Toggle, slot < 0 ? null : "primary");
        }
    }
}
