using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// A store's menu (ticket 22). Walk up to a store and press E: it lists your duplicates with
    /// what this store pays for each, and sells one per click. Selling goes to the simulation as a
    /// command, like any input, so the host decides.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button;
        private Vector2 _scroll;
        private Vector2 _waresScroll;
        private string _refusal;
        private float _refusalUntil;

        /// <summary>True while the menu is open (for tests).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>The store the local player stands at, or null.</summary>
        public ShopDefinition InReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.ShopInReach(me.Value);
            }
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (IsOpen && InReach == null) SetOpen(false); // walked away, or went into a gate
            if (_runner != null && _runner.LocalPlayerId.HasValue)
                foreach (var e in _runner.FrameEvents)
                    if (e is PurchaseRefused refused && refused.Player == _runner.LocalPlayerId.Value) { _refusal = refused.Message; _refusalUntil = Time.time + 4f; } // ticket 172
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return; // a story scene has the screen and the keys
            if (keyboard.eKey.wasPressedThisFrame && (IsOpen || InReach != null)) SetOpen(!IsOpen);
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Asks for one thing at the store in reach: a sale, a purchase or a repair.</summary>
        public void Act(PlayerAction action)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, action);
        }

        /// <summary>Sells one duplicate of <paramref name="itemId"/> at the store in reach.</summary>
        public void Sell(string itemId) => Act(PlayerAction.Sell(itemId));

        /// <summary>Buys one of a business's wares (ticket 172).</summary>
        public void BuyWare(string itemId) => Act(PlayerAction.BuyWare(itemId));

        /// <summary>Why the last purchase was refused, while it is still shown (tests).</summary>
        public string Refusal => Time.time < _refusalUntil ? _refusal : null;

        /// <summary>An item's name and how many the player has, for the wares list.</summary>
        private static string WareName(SimulationWorld world, PlayerId me, string id)
        {
            var name = world.LootById(id)?.Name ?? world.PotionById(id)?.Name ?? world.FoodById(id)?.Name ?? world.CampingGearById(id)?.Name ?? id;
            var have = world.MaterialById(id) != null ? world.MaterialCount(me, id) : world.PotionById(id) != null ? world.PotionCount(me, id) : world.FoodById(id) != null ? world.FoodCount(me, id) : world.HasGear(me, id) ? 1 : 0;
            return have > 0 ? $"{name}   you have {have}" : name;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var shop = InReach;
            if (shop == null) return;
            EnsureStyles();
            if (!IsOpen)
            {
                GUI.Label(new Rect(0, UiScale.Height - 150, UiScale.Width, 24), $"Press E to trade at the {shop.Name}", _title);
                return;
            }

            var world = _runner.World;
            var me = world.GetPlayer(_runner.LocalPlayerId.Value);
            var area = new Rect(UiScale.Width / 2f - 260, UiScale.Height / 2f - 210, 520, 420);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(shop.Name.ToUpperInvariant(), _title);
            GUILayout.Label(shop.Business ? $"Sells at {shop.BuyPercent}% of an item's value; pays {shop.SellPercent}%.   Your gold: {me.Gold}" : $"Pays {shop.SellPercent}% of an item's value.   Your gold: {me.Gold}", _label);
            GUILayout.Space(8);

            if (shop.Business) // its own wares (ticket 172)
            {
                if (!world.ShopIsOpen(shop)) GUILayout.Label("The shutters are down: it opens in the morning.", _label);
                else
                {
                    GUILayout.Label("For sale", _label);
                    _waresScroll = GUILayout.BeginScrollView(_waresScroll, GUILayout.Height(Mathf.Min(150f, 30f * shop.Wares.Count + 6f)));
                    foreach (var id in shop.Wares)
                    {
                        var price = world.WarePrice(shop, id);
                        if (price < 0) continue;
                        GUILayout.BeginHorizontal();
                        ItemIcons.Layout(id, 26f);
                        GUILayout.Label(WareName(world, me.Id, id), _label, GUILayout.Width(300));
                        GUI.enabled = me.Gold >= price;
                        if (GUILayout.Button($"Buy for {price} gold", _button, GUILayout.Height(26))) BuyWare(id);
                        GUI.enabled = true;
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndScrollView();
                }
                if (Refusal != null) GUILayout.Label(Refusal, _title);
                GUILayout.Space(6);
            }

            if (shop.Stock.Count > 0) // potions for sale (ticket 142)
            {
                GUILayout.Label("For sale", _label);
                foreach (var id in shop.Stock)
                {
                    var potion = world.PotionById(id);
                    if (potion == null) continue;
                    GUILayout.BeginHorizontal();
                    ItemIcons.Layout(id, 26f); // ticket 152
                    GUILayout.Label($"{potion.Name}  (restores {potion.ManaPercent}% mana)   you have {world.PotionCount(me.Id, id)}", _label, GUILayout.Width(360));
                    GUI.enabled = me.Gold >= potion.Price;
                    if (GUILayout.Button($"Buy for {potion.Price} gold", _button, GUILayout.Height(26))) Act(PlayerAction.Buy(id));
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(6);
            }
            foreach (var id in shop.Stock) // ingredients (ticket 133)
            {
                var ingredient = world.MaterialById(id);
                if (ingredient == null || !ingredient.IsIngredient) continue;
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(id, 26f);
                GUILayout.Label($"{ingredient.Name}   you have {world.MaterialCount(me.Id, id)}", _label, GUILayout.Width(360));
                GUI.enabled = me.Gold >= ingredient.Price;
                if (GUILayout.Button($"Buy for {ingredient.Price} gold", _button, GUILayout.Height(26))) Act(PlayerAction.Buy(id));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            foreach (var id in shop.Stock) // food and camping gear (ticket 119)
            {
                var food = world.FoodById(id);
                var kit = world.CampingGearById(id);
                if (food == null && kit == null) continue;
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(id, 26f);
                var price = food?.Price ?? kit.Price;
                GUILayout.Label(food != null ? $"{food.Name}  ({food.Rations} ration{(food.Rations == 1 ? "" : "s")})   you have {world.FoodCount(me.Id, id)}" : $"{kit.Name}  (wears {kit.WearPerCamp} a camp)", _label, GUILayout.Width(360));
                GUI.enabled = me.Gold >= price;
                if (GUILayout.Button($"Buy for {price} gold", _button, GUILayout.Height(26))) Act(PlayerAction.Buy(id));
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (shop.Repairs)
                for (var k = 0; k < me.CampKits.Count; k++)
                {
                    var cost = world.RepairCost(me.Id, k);
                    if (cost <= 0) continue;
                    var index = k;
                    GUILayout.BeginHorizontal();
                    ItemIcons.Layout(me.CampKits[k].Id, 26f);
                    GUILayout.Label($"{world.CampingGearById(me.CampKits[k].Id)?.Name} at {me.CampKits[k].Condition}%", _label, GUILayout.Width(360));
                    GUI.enabled = me.Gold >= cost;
                    if (GUILayout.Button($"Repair for {cost} gold", _button, GUILayout.Height(26))) Act(PlayerAction.Repair(index));
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            var owned = me.Duplicates.GroupBy(d => d.Id).ToList();
            if (me.Materials.Count > 0)
            {
                GUILayout.Label("Materials", _label);
                foreach (var pair in me.Materials.OrderBy(m => m.Key))
                {
                    var material = world.MaterialById(pair.Key);
                    if (material == null) continue;
                    GUILayout.BeginHorizontal();
                    ItemIcons.Layout(material.Id, 26f);
                    GUILayout.Label($"{material.Name}  x{pair.Value}", _label, GUILayout.Width(200));
                    if (GUILayout.Button($"Sell one ({world.SellPrice(shop, material.Id)})", _button, GUILayout.Height(26))) Sell(material.Id);
                    if (pair.Value > 1 && GUILayout.Button($"Sell all ({world.SellPrice(shop, material.Id) * pair.Value})", _button, GUILayout.Height(26))) Act(PlayerAction.SellAll(material.Id));
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(6);
            }
            if (owned.Count == 0 && me.Materials.Count == 0)
            {
                GUILayout.Label("You have nothing to sell. Once you own every reward a gate offers, each clear gives a duplicate to sell here.", _label);
            }
            else
            {
                _scroll = GUILayout.BeginScrollView(_scroll);
                foreach (var group in owned)
                {
                    var item = group.First();
                    GUILayout.BeginHorizontal();
                    ItemIcons.Layout(item.Id, 26f, item is GearDefinition gear ? ItemIcons.Frame(gear) : (Color?)null);
                    GUILayout.Label($"{item.Name}  x{group.Count()}", _label, GUILayout.Width(260));
                    if (GUILayout.Button($"Sell for {world.SellPrice(shop, item.Id)} gold", _button, GUILayout.Height(26))) Sell(item.Id);
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }

            GUILayout.FlexibleSpace();
            if (world.Shops.Any(s => s.SellPercent > shop.SellPercent)) GUILayout.Label("Other stores pay more.", _label);
            if (!shop.Business && shop.Stock.Count == 0) GUILayout.Label("This store only buys. The town's shops sell.", _label);
            GUILayout.Label("[E] or [Esc] to close", _label);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        }
    }
}
