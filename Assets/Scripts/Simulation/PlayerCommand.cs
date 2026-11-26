using System;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// One player's input for one tick, in world space. Movement is on the floor plane (X/Z) and
    /// is clamped to length 1, so diagonals are not faster and analog input keeps partial speeds.
    /// The game layer turns camera-relative stick input into this world direction. Buttons are
    /// true only on the tick that should act on the press.
    /// </summary>
    public struct PlayerCommand
    {
        public static readonly PlayerCommand None = default;

        // The With... methods change one thing on a copy (ticket 147: they used to pass all the constructor's arguments again).

        /// <summary>This command with a different stat allocation (or none).</summary>
        public PlayerCommand WithAllocateStat(Stat? stat) { var c = this; c.AllocateStat = stat; return c; }

        /// <summary>This command with a different move (a bot steering round a trap, ticket 76), everything else the same.</summary>
        public PlayerCommand WithMove(float moveX, float moveZ)
        {
            var c = this;
            (c.MoveX, c.MoveZ) = ClampMove(moveX, moveZ);
            return c;
        }

        /// <summary>This command with a piece of gear to wear (or none).</summary>
        public PlayerCommand WithEquipGear(string gearId) { var c = this; c.EquipGearId = gearId; return c; }

        /// <summary>This command with a specialty to take (or none), ticket 26.</summary>
        public PlayerCommand WithChooseSpecialty(string specialtyId) { var c = this; c.ChooseSpecialtyId = specialtyId; return c; }

        /// <summary>This command with an action (or <see cref="PlayerAction.None"/>), ticket 147.</summary>
        public PlayerCommand WithAction(PlayerAction action) { var c = this; c.Action = action; return c; }

        public float MoveX { get; private set; }
        public float MoveZ { get; private set; }
        public bool LightAttack { get; private set; }
        public bool HeavyAttack { get; private set; }
        public bool Dodge { get; private set; }

        /// <summary>Spend one unspent stat point on this stat, or null for none. One point per tick.</summary>
        public Stat? AllocateStat { get; private set; }

        /// <summary>Use the skill in this bar slot (0 to 5, keys 1 to 6), or null for none. This is the press.</summary>
        public int? UseSkillSlot { get; private set; }

        /// <summary>Which skill keys are held down this tick: bit N is slot N. A charge lasts while its own key stays held.</summary>
        public int HeldSkillSlots { get; private set; }

        /// <summary>Rearrange the skill bar (a loadout change), or null for none. One per tick.</summary>
        public SkillAssignment? AssignSkill { get; private set; }

        /// <summary>
        /// A defeated player asking to come back (a press). In a gate, solo, it spends a revive or,
        /// with none left, starts the gate again. In co-op and outside a gate it does nothing.
        /// </summary>
        public bool Respawn { get; private set; }

        /// <summary>In the hub: mark this player ready (true) or not (false) for the next gate; null for no change.</summary>
        public bool? SetReady { get; private set; }

        /// <summary>A jump (the press).</summary>
        public bool Jump { get; private set; }

        /// <summary>The sprint key is held.</summary>
        public bool Sprint { get; private set; }

        /// <summary>
        /// One thing done at a store, chest, anvil, camp and so on (a press), or <see cref="PlayerAction.None"/>: ticket 147. It replaced a
        /// line of text, <c>SellItemId</c>, that carried all of them.
        /// </summary>
        public PlayerAction Action { get; private set; }

        /// <summary>Wear this piece from the bag in its slot (a press), or null for none (ticket 23). What was there goes back to the bag.</summary>
        public string EquipGearId { get; private set; }

        /// <summary>Take off whatever is worn in this slot (a press), or null for none. Applied before <see cref="EquipGearId"/>.</summary>
        public GearSlot? UnequipSlot { get; private set; }

        /// <summary>In the hub: change how the player looks (a press), or null for none (ticket 28).</summary>
        public CharacterLook? ChangeLook { get; private set; }

        /// <summary>Get on the mount, or off it (ticket 42). A press, like jump.</summary>
        public bool ToggleMount { get; private set; }

        /// <summary>
        /// Take this specialty, for good (ticket 26): a press, or null for none. Out of a gate, after the
        /// class's trial, one of the player's own class's specialties; anything else is ignored.
        /// </summary>
        public string ChooseSpecialtyId { get; private set; }

        /// <summary>
        /// While flying (ticket 90): +1 to climb, -1 to dive, 0 to hold the height. Held, like movement. Ignored
        /// on foot and by riders and runners.
        /// </summary>
        public sbyte Climb { get; private set; }

        /// <summary>Steps of the aim's yaw in a full turn. The aim is stored in these steps, so it is exactly the same after the wire.</summary>
        public const int AimSteps = 65536;

        /// <summary>
        /// Where the player is looking (the camera), as a yaw in <see cref="AimSteps"/> steps
        /// clockwise from +Z seen from above; meaningful only when <see cref="HasAim"/>. Skills fire
        /// this way. A source with no camera (a bot) sends none, and skills go where the player faces.
        /// </summary>
        public ushort AimYaw { get; private set; }
        public bool HasAim { get; private set; }

        /// <summary>
        /// The aim's pitch (ticket 140), in the same steps as the yaw but signed: positive looks up. Meaningful only when <see cref="HasAim"/>.
        /// Projectiles fly along it; melee, cones and ground areas ignore it.
        /// </summary>
        public short AimPitch { get; private set; }

        /// <summary>The largest pitch the aim carries, up or down, in degrees (the host takes no more, whatever a client sends).</summary>
        public const float MaxAimPitchDegrees = 80f;

        /// <summary>The aim's pitch in degrees (positive up), 0 when there is no aim.</summary>
        public float AimPitchDegrees => HasAim ? AimPitch * (360f / AimSteps) : 0f;

        /// <summary>How far an aimed projectile climbs for each metre it travels along the floor: the tangent of the pitch. 0 when level.</summary>
        public float AimRise => AimPitch == 0 ? 0f : MathF.Tan(AimPitchDegrees * MathF.PI / 180f);

        /// <summary>The aim in degrees, or null for none.</summary>
        public float? AimYawDegrees => HasAim ? AimYaw * (360f / AimSteps) : (float?)null;

        /// <summary>The aim as a direction on the floor (length 1); +Z when there is none.</summary>
        public Vec3 AimDirection
        {
            get
            {
                var radians = (HasAim ? AimYaw : 0) * (2f * MathF.PI / AimSteps);
                return new Vec3(MathF.Sin(radians), 0f, MathF.Cos(radians));
            }
        }

        /// <summary>Everything is named and optional but the move: say only what this command does.</summary>
        public PlayerCommand(float moveX, float moveZ, bool lightAttack = false, bool dodge = false, bool heavyAttack = false,
            Stat? allocateStat = null, int? useSkillSlot = null, SkillAssignment? assignSkill = null, int heldSkillSlots = 0,
            bool respawn = false, bool? setReady = null, bool jump = false, bool sprint = false, float? aimYawDegrees = null, PlayerAction action = default,
            string equipGearId = null, GearSlot? unequipSlot = null, CharacterLook? changeLook = null, bool toggleMount = false,
            string chooseSpecialtyId = null, int climb = 0, float? aimPitchDegrees = null) : this()
        {
            AimPitch = HasPitch(aimYawDegrees, aimPitchDegrees) ? ToPitchSteps(aimPitchDegrees.Value) : (short)0;
            Climb = (sbyte)Math.Sign(climb);
            ChooseSpecialtyId = chooseSpecialtyId;
            ToggleMount = toggleMount;
            ChangeLook = changeLook;
            Action = action;
            EquipGearId = equipGearId;
            UnequipSlot = unequipSlot;
            HasAim = aimYawDegrees.HasValue && !float.IsNaN(aimYawDegrees.Value) && !float.IsInfinity(aimYawDegrees.Value);
            AimYaw = HasAim ? ToAimSteps(aimYawDegrees.Value) : (ushort)0;
            Jump = jump;
            Sprint = sprint;
            Respawn = respawn;
            SetReady = setReady;
            (MoveX, MoveZ) = ClampMove(moveX, moveZ);
            LightAttack = lightAttack;
            HeavyAttack = heavyAttack;
            Dodge = dodge;
            AllocateStat = allocateStat;
            UseSkillSlot = useSkillSlot;
            AssignSkill = assignSkill;
            HeldSkillSlots = heldSkillSlots;
        }

        private static (float x, float z) ClampMove(float moveX, float moveZ)
        {
            var length = MathF.Sqrt(moveX * moveX + moveZ * moveZ);
            return length > 1f ? (moveX / length, moveZ / length) : (moveX, moveZ);
        }

        private static bool HasPitch(float? yaw, float? pitch) =>
            yaw.HasValue && !float.IsNaN(yaw.Value) && !float.IsInfinity(yaw.Value) && pitch.HasValue && !float.IsNaN(pitch.Value) && !float.IsInfinity(pitch.Value);

        private static short ToPitchSteps(float degrees) =>
            (short)MathF.Round(Math.Clamp(degrees, -MaxAimPitchDegrees, MaxAimPitchDegrees) * (AimSteps / 360f));

        private static ushort ToAimSteps(float degrees)
        {
            var turn = degrees / 360f;
            turn -= MathF.Floor(turn); // into [0, 1)
            return (ushort)((int)MathF.Round(turn * AimSteps) % AimSteps);
        }

        public bool IsSkillHeld(int slot) => slot >= 0 && slot < 32 && (HeldSkillSlots & (1 << slot)) != 0;
    }
}
