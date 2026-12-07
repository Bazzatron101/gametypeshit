namespace HunterSystem.Simulation
{
    public sealed partial class SimulationWorld
    {
        /// <summary>
        /// One player's action this tick (ticket 147), sent straight to its rule. Each rule checks for itself that the
        /// player is where it can be done (at a store, a chest, an anvil...) and ignores it otherwise.
        /// </summary>
        private void DoAction(Player player, PlayerAction action, int tick)
        {
            switch (action.Kind)
            {
                case ActionKind.Tame: TryTame(player, action.Id, tick); break;
                case ActionKind.Ferry: TryBoardFerry(player, action.Id); break;
                case ActionKind.BuyWare: TryBuyWare(player, action.Id, tick); break; // ticket 172
                case ActionKind.SideQuest: TrySideQuest(player, action.Id, tick); break;
                case ActionKind.SetPet: TrySetPetOut(player, action.Id, tick); break;
                case ActionKind.HorseCoat: TryChooseHorseCoat(player, action.Number, tick); break;
                case ActionKind.Sell: TrySell(player, action.Id, all: false, tick); break;
                case ActionKind.SellAll: TrySell(player, action.Id, all: true, tick); break;
                case ActionKind.Buy: TryBuy(player, action.Id); break;
                case ActionKind.Repair: TryRepair(player, action.Number); break;
                case ActionKind.Drink: TryDrink(player, tick); break;
                case ActionKind.Mine: TryMine(player, tick); break;
                case ActionKind.Gather: TryGather(player, tick); break;
                case ActionKind.Store: TryStorageCommand(player, action.Id, storing: true, all: false); break;
                case ActionKind.StoreAll: TryStorageCommand(player, action.Id, storing: true, all: true); break;
                case ActionKind.Take: TryStorageCommand(player, action.Id, storing: false, all: false); break;
                case ActionKind.TakeAll: TryStorageCommand(player, action.Id, storing: false, all: true); break;
                case ActionKind.ReadScroll: TryReadScroll(player, action.Id, tick); break;
                case ActionKind.GiveScroll: TryGiveScroll(player, new PlayerId(action.Number), action.Id); break;
                case ActionKind.Fuse: TryFuseCommand(player, action.Id, action.Id2, action.Id3, tick); break;
                case ActionKind.Cook: TryCookCommand(player, action.Id, cook: true); break;
                case ActionKind.LearnRecipe: TryCookCommand(player, action.Id, cook: false); break;
                case ActionKind.MealVote: TryMealVote(player, action.Id, tick); break;
                case ActionKind.CampVote: TryCampVote(player, action.Number != 0, tick); break;
                case ActionKind.Craft: TryCraftCommand(player, action.Id, action.Number, tick); break;
                case ActionKind.Smith: TrySmithCommand(player, action.Id, (Rarity)action.Number, tick); break;
                case ActionKind.ReadPage: TryReadPage(player, action.Id); break;
                case ActionKind.OpenChest: TryOpenChest(player, action.Number, action.Number2, tick); break;
            }
        }
    }
}
