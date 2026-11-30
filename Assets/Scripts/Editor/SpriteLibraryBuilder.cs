#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Собирает ассет Resources/SpriteLibrary из картинок в Assets/Sprites.
    /// Запускать после добавления/переименования спрайтов.
    /// </summary>
    public static class SpriteLibraryBuilder
    {
        const string AssetPath = "Assets/Resources/SpriteLibrary.asset";
        const string AnimalsFolder = "Assets/Sprites/Animals";

        [MenuItem("Tools/Animal Arena/Rebuild Sprite Library")]
        public static void Rebuild()
        {
            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
            }

            var library = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SpriteLibrary>();
                AssetDatabase.CreateAsset(library, AssetPath);
            }

            var ids = new List<string>();
            var sprites = new List<Sprite>();
            var files = Directory.GetFiles(AnimalsFolder, "*.png");
            System.Array.Sort(files, System.StringComparer.Ordinal);

            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null) continue;
                ids.Add(Path.GetFileNameWithoutExtension(assetPath));
                sprites.Add(sprite);
            }

            library.animalIds = ids.ToArray();
            library.animalSprites = sprites.ToArray();
            library.village = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Locations/village.jpeg");
            library.arena = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Locations/arena.jpeg");
            library.gold = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/gold.png");
            library.adIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/ad.png");
            library.soundOn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/sound_on.png");
            library.soundOff = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/sound_off.png");
            library.tap = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/temp/tap.png");
            library.buildingSprites = new[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buildings/vet.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buildings/stable.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buildings/school.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Buildings/kennel.png")
            };

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int buildings = 0;
            for (int i = 0; i < library.buildingSprites.Length; i++)
            {
                if (library.buildingSprites[i] != null) buildings++;
            }

            Debug.Log("[AnimalArena] SpriteLibrary: " + ids.Count + " портретов, деревня=" +
                      (library.village != null) + ", арена=" + (library.arena != null) +
                      ", золото=" + (library.gold != null) + ", реклама=" + (library.adIcon != null) +
                      ", звук=" + (library.soundOn != null && library.soundOff != null) +
                      ", курсор=" + (library.tap != null) +
                      ", постройки=" + buildings);
        }
    }
}
#endif
