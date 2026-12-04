namespace HunterSystem.Simulation
{
    /// <summary>
    /// How a hunter travels when they mount up (ticket 156): everyone rides a horse, at <see cref="SimulationConfig.MountSpeed"/>
    /// so a co-op party stays together. A horse follows the ground and does not climb (ticket 42's rules). The horse's coat
    /// colour is the rider's choice, made once when the mount is granted.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>How many horse coats there are to choose from (ticket 156).</summary>
        public int HorseCoatCount => _config.HorseCoatCount;

        /// <summary>The ground a player moves over this tick: a rider's horse does not climb.</summary>
        private IGround GroundFor(Player p, IGround ground) => !p.Mounted ? ground : RidingGround(ground);

        /// <summary>
        /// Chooses the coat of <paramref name="player"/>'s horse, 1 to <see cref="SimulationConfig.HorseCoatCount"/>: only once, and
        /// only for a hunter who has a horse. Anything else is ignored (a command from a guest is untrusted, ADR 0004).
        /// </summary>
        private void TryChooseHorseCoat(Player player, int coat, int tick)
        {
            if (!player.HasMount || player.HorseCoat != 0 || coat < 1 || coat > _config.HorseCoatCount) return;
            player.HorseCoat = coat;
            _events.Add(new LookChanged(tick, player.Id, player.Look)); // the look (and so the save) changed
        }
    }

    /// <summary>Ground with an edge (the overworld's map): where the map ends, nobody goes.</summary>
    public interface IMapBounds
    {
        bool IsOnMap(Vec3 p);
    }
}
