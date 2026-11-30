using UnityEngine;

namespace AnimalArena
{
    /// <summary>Доступ к спрайтам из любого места UI (null, если ассет ещё не собран).</summary>
    public static class GameArt
    {
        static SpriteLibrary _library;
        static bool _loaded;

        public static SpriteLibrary Library
        {
            get
            {
                if (!_loaded)
                {
                    _library = Resources.Load<SpriteLibrary>("SpriteLibrary");
                    _loaded = true;
                }
                return _library;
            }
        }

        public static Sprite Animal(string id)
        {
            return Library != null ? Library.GetAnimal(id) : null;
        }

        public static Sprite Village
        {
            get { return Library != null ? Library.village : null; }
        }

        public static Sprite Arena
        {
            get { return Library != null ? Library.arena : null; }
        }

        public static Sprite Gold
        {
            get { return Library != null ? Library.gold : null; }
        }

        public static Sprite AdIcon
        {
            get { return Library != null ? Library.adIcon : null; }
        }

        public static Sprite SoundOn
        {
            get { return Library != null ? Library.soundOn : null; }
        }

        public static Sprite SoundOff
        {
            get { return Library != null ? Library.soundOff : null; }
        }

        /// <summary>Значок курсора обучения (tap.png).</summary>
        public static Sprite Tap
        {
            get { return Library != null ? Library.tap : null; }
        }

        public static Sprite Building(FarmBuilding building)
        {
            return Library != null ? Library.GetBuilding((int)building) : null;
        }
    }
}
