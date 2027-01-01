using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private readonly Texture2D[] photos = new Texture2D[BoardState.Slots];
        private PhotoPicker picker;
        private Texture2D previewImage;
        private float nextPickerCheck;

        private void ClosePicker()
        {
            picker?.Dispose();
            picker = null;
            if (previewImage != null) Object.Destroy(previewImage);
            previewImage = null;
        }

        private void PhotoPage(string error = null)
        {
            var body = Page("photo-page", T("Photo frame", "Marco de fotos"), Widgets);
            body.Add(new BoardIllustration(CardKind.Photo));
            Ui.Label(body, T("A photo from this device", "Una foto de este dispositivo"), "photo-title");
            Ui.Label(body, error ?? T("Choose one JPEG or PNG up to 12 MB. Orbit keeps a small local copy.",
                "Elige un JPG o PNG de hasta 12 MB. Orbit guarda una copia local pequeña."), "board-tip");
            var row = Ui.Box(body, "pair");
            new Control(row, "sample-photo", Mark.Mountain, T("Try example", "Ver ejemplo"), () =>
            {
                try { PreviewPhoto(PhotoFrame.Example()); }
                catch (Exception ex) when (PhotoFrame.Failed(ex)) { PhotoError(); }
            });
            new Control(row, "choose-photo", Mark.Photo, T("Choose photo", "Elegir foto"), () =>
            {
                if (picker != null) return;
                picker = new PhotoPicker();
                var result = picker.Open(out var bytes);
                if (result == PhotoPicker.Result.Waiting)
                {
                    row.SetEnabled(false);
                    body.Q<Label>(className: "board-tip").text = T("Choose one photo in the system picker.",
                        "Elige una imagen en el selector del sistema.");
                }
                else FinishPhoto(result, bytes);
            }, "primary");
        }

        private void TickPicker()
        {
            if (picker == null || Time.unscaledTime < nextPickerCheck) return;
            nextPickerCheck = Time.unscaledTime + .2f;
            var result = picker.Poll(out var bytes);
            if (result != PhotoPicker.Result.Waiting) FinishPhoto(result, bytes);
        }

        private void FinishPhoto(PhotoPicker.Result result, byte[] bytes)
        {
            if (result == PhotoPicker.Result.Cancelled) { PhotoPage(); return; }
            if (result != PhotoPicker.Result.Selected) { PhotoError(); return; }
            try { PreviewPhoto(PhotoFrame.Prepare(bytes)); }
            catch (Exception ex) when (PhotoFrame.Failed(ex)) { PhotoError(); }
        }

        private void PhotoError() => PhotoPage(T("Could not open this photo. Try a smaller JPG or PNG, or the example.",
            "No se pudo abrir. Prueba otro JPG o PNG más pequeño, o el ejemplo."));

        private void PreviewPhoto(byte[] bytes)
        {
            var body = Page("photo-preview", T("Photo frame", "Marco de fotos"), () => PhotoPage());
            previewImage = PhotoFrame.Load(bytes);
            body.Add(new Image {image = previewImage, name = "preview-photo", scaleMode = ScaleMode.ScaleToFit});
            var info = Ui.Label(body, T("Only the resized copy is saved here.", "Solo se guarda la copia para el marco."), "board-tip");
            new Control(body, "save-photo", Mark.Check, T("Add photo", "Añadir foto"), () =>
            {
                if (!AddMedia(new QuickCard {kind = CardKind.Photo}, bytes))
                    info.text = T("Could not save this photo.", "No se pudo guardar la foto.");
            }, "primary");
        }

        private void PhotoPanel(VisualElement body, QuickCard card)
        {
            int i = card.slot;
            try
            {
                var bytes = LocalMedia.Read(Application.persistentDataPath, card.media, false, PhotoInfo.Limit);
                photos[i] = PhotoFrame.Load(bytes);
            }
            catch (Exception ex) when (PhotoFrame.Failed(ex))
            {
                Ui.Label(body, T("Photo unavailable", "Foto no disponible"), "voice-status");
                new Control(body, "retry-media", Mark.Reset, T("Reload", "Recargar"), () => Draw(i), "wide");
                return;
            }
            var image = new Image {name = "picture", image = photos[i], pickingMode = PickingMode.Ignore};
            body.Add(image);
            Control fit = null;
            void Update()
            {
                image.scaleMode = card.crop ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit;
                fit.Set(Mark.Center, card.crop ? T("Show all", "Foto entera") : T("Fill frame", "Llenar marco"));
            }
            fit = new Control(body, "fit-photo", Mark.Center, "", () =>
            {
                card.crop = !card.crop;
                Save();
                Update();
            });
            Update();
        }
    }
}
