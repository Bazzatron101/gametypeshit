using System;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// What a <see cref="PlayerAction"/> does (ticket 147). Each kind goes straight to its own rule; the numbers are its wire
    /// value, so add new kinds at the end and never renumber one.
    /// </summary>
    public enum ActionKind : byte
    {
        None = 0,

        /// <summary>At a store: sell one duplicate or a stack of a material (ticket 22, 127). <see cref="PlayerAction.Id"/>: the item.</summary>
        Sell = 1,

        /// <summary>At a store: buy one (food, a camping kit, a potion, an ingredient; tickets 119, 133, 142). Id: the item.</summary>
        Buy = 2,

        /// <summary>At a store that repairs: mend a camping kit (ticket 119). <see cref="PlayerAction.Number"/>: the kit's place in the list, or -1 for all.</summary>
        Repair = 3,

        /// <summary>Drink a mana potion (ticket 142).</summary>
        Drink = 4,

        /// <summary>Mine the ore vein in reach (ticket 129).</summary>
        Mine = 5,

        /// <summary>Gather at the spot in reach (ticket 128).</summary>
        Gather = 6,

        /// <summary>At a chest: put one in (ticket 144). Id: the material or gear.</summary>
        Store = 7,

        /// <summary>At a chest: put the whole stack in. Id: the material.</summary>
        StoreAll = 8,

        /// <summary>At a chest: take one out. Id: the material or gear.</summary>
        Take = 9,

        /// <summary>At a chest: take the whole stack out. Id: the material.</summary>
        TakeAll = 10,

        /// <summary>Read a scroll and learn its skill (ticket 113). Id: the scroll.</summary>
        ReadScroll = 11,

        /// <summary>Give a scroll to another hunter (ticket 113). Id: the scroll; Number: the player it goes to.</summary>
        GiveScroll = 12,

        /// <summary>At a scribe: fuse two scrolls with a catalyst (ticket 132). Id and <see cref="PlayerAction.Id2"/>: the scrolls; <see cref="PlayerAction.Id3"/>: the catalyst.</summary>
        Fuse = 13,

        /// <summary>At a kitchen: cook a recipe (ticket 134). Id: the recipe.</summary>
        Cook = 14,

        /// <summary>At a kitchen: buy a recipe from the keeper (ticket 134). Id: the recipe.</summary>
        LearnRecipe = 15,

        /// <summary>Choose a meal at a gate's entrance or a camp (ticket 135). Id: the meal, or null to skip.</summary>
        MealVote = 16,

        /// <summary>At the stairs: camp (Number 1) or push on (Number 0) (ticket 120).</summary>
        CampVote = 17,

        /// <summary>At an anvil: forge a recipe yourself (tickets 130, 146). Id: the recipe; Number: the forge score, 0 to 100.</summary>
        Craft = 18,

        /// <summary>At an anvil: pay the smith to make it (ticket 131). Id: the recipe; Number: the <see cref="Rarity"/>.</summary>
        Smith = 19,

        /// <summary>Read the recipe page in reach (ticket 145). Id: the page.</summary>
        ReadPage = 20,

        /// <summary>Open the chest in reach (ticket 76). Number: its room; <see cref="PlayerAction.Number2"/>: its place in the room.</summary>
        OpenChest = 21,

        /// <summary>At a store: sell a whole stack of a material (ticket 127). Id: the material.</summary>
        SellAll = 22,

        /// <summary>Choose the coat of the hunter's horse, once (ticket 156). <see cref="PlayerAction.Number"/>: the coat, from 1.</summary>
        HorseCoat = 23,

        /// <summary>Offer the wild pet in reach its food (ticket 157). Id: the wild pet.</summary>
        Tame = 24,

        /// <summary>Bring a pet out, or put it away (ticket 157). Id: the pet, or null to put away.</summary>
        SetPet = 25,

        /// <summary>Take a side quest, or hand in its errand (ticket 161). Id: the quest. At its giver or the board.</summary>
        SideQuest = 26,

        /// <summary>Mark yourself ready to sail on a ferry, or take it back (ticket 125). Id: the ferry. At either end of it.</summary>
        Ferry = 27,

        /// <summary>At a business: buy one of its wares (ticket 172). Id: the item.</summary>
        BuyWare = 28,
    }

    /// <summary>
    /// One thing a player does at a store, a chest, an anvil, a camp and so on (ticket 147): a <see cref="Kind"/> and its
    /// arguments. A <see cref="PlayerCommand"/> carries at most one a tick. Build them with the named makers
    /// (<see cref="Sell"/>, <see cref="Craft"/>...), which say what each kind's arguments are.
    /// </summary>
    public readonly struct PlayerAction : IEquatable<PlayerAction>
    {
        public static readonly PlayerAction None = default;

        /// <summary>The last kind there is: the host refuses a command naming any other (ADR 0004, untrusted input).</summary>
        public const ActionKind LastKind = ActionKind.BuyWare;

        public readonly ActionKind Kind;
        public readonly string Id, Id2, Id3;
        public readonly int Number, Number2;

        public PlayerAction(ActionKind kind, string id = null, string id2 = null, string id3 = null, int number = 0, int number2 = 0)
        {
            Kind = kind;
            Id = id;
            Id2 = id2;
            Id3 = id3;
            Number = number;
            Number2 = number2;
        }

        public bool IsNone => Kind == ActionKind.None;

        public static bool IsKnown(ActionKind kind) => kind <= LastKind;

        public static PlayerAction Sell(string itemId) => new PlayerAction(ActionKind.Sell, itemId);
        public static PlayerAction SellAll(string materialId) => new PlayerAction(ActionKind.SellAll, materialId);
        public static PlayerAction Buy(string itemId) => new PlayerAction(ActionKind.Buy, itemId);
        public static PlayerAction Repair(int kit) => new PlayerAction(ActionKind.Repair, number: kit);
        public static PlayerAction RepairAll() => new PlayerAction(ActionKind.Repair, number: -1);
        public static PlayerAction Drink() => new PlayerAction(ActionKind.Drink);
        public static PlayerAction Mine() => new PlayerAction(ActionKind.Mine);
        public static PlayerAction Gather() => new PlayerAction(ActionKind.Gather);
        public static PlayerAction Store(string id) => new PlayerAction(ActionKind.Store, id);
        public static PlayerAction StoreAll(string id) => new PlayerAction(ActionKind.StoreAll, id);
        public static PlayerAction Take(string id) => new PlayerAction(ActionKind.Take, id);
        public static PlayerAction TakeAll(string id) => new PlayerAction(ActionKind.TakeAll, id);
        public static PlayerAction ReadScroll(string scrollId) => new PlayerAction(ActionKind.ReadScroll, scrollId);
        public static PlayerAction GiveScroll(PlayerId to, string scrollId) => new PlayerAction(ActionKind.GiveScroll, scrollId, number: to.Value);
        public static PlayerAction Fuse(string scrollA, string scrollB, string catalyst) => new PlayerAction(ActionKind.Fuse, scrollA, scrollB, catalyst);
        public static PlayerAction Cook(string recipeId) => new PlayerAction(ActionKind.Cook, recipeId);
        public static PlayerAction LearnRecipe(string recipeId) => new PlayerAction(ActionKind.LearnRecipe, recipeId);

        /// <summary>Choose <paramref name="mealId"/>, or null to eat nothing.</summary>
        public static PlayerAction MealVote(string mealId) => new PlayerAction(ActionKind.MealVote, mealId);

        public static PlayerAction CampVote(bool camp) => new PlayerAction(ActionKind.CampVote, number: camp ? 1 : 0);
        public static PlayerAction Craft(string recipeId, int score) => new PlayerAction(ActionKind.Craft, recipeId, number: score);
        public static PlayerAction Smith(string recipeId, Rarity rarity) => new PlayerAction(ActionKind.Smith, recipeId, number: (int)rarity);
        public static PlayerAction ReadPage(string pageId) => new PlayerAction(ActionKind.ReadPage, pageId);
        public static PlayerAction ChooseHorseCoat(int coat) => new PlayerAction(ActionKind.HorseCoat, number: coat);
        public static PlayerAction Tame(string wildPetId) => new PlayerAction(ActionKind.Tame, wildPetId);
        public static PlayerAction SetPet(string petId) => new PlayerAction(ActionKind.SetPet, petId);
        public static PlayerAction SideQuest(string questId) => new PlayerAction(ActionKind.SideQuest, questId);
        public static PlayerAction Ferry(string ferryId) => new PlayerAction(ActionKind.Ferry, ferryId);
        public static PlayerAction BuyWare(string itemId) => new PlayerAction(ActionKind.BuyWare, itemId);
        public static PlayerAction OpenChest(int room, int index) => new PlayerAction(ActionKind.OpenChest, number: room, number2: index);

        public bool Equals(PlayerAction other) =>
            Kind == other.Kind && Id == other.Id && Id2 == other.Id2 && Id3 == other.Id3 && Number == other.Number && Number2 == other.Number2;

        public override bool Equals(object obj) => obj is PlayerAction other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, Id, Id2, Id3, Number, Number2);
        public static bool operator ==(PlayerAction a, PlayerAction b) => a.Equals(b);
        public static bool operator !=(PlayerAction a, PlayerAction b) => !a.Equals(b);

        public override string ToString() => IsNone ? "no action" : $"{Kind}({Id}, {Id2}, {Id3}, {Number}, {Number2})";
    }
}
