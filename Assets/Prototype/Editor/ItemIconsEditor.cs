using System;
using UnityEditor;
using UnityEngine;

namespace DivingPrototype
{
    /// <summary>Imports every item icon as a transparent, single Sprite without changing the source artwork.</summary>
    public sealed class ItemIconImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Resources/OceanUi/ItemsIcons/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, StringComparison.OrdinalIgnoreCase)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }

    public static class ItemIconCheck
    {
        [MenuItem("Diving Prototype/Check Item Icons")]
        public static void Run()
        {
            string[] ids =
            {
                ItemCatalog.Ore, ItemCatalog.Machine, ItemCatalog.Flippers, ItemCatalog.Camera,
                ItemCatalog.CrewPhoto, ItemCatalog.EyePhoto, ItemCatalog.LightTank, ItemCatalog.MediumTank,
                ItemCatalog.HeavyTank, ItemCatalog.Medicine, ItemCatalog.Stimulant, ItemCatalog.Fungus
            };
            foreach (string id in ids)
            {
                var sprite = OceanUiTheme.ItemIcon(id);
                FlashlightCheck.Require(sprite != null, "Missing item icon: " + id);
                string path = AssetDatabase.GetAssetPath(sprite.texture);
                FlashlightCheck.Require(path.StartsWith("Assets/Resources/OceanUi/ItemsIcons/", StringComparison.OrdinalIgnoreCase),
                    "Unexpected item icon path for " + id + ": " + path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                FlashlightCheck.Require(importer != null && importer.textureType == TextureImporterType.Sprite
                    && importer.spriteImportMode == SpriteImportMode.Single && importer.alphaIsTransparency,
                    "Invalid Sprite import settings: " + path);

                // Every box expects a centred square; the source art must stay trimmed so the crop is effective.
                var source = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                FlashlightCheck.Require(source != null && source.textureRect.width < source.texture.width * .75f
                    && source.textureRect.height < source.texture.height * .75f,
                    "Item art has no trimmed bounds: " + path);
                FlashlightCheck.Require(Mathf.Abs(sprite.rect.width - sprite.rect.height) < .01f,
                    "Item icon is not square: " + id);
                FlashlightCheck.Require(Mathf.Abs(sprite.rect.center.x - source.textureRect.center.x) < .01f
                    && Mathf.Abs(sprite.rect.center.y - source.textureRect.center.y) < .01f,
                    "Item icon is not centred on its art: " + id);
                var world = OceanUiTheme.ItemWorldIcon(id);
                FlashlightCheck.Require(world != null && Mathf.Abs(world.bounds.size.x - 1f) < .001f
                    && Mathf.Abs(world.bounds.size.y - 1f) < .001f,
                    "Seafloor icon is not one world unit: " + id);
            }

            var probe = new GameObject("Item Icon Check", typeof(RectTransform));
            var image = probe.AddComponent<UnityEngine.UI.Image>();
            OceanUiTheme.SetItemIcon(image, OceanUiTheme.ItemIcon(ItemCatalog.Ore));
            FlashlightCheck.Require(image.rectTransform.localScale == Vector3.one,
                "Item icon layers must not be scaled to fake a crop");
            FlashlightCheck.Require(image.preserveAspect && !image.raycastTarget && image.type == UnityEngine.UI.Image.Type.Simple,
                "Item icon layers must preserve aspect and ignore raycasts");
            UnityEngine.Object.DestroyImmediate(probe);
            Debug.Log("Item icon check passed: " + ids.Length + " centred square Sprites plus one-unit seafloor variants.");
        }
    }
}
