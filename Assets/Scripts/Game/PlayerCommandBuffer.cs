using System.Collections.Generic;
using HunterSystem.Simulation;

namespace HunterSystem.Game
{
    /// <summary>
    /// Bridges per-frame input sampling to per-tick commands. Movement is the latest sample and
    /// holds for every tick. A button press is kept until a tick takes it, then given to that
    /// tick only. So a quick tap on a frame that runs no ticks is not lost, and a frame that
    /// runs several ticks does not repeat it.
    /// </summary>
    public sealed class PlayerCommandBuffer
    {
        private float _moveX, _moveZ;
        private int _heldSkillSlots;
        private bool _lightAttackPending;
        private bool _heavyAttackPending;
        private bool _dodgePending;
        private bool _respawnPending;
        private bool _jumpPending;
        private bool _mountPending;
        private bool _sprintHeld;
        private float? _aimYawDegrees;
        private float? _aimPitchDegrees;
        private readonly Queue<PlayerAction> _actions = new Queue<PlayerAction>();
        private readonly Queue<(string equip, GearSlot? unequip)> _gearChanges = new Queue<(string, GearSlot?)>();
        private bool? _setReadyPending;
        private CharacterLook? _lookPending;
        private string _specialtyPending;
        private int? _skillSlotPending;
        private sbyte _climbHeld;
        private readonly Queue<Stat> _statAllocations = new Queue<Stat>();
        private readonly Queue<SkillAssignment> _skillAssignments = new Queue<SkillAssignment>();

        /// <summary>Call once per frame with that frame's sampled input.</summary>
        public void Add(PlayerCommand sampled)
        {
            _moveX = sampled.MoveX;
            _moveZ = sampled.MoveZ;
            _heldSkillSlots = sampled.HeldSkillSlots; // held keys, like movement, are the latest state
            _lightAttackPending |= sampled.LightAttack;
            _heavyAttackPending |= sampled.HeavyAttack;
            _dodgePending |= sampled.Dodge;
            _respawnPending |= sampled.Respawn;
            _jumpPending |= sampled.Jump;
            _mountPending |= sampled.ToggleMount;
            _sprintHeld = sampled.Sprint; // held, like movement: the latest state
            _climbHeld = sampled.Climb; // flying up or down (ticket 90): held, the latest state
            _aimYawDegrees = sampled.AimYawDegrees; // where the camera looks now
            _aimPitchDegrees = sampled.HasAim ? sampled.AimPitchDegrees : (float?)null;
            if (sampled.SetReady.HasValue) _setReadyPending = sampled.SetReady;
            if (sampled.UseSkillSlot.HasValue) _skillSlotPending = sampled.UseSkillSlot; // the latest press wins
            // A source that chooses stats or skills itself (a bot) is queued like a menu choice: once each, in order.
            // So such a source must put each choice in one sample only, not repeat it every frame (BotBrain does this).
            if (sampled.AllocateStat.HasValue) _statAllocations.Enqueue(sampled.AllocateStat.Value);
            if (sampled.AssignSkill.HasValue) _skillAssignments.Enqueue(sampled.AssignSkill.Value);
            if (!sampled.Action.IsNone) _actions.Enqueue(sampled.Action);
            if (sampled.EquipGearId != null || sampled.UnequipSlot.HasValue) _gearChanges.Enqueue((sampled.EquipGearId, sampled.UnequipSlot));
            if (sampled.ChangeLook.HasValue) _lookPending = sampled.ChangeLook;
            if (sampled.ChooseSpecialtyId != null) _specialtyPending = sampled.ChooseSpecialtyId;
        }

        /// <summary>After the class's trial: take a specialty, for good (ticket 26). It goes out with the next tick.</summary>
        public void QueueSpecialty(string specialtyId) => _specialtyPending = specialtyId;

        /// <summary>In the hub: change looks (the creator's restyle). The latest choice wins; it goes out with the next tick.</summary>
        public void QueueLook(CharacterLook look) => _lookPending = look;

        /// <summary>Queues one action (a sale, a craft, a vote...; ticket 147). Commands carry one per tick, in click order.</summary>
        public void QueueAction(PlayerAction action)
        {
            if (!action.IsNone) _actions.Enqueue(action);
        }

        /// <summary>Queues wearing a piece from the bag (the gear panel). Commands carry one gear change per tick, in click order.</summary>
        public void QueueEquip(string gearId) => _gearChanges.Enqueue((gearId, null));

        /// <summary>Queues taking off whatever is worn in a slot (the gear panel).</summary>
        public void QueueUnequip(GearSlot slot) => _gearChanges.Enqueue((null, slot));

        /// <summary>Queues one stat point (from a UI click). Commands carry one per tick, in click order.</summary>
        public void QueueStatAllocation(Stat stat) => _statAllocations.Enqueue(stat);

        /// <summary>Get on or off the mount (ticket 42), as R does; goes out with the next tick.</summary>
        public void QueueToggleMount() => _mountPending = true;

        /// <summary>A defeated player asking to come back (the death panel's button); goes out with the next tick.</summary>
        public void QueueRespawn() => _respawnPending = true;

        /// <summary>In the hub: mark ready or not for the next gate (the board's button); goes out with the next tick. The latest choice wins.</summary>
        public void QueueSetReady(bool ready) => _setReadyPending = ready;

        /// <summary>Queues one loadout change (from a UI). Commands carry one per tick, in order.</summary>
        public void QueueSkillAssignment(SkillAssignment assignment) => _skillAssignments.Enqueue(assignment);

        /// <summary>Call once per simulation tick.</summary>
        public PlayerCommand TakeForTick()
        {
            Stat? allocate = _statAllocations.Count > 0 ? _statAllocations.Dequeue() : (Stat?)null;
            SkillAssignment? assign = _skillAssignments.Count > 0 ? _skillAssignments.Dequeue() : (SkillAssignment?)null;
            var action = _actions.Count > 0 ? _actions.Dequeue() : PlayerAction.None;
            var gear = _gearChanges.Count > 0 ? _gearChanges.Dequeue() : (null, null);
            var command = new PlayerCommand(_moveX, _moveZ,
                lightAttack: _lightAttackPending, dodge: _dodgePending, heavyAttack: _heavyAttackPending,
                allocateStat: allocate, useSkillSlot: _skillSlotPending, assignSkill: assign, heldSkillSlots: _heldSkillSlots, respawn: _respawnPending, setReady: _setReadyPending, jump: _jumpPending, sprint: _sprintHeld, aimYawDegrees: _aimYawDegrees, aimPitchDegrees: _aimPitchDegrees, action: action,
                equipGearId: gear.equip, unequipSlot: gear.unequip, changeLook: _lookPending, toggleMount: _mountPending,
                chooseSpecialtyId: _specialtyPending, climb: _climbHeld);
            _lookPending = null;
            _specialtyPending = null;
            _jumpPending = false;
            _mountPending = false;
            _respawnPending = false;
            _setReadyPending = null;
            _lightAttackPending = false;
            _heavyAttackPending = false;
            _dodgePending = false;
            _skillSlotPending = null;
            return command;
        }
    }
}
