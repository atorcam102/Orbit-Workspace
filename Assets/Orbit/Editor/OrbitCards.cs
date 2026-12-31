using System;
using UnityEditor;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARSubsystems;

namespace Orbit.Editor
{
    // One source of truth for the three printed images and their physical widths.
    public static class OrbitCards
    {
        private const string Library = "Assets/Orbit/Resources/OrbitCards.asset";

        [MenuItem("Orbit/Refresh tracking cards")]
        public static void Refresh()
        {
            var images = AssetDatabase.LoadAssetAtPath<XRReferenceImageLibrary>(Library);
            if (images == null)
            {
                images = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
                AssetDatabase.CreateAsset(images, Library);
            }
            string[] codes = { "A", "O", "B" };
            for (int i = 0; i < codes.Length; i++)
            {
                string name = "Orbit-" + codes[i];
                string file = "Assets/Orbit/Resources/Tags/" + name + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                if (importer == null) throw new InvalidOperationException("Missing " + file);
                importer.isReadable = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
                if (texture.width != 600 || texture.height != 600)
                    throw new InvalidOperationException("Tracking cards must be 600 px square.");
                if (images.count <= i) images.Add();
                images.SetTexture(i, texture, true);
                images.SetName(i, name);
                images.SetSpecifySize(i, true);
                images.SetSize(i, Vector2.one * .08f);
            }
            while (images.count > codes.Length) images.RemoveAt(images.count - 1);
            EditorUtility.SetDirty(images);
            AssetDatabase.SaveAssets();
            Debug.Log("Updated 3 Orbit reference cards at 80 mm.");
        }
    }
}
