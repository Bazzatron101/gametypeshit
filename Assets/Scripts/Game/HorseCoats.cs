using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The coats a hunter can give their horse (ticket 156). The simulation keeps a number, 1 up to
    /// <c>SimulationConfig.HorseCoatCount</c>; these are the names and colours it stands for in the game. The greybox horse takes
    /// the colour as a tint.
    /// </summary>
    public static class HorseCoats
    {
        private static readonly (string name, Color colour)[] Coats =
        {
            ("Bay", new Color(0.50f, 0.28f, 0.14f)),
            ("Chestnut", new Color(0.62f, 0.34f, 0.16f)),
            ("Black", new Color(0.12f, 0.11f, 0.12f)),
            ("Grey", new Color(0.55f, 0.56f, 0.58f)),
            ("Palomino", new Color(0.86f, 0.70f, 0.38f)),
            ("White", new Color(0.93f, 0.93f, 0.9f)),
        };

        /// <summary>How many coats this build draws; the content's count should not be more.</summary>
        public static int Count => Coats.Length;

        /// <summary>The coat's name; coat 0 (not chosen yet) and any number out of range read as the first.</summary>
        public static string Name(int coat) => Coats[Index(coat)].name;

        /// <summary>The coat's colour; coat 0 (not chosen yet) and any number out of range read as the first.</summary>
        public static Color Colour(int coat) => Coats[Index(coat)].colour;

        private static int Index(int coat) => coat >= 1 && coat <= Coats.Length ? coat - 1 : 0;
    }
}
