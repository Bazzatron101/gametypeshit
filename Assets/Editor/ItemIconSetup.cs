using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Placeholder icons for every item (ticket 152): a 64 × 64 picture drawn in code from simple shapes, chosen by what the item is (a blade,
    /// a bow, a staff, a helm, a scroll, an ore, a bottle...) and tinted by what it is made of or does (fire red, holy gold, magic blue). Each
    /// is saved as <c>Assets/Art/Icons/&lt;Kind&gt;/&lt;Name&gt;_AI.png</c>, labelled "AI" (a placeholder to replace), and set as its asset's
    /// icon. Running it again redraws the placeholders, but an icon put in by hand (any picture without the AI label) is never replaced.
    /// Refresh Content runs it.
    /// </summary>
    public static class ItemIconSetup
    {
        public const string Folder = "Assets/Art/Icons";
        public const string AiLabel = "AI";
        private const int Size = 64;

        [MenuItem("Hunter System/Content/Make Placeholder Item Icons")]
        public static void SetUpFromMenu()
        {
            var content = AssetDatabase.FindAssets("t:GameContentAsset").Select(g => AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            Debug.Log($"Item icons: {SetUp(content)} placeholder icon(s) made in {Folder} (labelled {AiLabel}).");
        }

        /// <summary>Draws and sets a placeholder icon for every item in <paramref name="content"/> without a hand-made one. Returns how many.</summary>
        public static int SetUp(GameContentAsset content)
        {
            if (content == null) return 0;
            var made = 0;
            var ingredientIds = new HashSet<string>(content.Materials.Where(m => m != null && m.IsIngredient).Select(m => m.Id));
            foreach (var gear in content.Gear.Where(g => g != null)) made += Make(gear, "Gear", GearShape(gear));
            foreach (var m in content.Materials.Where(m => m != null)) made += Make(m, ingredientIds.Contains(m.Id) ? "Ingredients" : "Materials", MaterialShape(m.Id, ingredientIds.Contains(m.Id)));
            foreach (var s in content.Scrolls.Where(s => s != null)) made += Make(s, "Scrolls", Scroll(Hue(s.Id)));
            foreach (var f in content.Foods.Where(f => f != null)) made += Make(f, "Food", Bowl(new Color(0.85f, 0.7f, 0.45f), new Color(0.75f, 0.55f, 0.35f)));
            foreach (var r in content.MealRecipes.Where(r => r != null)) made += Make(r, "Meals", Bowl(new Color(0.95f, 0.55f, 0.3f), Hue(r.Id, 0.55f, 0.85f)));
            foreach (var p in content.Potions.Where(p => p != null)) made += Make(p, "Potions", Bottle(new Color(0.3f, 0.55f, 1f)));
            foreach (var k in content.CampingGear.Where(k => k != null)) made += Make(k, "CampingGear", Tent(k.Id));
            AssetDatabase.SaveAssets();
            return made;
        }

        // --- Saving ------------------------------------------------------------------------------------

        private static int Make(ScriptableObject asset, string kind, List<Layer> layers)
        {
            var item = (IItemIcon)asset;
            if (item.Icon != null && !AssetDatabase.GetLabels(item.Icon).Contains(AiLabel)) return 0; // drawn by hand: leave it
            var folder = $"{Folder}/{kind}";
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "Icons");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Folder, kind);
            var path = $"{folder}/{Pascal(item.Id)}_AI.png";
            File.WriteAllBytes(path, Render(layers));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.GUI;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            AssetDatabase.SetLabels(texture, new[] { AiLabel });
            item.SetIcon(texture);
            EditorUtility.SetDirty(asset);
            return 1;
        }

        private static string Pascal(string id) => string.Concat(id.Split('-', '_', ' ').Where(w => w.Length > 0).Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));

        // --- Drawing: shapes as distances, in a 0..1 square with y up ----------------------------------

        private delegate float Shape(Vector2 p);

        private sealed class Layer
        {
            public Shape Shape;
            public Color Colour;
        }

        private static Layer L(Shape shape, Color colour) => new Layer { Shape = shape, Colour = colour };

        private const float Outline = 0.035f; // a dark edge round everything, for reading on any panel

        private static byte[] Render(List<Layer> layers)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixel = 1f / Size;
            var pixels = new Color[Size * Size];
            for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                var p = new Vector2((x + 0.5f) * pixel, (y + 0.5f) * pixel);
                var c = new Color(0f, 0f, 0f, 0f);
                // The outline of everything first, then each fill in order.
                var edge = layers.Min(l => l.Shape(p)) - Outline;
                c = Over(c, new Color(0.05f, 0.05f, 0.07f, 0.9f), Coverage(edge, pixel));
                foreach (var layer in layers) c = Over(c, layer.Colour, Coverage(layer.Shape(p), pixel));
                pixels[y * Size + x] = c;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            var png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }

        private static float Coverage(float distance, float pixel) => Mathf.Clamp01(0.5f - distance / pixel);

        private static Color Over(Color under, Color over, float coverage)
        {
            var a = over.a * coverage;
            var outA = a + under.a * (1f - a);
            if (outA <= 1e-5f) return new Color(0f, 0f, 0f, 0f);
            var rgb = (new Vector3(over.r, over.g, over.b) * a + new Vector3(under.r, under.g, under.b) * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        private static Shape Circle(float x, float y, float r) => p => (p - new Vector2(x, y)).magnitude - r;

        private static Shape Capsule(float ax, float ay, float bx, float by, float r) => p =>
        {
            var a = new Vector2(ax, ay);
            var ab = new Vector2(bx, by) - a;
            var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (p - (a + ab * t)).magnitude - r;
        };

        private static Shape Box(float cx, float cy, float hw, float hh, float round = 0f) => p =>
        {
            var d = new Vector2(Mathf.Abs(p.x - cx) - hw + round, Mathf.Abs(p.y - cy) - hh + round);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
        };

        private static Shape Poly(params float[] xy) => p =>
        {
            var n = xy.Length / 2;
            var best = float.MaxValue;
            var inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                var a = new Vector2(xy[i * 2], xy[i * 2 + 1]);
                var b = new Vector2(xy[j * 2], xy[j * 2 + 1]);
                var ab = b - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -best : best;
        };

        private static Shape Ring(float x, float y, float r, float thickness, float fromDeg, float toDeg) => p =>
        {
            var d = p - new Vector2(x, y);
            var angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            if (angle < fromDeg) angle += 360f;
            if (angle >= fromDeg && angle <= toDeg) return Mathf.Abs(d.magnitude - r) - thickness;
            var a = new Vector2(Mathf.Cos(fromDeg * Mathf.Deg2Rad), Mathf.Sin(fromDeg * Mathf.Deg2Rad)) * r;
            var b = new Vector2(Mathf.Cos(toDeg * Mathf.Deg2Rad), Mathf.Sin(toDeg * Mathf.Deg2Rad)) * r;
            return Mathf.Min((d - a).magnitude, (d - b).magnitude) - thickness;
        };

        private static Shape Minus(Shape a, Shape b) => p => Mathf.Max(a(p), -b(p));

        // --- Colours -----------------------------------------------------------------------------------

        private static readonly Color Steel = new Color(0.78f, 0.80f, 0.85f);
        private static readonly Color Wood = new Color(0.55f, 0.37f, 0.2f);
        private static readonly Color Leather = new Color(0.5f, 0.32f, 0.18f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

        /// <summary>A colour from an id, the same every time: for things with no colour of their own.</summary>
        private static Color Hue(string id, float saturation = 0.55f, float value = 0.9f)
        {
            uint h = 2166136261;
            foreach (var ch in id) h = (h ^ ch) * 16777619;
            return Color.HSVToRGB((h % 360) / 360f, saturation, value);
        }

        private static Color GearTint(GearDefinition gear)
        {
            if (gear.HasTag("fire")) return new Color(0.95f, 0.38f, 0.15f);
            if (gear.HasTag("holy")) return Gold;
            if (gear.HasTag("summon")) return new Color(0.4f, 0.85f, 0.5f);
            if (gear.HasTag("magic")) return new Color(0.45f, 0.6f, 1f);
            if (gear.Id.StartsWith("nightweave")) return new Color(0.45f, 0.35f, 0.6f);
            if (gear.Id.StartsWith("wayfarer")) return Leather;
            return Steel;
        }

        // --- What each kind looks like -------------------------------------------------------------------

        private static List<Layer> GearShape(GearDefinitionAsset asset)
        {
            var gear = asset.ToDefinition(new Dictionary<GearDefinitionAsset, GearDefinition>());
            var tint = GearTint(gear);
            var id = gear.Id;
            switch (gear.Slot)
            {
                case GearSlot.Weapon:
                    if (gear.HasTag("projectile") && gear.HasTag("physical")) return Bow(tint);
                    if (id.Contains("knuckle") || id.Contains("wrap")) return Fist(tint);
                    if (gear.HasTag("melee")) return Blade(tint);
                    return Staff(tint);
                case GearSlot.Head: return Helm(tint);
                case GearSlot.Body: return Chest(tint);
                case GearSlot.Hands: return Glove(tint);
                case GearSlot.Feet: return Boot(tint);
                default: return Amulet(tint);
            }
        }

        private static List<Layer> Blade(Color tint) => new List<Layer>
        {
            L(Capsule(0.36f, 0.36f, 0.82f, 0.82f, 0.075f), Color.Lerp(Steel, tint, 0.35f)),
            L(Capsule(0.22f, 0.42f, 0.42f, 0.22f, 0.05f), Gold),
            L(Capsule(0.18f, 0.18f, 0.3f, 0.3f, 0.05f), Leather),
            L(Circle(0.15f, 0.15f, 0.055f), Gold),
        };

        private static List<Layer> Bow(Color tint) => new List<Layer>
        {
            L(Capsule(0.3f, 0.12f, 0.3f, 0.88f, 0.012f), new Color(0.92f, 0.9f, 0.82f)),
            L(Ring(0.25f, 0.5f, 0.42f, 0.05f, -62f, 62f), Color.Lerp(Wood, tint, 0.2f)),
            L(Capsule(0.12f, 0.5f, 0.88f, 0.5f, 0.02f), Steel),
            L(Poly(0.92f, 0.5f, 0.8f, 0.57f, 0.8f, 0.43f), Steel),
        };

        private static List<Layer> Staff(Color tint) => new List<Layer>
        {
            L(Capsule(0.2f, 0.12f, 0.66f, 0.7f, 0.045f), Wood),
            L(Circle(0.72f, 0.76f, 0.15f), tint),
            L(Circle(0.67f, 0.81f, 0.05f), Color.Lerp(tint, Color.white, 0.6f)),
        };

        private static List<Layer> Fist(Color tint) => new List<Layer>
        {
            L(Box(0.5f, 0.42f, 0.25f, 0.2f, 0.08f), Leather),
            L(Circle(0.32f, 0.66f, 0.08f), Color.Lerp(Steel, tint, 0.3f)),
            L(Circle(0.45f, 0.69f, 0.08f), Color.Lerp(Steel, tint, 0.3f)),
            L(Circle(0.58f, 0.69f, 0.08f), Color.Lerp(Steel, tint, 0.3f)),
            L(Circle(0.71f, 0.66f, 0.08f), Color.Lerp(Steel, tint, 0.3f)),
        };

        private static List<Layer> Helm(Color tint) => new List<Layer>
        {
            L(Minus(Circle(0.5f, 0.42f, 0.34f), Box(0.5f, 0.15f, 0.5f, 0.27f)), tint),
            L(Box(0.5f, 0.45f, 0.36f, 0.06f, 0.02f), Color.Lerp(tint, Color.black, 0.3f)),
            L(Box(0.5f, 0.32f, 0.2f, 0.025f), new Color(0.1f, 0.1f, 0.12f)),
        };

        private static List<Layer> Chest(Color tint) => new List<Layer>
        {
            L(Minus(Poly(0.18f, 0.78f, 0.38f, 0.86f, 0.62f, 0.86f, 0.82f, 0.78f, 0.76f, 0.14f, 0.24f, 0.14f), Circle(0.5f, 0.88f, 0.12f)), tint),
            L(Capsule(0.5f, 0.7f, 0.5f, 0.22f, 0.025f), Color.Lerp(tint, Color.black, 0.35f)),
        };

        private static List<Layer> Glove(Color tint) => new List<Layer>
        {
            L(Box(0.5f, 0.32f, 0.2f, 0.18f, 0.06f), tint),
            L(Capsule(0.36f, 0.5f, 0.36f, 0.76f, 0.05f), tint),
            L(Capsule(0.47f, 0.5f, 0.47f, 0.82f, 0.05f), tint),
            L(Capsule(0.58f, 0.5f, 0.58f, 0.8f, 0.05f), tint),
            L(Capsule(0.68f, 0.45f, 0.78f, 0.6f, 0.05f), tint),
            L(Box(0.5f, 0.14f, 0.21f, 0.05f, 0.02f), Color.Lerp(tint, Color.black, 0.35f)),
        };

        private static List<Layer> Boot(Color tint) => new List<Layer>
        {
            L(Poly(0.32f, 0.86f, 0.56f, 0.86f, 0.56f, 0.38f, 0.84f, 0.3f, 0.86f, 0.14f, 0.3f, 0.14f), tint),
            L(Box(0.58f, 0.16f, 0.29f, 0.03f), Color.Lerp(tint, Color.black, 0.45f)),
        };

        private static List<Layer> Amulet(Color tint) => new List<Layer>
        {
            L(Ring(0.5f, 0.42f, 0.32f, 0.02f, 25f, 155f), Gold), // the chain, over the top
            L(Circle(0.5f, 0.3f, 0.16f), tint),
            L(Circle(0.45f, 0.35f, 0.05f), Color.Lerp(tint, Color.white, 0.6f)),
        };

        private static List<Layer> Scroll(Color seal) => new List<Layer>
        {
            L(Box(0.5f, 0.5f, 0.26f, 0.3f), new Color(0.93f, 0.86f, 0.68f)),
            L(Capsule(0.2f, 0.82f, 0.8f, 0.82f, 0.06f), new Color(0.8f, 0.7f, 0.5f)),
            L(Capsule(0.2f, 0.18f, 0.8f, 0.18f, 0.06f), new Color(0.8f, 0.7f, 0.5f)),
            L(Box(0.5f, 0.62f, 0.16f, 0.015f), new Color(0.5f, 0.42f, 0.3f)),
            L(Box(0.5f, 0.52f, 0.16f, 0.015f), new Color(0.5f, 0.42f, 0.3f)),
            L(Circle(0.5f, 0.35f, 0.08f), seal),
        };

        private static List<Layer> Bowl(Color food, Color garnish) => new List<Layer>
        {
            L(Circle(0.5f, 0.52f, 0.24f), food),
            L(Circle(0.42f, 0.6f, 0.06f), garnish),
            L(Minus(Circle(0.5f, 0.5f, 0.36f), Box(0.5f, 0.86f, 0.5f, 0.36f)), new Color(0.6f, 0.4f, 0.25f)),
        };

        private static List<Layer> Bottle(Color liquid) => new List<Layer>
        {
            L(Box(0.5f, 0.78f, 0.07f, 0.1f), new Color(0.75f, 0.85f, 0.9f)),
            L(Box(0.5f, 0.9f, 0.08f, 0.04f, 0.01f), Wood),
            L(Circle(0.5f, 0.4f, 0.27f), new Color(0.75f, 0.85f, 0.9f)),
            L(Minus(Circle(0.5f, 0.4f, 0.23f), Box(0.5f, 0.75f, 0.5f, 0.3f)), liquid),
            L(Circle(0.4f, 0.48f, 0.045f), new Color(1f, 1f, 1f, 0.8f)),
        };

        private static List<Layer> Tent(string id)
        {
            var cloth = id.Contains("fine") ? new Color(0.35f, 0.55f, 0.85f) : id.Contains("worn") ? new Color(0.55f, 0.5f, 0.4f) : new Color(0.4f, 0.65f, 0.4f);
            return new List<Layer>
            {
                L(Poly(0.5f, 0.86f, 0.9f, 0.16f, 0.1f, 0.16f), cloth),
                L(Poly(0.5f, 0.62f, 0.64f, 0.16f, 0.36f, 0.16f), Color.Lerp(cloth, Color.black, 0.55f)),
                L(Capsule(0.5f, 0.86f, 0.5f, 0.95f, 0.02f), Wood),
            };
        }

        private static List<Layer> MaterialShape(string id, bool ingredient)
        {
            bool Has(params string[] words) => words.Any(w => id.Contains(w));
            if (Has("ore", "stone", "granite")) // a rock
            {
                var rock = Has("steel") ? new Color(0.55f, 0.62f, 0.75f) : Has("iron") ? new Color(0.62f, 0.45f, 0.35f) : new Color(0.6f, 0.6f, 0.58f);
                return new List<Layer> { L(Poly(0.2f, 0.3f, 0.34f, 0.74f, 0.62f, 0.82f, 0.84f, 0.56f, 0.76f, 0.2f, 0.4f, 0.14f), rock), L(Circle(0.42f, 0.55f, 0.06f), Color.Lerp(rock, Color.white, 0.5f)) };
            }
            if (Has("wood")) return new List<Layer> { L(Capsule(0.2f, 0.3f, 0.8f, 0.7f, 0.16f), Wood), L(Circle(0.8f, 0.7f, 0.1f), new Color(0.8f, 0.65f, 0.45f)) };
            if (Has("hide", "pelt", "fibre", "silk"))
            {
                var hide = Has("silk") ? new Color(0.92f, 0.9f, 0.95f) : Has("fibre") ? new Color(0.75f, 0.7f, 0.45f) : Has("wolf") ? new Color(0.55f, 0.55f, 0.58f) : Leather;
                return new List<Layer> { L(Poly(0.2f, 0.75f, 0.45f, 0.85f, 0.8f, 0.78f, 0.86f, 0.35f, 0.6f, 0.15f, 0.25f, 0.22f, 0.14f, 0.5f), hide) };
            }
            if (Has("flour", "rice", "salt")) // a sack
                return new List<Layer> { L(Box(0.5f, 0.4f, 0.26f, 0.26f, 0.1f), new Color(0.88f, 0.82f, 0.68f)), L(Poly(0.38f, 0.66f, 0.62f, 0.66f, 0.56f, 0.8f, 0.44f, 0.8f), new Color(0.8f, 0.72f, 0.55f)), L(Box(0.5f, 0.66f, 0.13f, 0.025f), Leather) };
            if (Has("oil")) return Bottle(new Color(0.75f, 0.75f, 0.25f));
            if (ingredient) // a fruit or leaf: round, with a leaf
            {
                var fruit = Has("lemon") ? new Color(0.98f, 0.9f, 0.3f) : Has("orange") ? new Color(0.95f, 0.45f, 0.15f) : Has("olive", "caper") ? new Color(0.45f, 0.55f, 0.2f)
                    : Has("herb", "fennel") ? new Color(0.35f, 0.7f, 0.3f) : Has("fish") ? new Color(0.9f, 0.6f, 0.55f) : Has("meat") ? new Color(0.75f, 0.3f, 0.3f)
                    : Has("pepper") ? new Color(0.9f, 0.2f, 0.1f) : Hue(id, 0.6f, 0.85f);
                return new List<Layer> { L(Circle(0.5f, 0.45f, 0.27f), fruit), L(Capsule(0.52f, 0.72f, 0.7f, 0.85f, 0.05f), new Color(0.3f, 0.6f, 0.25f)), L(Circle(0.42f, 0.55f, 0.06f), Color.Lerp(fruit, Color.white, 0.5f)) };
            }
            // Anything else from a beast or a gate: a gem-like oddity in its own colour.
            var odd = Has("dragon") ? new Color(0.85f, 0.25f, 0.15f) : Has("pearl", "bone", "tusk") ? new Color(0.92f, 0.9f, 0.85f) : Has("scale") ? new Color(0.3f, 0.7f, 0.7f)
                : Has("ichor") ? new Color(0.5f, 0.6f, 0.25f) : Has("moon") ? new Color(0.75f, 0.8f, 1f) : Hue(id);
            return new List<Layer> { L(Poly(0.5f, 0.88f, 0.82f, 0.55f, 0.5f, 0.12f, 0.18f, 0.55f), odd), L(Poly(0.5f, 0.88f, 0.62f, 0.55f, 0.5f, 0.4f, 0.38f, 0.55f), Color.Lerp(odd, Color.white, 0.45f)) };
        }
    }
}
