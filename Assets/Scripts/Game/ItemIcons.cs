using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>An item asset with an icon (ticket 152): gear, scrolls, materials and ingredients, food, meal recipes, potions, camping gear.</summary>
    public interface IItemIcon
    {
        string Id { get; }

        /// <summary>The picture shown beside its name, or null for none yet.</summary>
        Texture2D Icon { get; }

        /// <summary>For editor tooling that makes placeholder icons in code.</summary>
        void SetIcon(Texture2D icon);
    }

    /// <summary>
    /// Every item's icon by its id (ticket 152), for the screens and the HUD. Built from the game's content once; asked for an id the world
    /// uses, it finds the item's own icon: a rarity copy of a piece of gear (<c>id#Rare</c>) has its piece's, a cooked meal (<c>recipe@10</c>)
    /// its recipe's. <see cref="Draw"/> puts one beside a name with a frame in the item's rarity colour.
    /// </summary>
    public static class ItemIcons
    {
        private static readonly Dictionary<string, Texture2D> ById = new Dictionary<string, Texture2D>();
        private static GameContentAsset _builtFrom;

        /// <summary>The icons from <paramref name="content"/> (again only if it is another content asset).</summary>
        public static void Use(GameContentAsset content)
        {
            if (content == null || ReferenceEquals(content, _builtFrom)) return;
            _builtFrom = content;
            ById.Clear();
            void Add(IEnumerable<IItemIcon> items)
            {
                if (items == null) return;
                foreach (var item in items)
                    if (item != null && !string.IsNullOrEmpty(item.Id) && item.Icon != null) ById[item.Id] = item.Icon;
            }
            Add(content.Gear);
            Add(content.Materials);
            Add(content.Scrolls);
            Add(content.Foods);
            Add(content.MealRecipes);
            Add(content.Potions);
            Add(content.CampingGear);
        }

        /// <summary>The icon for an item id the world uses, or null if it has none.</summary>
        public static Texture2D For(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (ById.TryGetValue(id, out var icon)) return icon;
            var cut = id.IndexOfAny(new[] { '#', '@' }); // a rarity copy of gear, or a cooked meal
            return cut > 0 && ById.TryGetValue(id.Substring(0, cut), out icon) ? icon : null;
        }

        /// <summary>
        /// Draws <paramref name="id"/>'s icon in <paramref name="rect"/> inside a frame of <paramref name="frame"/> (a rarity's colour; null for a
        /// plain dark frame). Draws only the frame when the item has no icon, so rows stay lined up.
        /// </summary>
        public static void Draw(Rect rect, string id, Color? frame = null)
        {
            var previous = GUI.color;
            GUI.color = frame ?? new Color(0.25f, 0.25f, 0.28f, 1f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), Texture2D.whiteTexture);
            GUI.color = previous;
            var icon = For(id);
            if (icon != null) GUI.DrawTexture(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), icon, ScaleMode.ScaleToFit, true);
        }

        /// <summary>A GUILayout row: the icon, then <paramref name="text"/>, lined up with the text's middle.</summary>
        public static void LabelRow(string id, string text, GUIStyle style, float size = 22f, Color? frame = null)
        {
            GUILayout.BeginHorizontal();
            Layout(id, size, frame);
            GUILayout.Space(4f);
            GUILayout.Label(text, style, GUILayout.MinHeight(size));
            GUILayout.EndHorizontal();
        }

        /// <summary>The frame colour for gear: its rarity's (null for anything else).</summary>
        public static Color? Frame(Simulation.GearDefinition gear) => gear != null ? GearText.RarityColour(gear.Rarity) : (Color?)null;

        /// <summary>The same in a GUILayout row: a square of <paramref name="size"/> beside what follows.</summary>
        public static void Layout(string id, float size = 28f, Color? frame = null) =>
            Draw(GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size)), id, frame);
    }
}
