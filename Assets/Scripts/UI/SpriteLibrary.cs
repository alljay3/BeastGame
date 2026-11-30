using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Спрайты игры: портреты животных и фоны локаций.
    /// Ассет лежит в Assets/Resources/SpriteLibrary.asset и пересобирается
    /// через Tools → Animal Arena → Rebuild Sprite Library.
    /// </summary>
    public class SpriteLibrary : ScriptableObject
    {
        public string[] animalIds = new string[0];
        public Sprite[] animalSprites = new Sprite[0];
        public Sprite village;
        public Sprite arena;
        public Sprite gold;
        public Sprite adIcon;
        public Sprite soundOn;
        public Sprite soundOff;
        /// <summary>Значок курсора для обучения (Assets/Sprites/temp/tap.png).</summary>
        public Sprite tap;
        public Sprite[] buildingSprites = new Sprite[0];

        public Sprite GetAnimal(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < animalIds.Length && i < animalSprites.Length; i++)
            {
                if (animalIds[i] == id) return animalSprites[i];
            }
            return null;
        }

        public Sprite GetBuilding(int index)
        {
            return index >= 0 && index < buildingSprites.Length ? buildingSprites[index] : null;
        }
    }
}
