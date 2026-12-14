using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SlotMachine.Editor
{
    /// <summary>
    /// Configures import settings and sprite slicing for all Slot Machine art and audio assets.
    /// </summary>
    public static class SlotAssetImporter
    {
        private const string SpritesRoot = "Assets/UI/Sprites";
        private const string SoundsRoot = "Assets/Sounds";

        [MenuItem("Tools/Slot Machine/Configure Imported Assets")]
        public static void ConfigureAllAssets()
        {
            ConfigureSingleSprites();
            ConfigureButtonStrip("slot_machine_buttons-02.png", "Close");
            ConfigureButtonStrip("slot_machine_buttons-03.png", "Right");
            ConfigureButtonStrip("slot_machine_buttons-04.png", "Left");
            ConfigureYesNoSheet();
            ConfigureAudioClips();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SlotAssetImporter] Configured all sprites and audio clips successfully.");
        }

        private static void ConfigureSingleSprites()
        {
            ConfigureSingleSprite("bg_gradient.png", FilterMode.Bilinear, Vector4.zero, false);
            ConfigureSingleSprite("popup.png", FilterMode.Bilinear, new Vector4(120f, 120f, 120f, 120f), false);
            ConfigureSingleSprite("slot_machine_Middle_box.png", FilterMode.Bilinear, new Vector4(56f, 56f, 56f, 56f), false);

            for (int i = 1; i <= 5; i++)
            {
                ConfigureSingleSprite($"slot-machine{i}.png", FilterMode.Point, Vector4.zero, true);
            }

            for (int i = 1; i <= 4; i++)
            {
                ConfigureSingleSprite($"slot-symbol{i}.png", FilterMode.Point, Vector4.zero, true);
            }
        }

        private static void ConfigureSingleSprite(string fileName, FilterMode filterMode, Vector4 border, bool uncompressed)
        {
            string path = $"{SpritesRoot}/{fileName}";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotAssetImporter] Missing texture at {path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = uncompressed
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void ConfigureButtonStrip(string fileName, string prefix)
        {
            string path = $"{SpritesRoot}/{fileName}";
            var rects = new List<SpriteRect>
            {
                MakeSpriteRect($"{prefix}_Normal", new Rect(0, 768, 256, 256)),
                MakeSpriteRect($"{prefix}_Hover", new Rect(0, 512, 256, 256)),
                MakeSpriteRect($"{prefix}_Pressed", new Rect(0, 256, 256, 256)),
                MakeSpriteRect($"{prefix}_Disabled", new Rect(0, 0, 256, 256)),
            };

            ApplyMultipleSprites(path, rects, FilterMode.Bilinear);
        }

        private static void ConfigureYesNoSheet()
        {
            string path = $"{SpritesRoot}/Yes_No_Btn.png";
            var rects = new List<SpriteRect>
            {
                MakeSpriteRect("Yes_Normal", new Rect(70, 465, 371, 142)),
                MakeSpriteRect("Yes_Hover", new Rect(70, 274, 371, 142)),
                MakeSpriteRect("Yes_Pressed", new Rect(70, 83, 371, 142)),
                MakeSpriteRect("No_Normal", new Rect(548, 465, 371, 142)),
                MakeSpriteRect("No_Hover", new Rect(548, 274, 371, 142)),
                MakeSpriteRect("No_Pressed", new Rect(548, 83, 371, 142)),
            };

            ApplyMultipleSprites(path, rects, FilterMode.Bilinear);
        }

        private static void ApplyMultipleSprites(string path, List<SpriteRect> rects, FilterMode filterMode)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SlotAssetImporter] Missing sprite sheet at {path}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100f;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();

            importer.SaveAndReimport();
        }

        private static SpriteRect MakeSpriteRect(string name, Rect rect)
        {
            return new SpriteRect
            {
                name = name,
                rect = rect,
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = GUID.Generate()
            };
        }

        private static void ConfigureAudioClips()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundsRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                importer.forceToMono = true;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.85f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
