using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Presentation for one enemy. Its starting transform is the spawn point; after that it
    /// only reads from the simulation. It glows while winding up an attack (the telegraph the
    /// player dodges on), flashes and swells for a moment when hit, and hides its body when defeated
    /// (showing it again if it comes back, as a raid's crystal can).
    /// </summary>
    public sealed class EnemyView : MonoBehaviour
    {
        private const float HitFlashSeconds = 0.15f;
        private const float HitPopSeconds = 0.15f;
        private const float HitPopScale = 1.25f; // the body swells for a moment when hit (ticket 47)

        [SerializeField] private EnemyDefinitionAsset definition;
        [SerializeField, Tooltip("Hidden on defeat; flashed on hit; tinted during windup")] private Renderer body;
        [SerializeField] private Color hitFlashColor = Color.white;
        [SerializeField] private Color windupColor = new Color(1f, 0.6f, 0.1f);

        private SimulationRunner _runner;
        private readonly BodyTint _tint = new BodyTint();
        private int _windupLandsAtTick;
        private bool _bound;
        private bool _raceShown;
        private bool _eliteShown;
        private Renderer _aura; // ticket 68: an elite's ring of colour round its feet
        private Color _auraColor;
        private Transform _aimLine; // ticket 64: a ranged enemy's line of fire while it draws
        private Renderer _plate; // ticket 66: a guarded enemy's armoured front, gone while the guard is broken
        [SerializeField, Tooltip("Ticket 67: a support enemy glows this colour while it casts")] private Color castColor = new Color(0.45f, 1f, 0.55f);
        [SerializeField, Tooltip("Ticket 67: an enemy a shaman has strengthened pulses this colour")] private Color buffedColor = new Color(1f, 0.35f, 0.25f);
        private float _plateFlashUntil;
        private static readonly Color PlateColor = new Color(0.42f, 0.44f, 0.48f);
        private static readonly Color PlateSparkColor = new Color(1f, 0.95f, 0.6f);
        private Color? _raceTint;
        private Vector3 _bodyScale;
        private Vector3 _bodyPosition;
        private float _poppedAt = -1f;

        public EnemyId Id { get; private set; }

        /// <summary>Whether this view has been tied to an enemy in the simulation.</summary>
        public bool IsBound => _bound;

        /// <summary>A colour the body always shows instead of its material's (a raid's crystal); null for the material's own.</summary>
        public Color? SteadyTint { get; set; }

        /// <summary>True once the body is hidden after defeat.</summary>
        public bool ShowsDefeated => body != null && !body.gameObject.activeSelf;

        public EnemyDefinition CreateDefinition() =>
            definition != null ? definition.ToDefinition() : new EnemyDefinition();

        /// <summary>Sets what the view shows and spawns as, for views built in code (the test arena).</summary>
        public void Configure(EnemyDefinitionAsset definitionAsset, Renderer bodyRenderer)
        {
            definition = definitionAsset;
            body = bodyRenderer;
        }

        public void Bind(EnemyId id)
        {
            Id = id;
            _bound = true;
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            if (body != null) { _bodyScale = body.transform.localScale; _bodyPosition = body.transform.localPosition; }
        }

        private void LateUpdate()
        {
            if (!_bound || _runner == null || _runner.World == null || !_runner.World.HasEnemy(Id)) return;

            foreach (var e in _runner.FrameEvents)
            {
                switch (e)
                {
                    case DamageDealt blocked when blocked.Target == Id && blocked.Blocked:
                        _plateFlashUntil = Time.time + HitFlashSeconds; // the guard took it: the plate sparks, the body does not flinch
                        break;
                    case DamageDealt hit when hit.Target == Id:
                        _tint.Flash(hitFlashColor, HitFlashSeconds);
                        _poppedAt = Time.time;
                        break;
                    case EnemyAttackStarted windup when windup.Enemy == Id:
                        _windupLandsAtTick = windup.LandsAtTick;
                        break;
                    case EnemyDefeated defeated when defeated.Enemy == Id && body != null:
                        body.gameObject.SetActive(false);
                        break;
                }
            }

            transform.position = _runner.GetRenderPosition(Id);

            if (body == null) return;
            var state = _runner.World.GetEnemy(Id);
            if (!_raceShown) ShowRace(state.Definition.Race);
            if (!_eliteShown) ShowElite(state.Definition.Elite);
            if (_aura != null)
            {
                _aura.gameObject.SetActive(body.gameObject.activeSelf);
                var glow = _blocks ??= new MaterialPropertyBlock(); // one block kept, not one per frame (ticket 170)
                glow.Clear();
                glow.SetColor(BaseColorId, Color.Lerp(_auraColor, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.time * 4f)));
                _aura.SetPropertyBlock(glow);
            }
            ShowAim(state);
            ShowGuard(state);
            if (!body.gameObject.activeSelf && _runner.World.GetEnemy(Id).Health > 0) body.gameObject.SetActive(true); // a raid crystal grown back (ticket 29)
            if (_poppedAt >= 0f)
            {
                var t = (Time.time - _poppedAt) / HitPopSeconds;
                body.transform.localScale = _bodyScale * (t >= 1f ? 1f : Mathf.Lerp(HitPopScale, 1f, t));
                if (t >= 1f) _poppedAt = -1f;
            }
            // Ticket 65: a skirmisher crouches low while it winds up to spring.
            if (state.Definition.Skirmisher != null && _poppedAt < 0f)
                body.transform.localScale = _runner.World.Tick < _windupLandsAtTick ? Vector3.Scale(_bodyScale, new Vector3(1.15f, 0.6f, 1.15f)) : _bodyScale;
            if (state.Definition.Skirmisher != null && state.Definition.Skirmisher.DiveHeight > 0f) // ticket 99: a winged one hovers, then dives in its lunge
            {
                var hover = state.Definition.Skirmisher.DiveHeight * (state.IsCharging ? 0.15f : 1f);
                body.transform.localPosition = _bodyPosition + Vector3.up * hover;
            }
            var now = _runner.World.Tick;
            Color? steady = SteadyTint ?? _raceTint;
            if (state.BuffedAt(now) && _raceTint.HasValue && SteadyTint == null) // ticket 67: strengthened, it pulses
                steady = Color.Lerp(_raceTint.Value, buffedColor, 0.55f + 0.45f * Mathf.Sin(Time.time * 8f));
            else if (state.BuffedAt(now) && SteadyTint == null) steady = buffedColor;
            _tint.Apply(body, state.IsCasting ? castColor : now < _windupLandsAtTick ? windupColor : steady);
        }

        /// <summary>Ticket 64: while a ranged enemy draws, a thin line on the floor along its shot's path.</summary>
        private void ShowAim(EnemyState state)
        {
            var ranged = state.Definition.Ranged;
            if (ranged == null) return;
            if (_aimLine == null)
            {
                MakeBow();
                var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
                line.name = "Aim Line";
                Destroy(line.GetComponent<Collider>());
                line.transform.SetParent(transform, false);
                line.GetComponent<Renderer>().sharedMaterial = body.sharedMaterial;
                var props = _blocks ??= new MaterialPropertyBlock();
                props.Clear();
                props.SetColor(BaseColorId, windupColor);
                line.GetComponent<Renderer>().SetPropertyBlock(props);
                _aimLine = line.transform;
            }
            var drawing = !state.IsDefeated && state.AttackLandsAtTick != 0 && _runner.World.Tick < state.AttackLandsAtTick;
            _aimLine.gameObject.SetActive(drawing);
            if (!drawing) return;
            var direction = new Vector3(state.AttackDirection.X, 0f, state.AttackDirection.Z);
            if (direction.sqrMagnitude < 0.25f) return;
            _aimLine.rotation = Quaternion.LookRotation(direction, Vector3.up);
            _aimLine.position = new Vector3(state.AttackOrigin.X, 0.05f, state.AttackOrigin.Z) + direction.normalized * (ranged.ShotRange / 2f);
            _aimLine.localScale = new Vector3(ranged.ShotRadius * 2f / transform.lossyScale.x, 0.02f, ranged.ShotRange / transform.lossyScale.z);
        }

        /// <summary>Ticket 66: a guarded enemy wears a placeholder plate across its front, which sparks on a block and is gone while the guard is broken.</summary>
        private void ShowGuard(EnemyState state)
        {
            if (state.Definition.Guard == null) return;
            if (_plate == null)
            {
                var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plate.name = "Armour Plate (placeholder)";
                Destroy(plate.GetComponent<Collider>());
                plate.transform.SetParent(body.transform, false);
                plate.transform.localPosition = new Vector3(0f, 0.05f, 0.55f);
                plate.transform.localScale = new Vector3(1.15f, 0.8f, 0.12f);
                _plate = plate.GetComponent<Renderer>();
                _plate.sharedMaterial = body.sharedMaterial;
            }
            _plate.gameObject.SetActive(!state.GuardBrokenAt(_runner.World.Tick));
            var props = _blocks ??= new MaterialPropertyBlock();
            props.Clear();
            props.SetColor(BaseColorId, Time.time < _plateFlashUntil ? PlateSparkColor : PlateColor);
            _plate.SetPropertyBlock(props);
        }

        /// <summary>Whether its armoured plate is shown now (for tests): false with no guard, or a broken one.</summary>
        public bool ShowsGuard => _plate != null && _plate.gameObject.activeSelf;

        /// <summary>A ranged enemy's placeholder bow: a thin dark bar held across its front.</summary>
        private void MakeBow()
        {
            var bow = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bow.name = "Bow (placeholder)";
            Destroy(bow.GetComponent<Collider>());
            bow.transform.SetParent(body.transform, false);
            bow.transform.localPosition = new Vector3(0f, 0.1f, 0.55f);
            bow.transform.localScale = new Vector3(0.08f, 0.9f, 0.08f);
            var props = _blocks ??= new MaterialPropertyBlock();
            props.Clear();
            props.SetColor(BaseColorId, new Color(0.35f, 0.22f, 0.1f));
            var renderer = bow.GetComponent<Renderer>();
            renderer.sharedMaterial = body.sharedMaterial;
            renderer.SetPropertyBlock(props);
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>The one block this enemy tints with (SetPropertyBlock copies it, so each use clears and refills it).</summary>
        private MaterialPropertyBlock _blocks;

        /// <summary>Whether its line of fire is drawn now (for tests).</summary>
        public bool ShowsAimLine => _aimLine != null && _aimLine.gameObject.activeSelf;

        /// <summary>Ticket 63: its race's placeholder look, a body colour and shape. Once, when first drawn.</summary>
        private void ShowRace(RaceDefinition race)
        {
            _raceShown = true;
            if (race == null) return;
            _raceTint = RaceAsset.ColorOf(race);
            _bodyScale = Vector3.Scale(_bodyScale, new Vector3(race.BodyWidth, race.BodyHeight, race.BodyLength));
            body.transform.localScale = _bodyScale;
        }

        /// <summary>
        /// Ticket 68: an elite is drawn bigger (its body grows from the feet up) and stands in a pulsing ring of its aura
        /// colour. Placeholder look, made from primitives. Its name is drawn by <see cref="Nameplates"/>. Once, when first drawn.
        /// </summary>
        private void ShowElite(EliteDefinition elite)
        {
            _eliteShown = true;
            if (elite == null) return;
            var size = elite.SizePercent / 100f;
            _bodyScale *= size;
            body.transform.localScale = _bodyScale;
            body.transform.localPosition = new Vector3(body.transform.localPosition.x, body.transform.localPosition.y * size, body.transform.localPosition.z);
            _auraColor = EliteDefinitionAsset.AuraColorOf(elite);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Elite Aura (placeholder)";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            var across = 2f * Mathf.Max(_bodyScale.x, _bodyScale.z); // a little wider than the (race-shaped, grown) body
            ring.transform.localScale = new Vector3(across, 0.02f, across);
            _aura = ring.GetComponent<Renderer>();
            _aura.sharedMaterial = body.sharedMaterial;
        }

        /// <summary>Whether its elite aura is drawn now (for tests): false for an ordinary enemy, or a defeated elite.</summary>
        public bool ShowsEliteAura => _aura != null && _aura.gameObject.activeSelf;

        /// <summary>Its body's drawn size (for tests).</summary>
        public Vector3 BodyScale => _bodyScale;

        /// <summary>The colour its race gives it, once drawn; null for no race (for tests).</summary>
        public Color? RaceTint => _raceTint;
    }
}
