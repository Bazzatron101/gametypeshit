using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Pictures and timings of the overworld for tickets 171 to 173, taken in the open world on Low, Medium and High: a mountain from its foot,
    /// a town's edge, a forest, a coast and a guild town street. Explicit: it needs a graphics device (run it without -nographics) and writes
    /// PNGs and a timing table to Screenshots/ at the project's root. It also checks the see-through mountains on Medium: the slope's tile drawn
    /// as the game draws it, and drawn by the GPU Resident Drawer as before ticket 173.
    /// </summary>
    [Explicit("Takes pictures: run by name, with a graphics device")]
    public class LookCaptureTest
    {
        private SimulationRunner _runner;
        private OverworldScene _overworld;
        private static string Folder => Path.Combine(Application.dataPath, "..", "Screenshots");

        /// <summary>
        /// The spots, found from the map: the guild town's edge looking in; the nearest woods and coast where animals live; and the foot of the
        /// highest ground within 4 km of the town, looking up at it.
        /// </summary>
        private List<(string name, Vector2 stand, Vector2 look)> Spots()
        {
            var asset = _overworld.Overworld;
            var town = new Vector2(asset.TownCentre.x, asset.TownCentre.z);
            var ground = _runner.World.Ground;
            float H(Vector2 p) => ground.HeightAt(new Vec3(p.x, 0f, p.y));
            var spots = new List<(string, Vector2, Vector2)>();
            // The mountain: the highest point within 4 km (every 100 m), and a spot 350 m from it towards the town.
            var peak = town;
            for (var x = -4000f; x <= 4000f; x += 100f)
            for (var z = -4000f; z <= 4000f; z += 100f)
            {
                var p = town + new Vector2(x, z);
                if (H(p) > H(peak)) peak = p;
            }
            spots.Add(("mountain-foot", peak + (town - peak).normalized * 350f, peak));
            spots.Add(("town-edge", town + new Vector2(asset.TownRadius + 20f, 6f), town));
            Vector2 Nearest(string habitat) => asset.WildSites.Where(w => w.habitat == habitat)
                .Select(w => new Vector2(w.position.x, w.position.z)).OrderBy(w => (w - town).sqrMagnitude).DefaultIfEmpty(town).First();
            var woods = Nearest("woods");
            spots.Add(("forest", woods, woods + new Vector2(25f, 18f)));
            var coast = Nearest("coast");
            var sea = coast;
            for (var a = 0; a < 16; a++)
            {
                var d = new Vector2(Mathf.Cos(a * Mathf.PI / 8f), Mathf.Sin(a * Mathf.PI / 8f));
                if (H(coast + d * 60f) < asset.SeaLevel) { sea = coast + d * 120f; break; }
            }
            spots.Add(("coast", coast, sea));
            return spots;
        }

        [UnitySetUp]
        public IEnumerator HostInTheOpenWorld()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("No graphics device: run without -nographics.");
            Directory.CreateDirectory(Folder);
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("OpenWorld", LoadSceneMode.Single);
            yield return null;
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _overworld = Object.FindAnyObjectByType<OverworldScene>();
            _runner.Autosave.Enabled = false;
            _runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(_runner.World, id, Vec3.Zero));
            for (var i = 0; i < 5; i++) yield return null;
            var follow = Object.FindAnyObjectByType<ThirdPersonCamera>();
            if (follow != null) follow.enabled = false;
        }

        private IEnumerator StandAt(Vector2 stand, Vector2 look)
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            world.PlacePlayer(me, new Vec3(stand.x, 0f, stand.y));
            var started = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - started < 6f) yield return null; // its tiles stream in, then their detail
            var at = world.GetPlayer(me).Position;
            var camera = Camera.main;
            var target = new Vector3(look.x, world.Ground.HeightAt(new Vec3(look.x, 0f, look.y)) + 2f, look.y);
            var back = new Vector3(at.X - target.x, 0f, at.Z - target.z).normalized;
            camera.transform.position = new Vector3(at.X, at.Y + 2.6f, at.Z) + back * 4f; // behind the hunter, as the third-person camera stands
            camera.transform.LookAt(target);
            for (var i = 0; i < 6; i++) yield return null;
        }

        private RenderTexture _target;
        private Texture2D _last;

        /// <summary>
        /// One frame drawn into a texture. Batch mode draws no frames of its own, so the overworld's views are asked to queue this frame's
        /// instanced drawing (nature, cover, props, insides, townsfolk) first, and then the camera renders it.
        /// </summary>
        private void RenderFrame()
        {
            var camera = Camera.main;
            _target ??= new RenderTexture(1280, 720, 24);
            camera.targetTexture = _target;
            _overworld.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            var folk = Object.FindAnyObjectByType<TownsfolkView>();
            if (folk != null) folk.SendMessage("LateUpdate", SendMessageOptions.DontRequireReceiver);
            camera.Render();
            camera.targetTexture = null;
        }

        private IEnumerator Grab(string file)
        {
            yield return null;
            RenderFrame();
            RenderTexture.active = _target;
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Folder, file), picture.EncodeToPNG());
            _last = picture;
        }

        /// <summary>The share of the picture's lower half that is sky-coloured: high means ground is missing where it should be.</summary>
        private static float SkyBelowTheHorizon(Texture2D picture)
        {
            var sky = picture.GetPixel(640, 715);
            var count = 0;
            var total = 0;
            for (var y = 0; y < 360; y += 4)
            for (var x = 0; x < 1280; x += 4)
            {
                total++;
                var c = picture.GetPixel(x, y);
                if (Mathf.Abs(c.r - sky.r) + Mathf.Abs(c.g - sky.g) + Mathf.Abs(c.b - sky.b) < 0.06f) count++;
            }
            return count / (float)total;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TakeThePicturesAndTimings()
        {
            var lines = new List<string> { "level,spot,ms-per-frame (views and drawing, batch mode, 1280x720 offscreen),tiles near,cover pieces" };
            var start = QualitySettings.GetQualityLevel();
            foreach (var level in new[] { 0, 1, 2 })
            {
                QualitySettings.SetQualityLevel(level, true);
                var name = QualitySettings.names[level];
                foreach (var (spot, stand, look) in Spots())
                {
                    yield return StandAt(stand, look);
                    yield return Grab($"{spot}_{name}.png");
                    // Frame time: the views' work and the camera's drawing at this spot, many times.
                    // One a frame: instanced drawing queued in a frame stays queued until it ends, so two renders in one frame would draw it twice.
                    var watch = new System.Diagnostics.Stopwatch();
                    const int frames = 30;
                    for (var i = 0; i < frames; i++)
                    {
                        yield return null;
                        watch.Start();
                        RenderFrame();
                        GL.Flush();
                        watch.Stop();
                    }
                    lines.Add($"{name},{spot},{watch.Elapsed.TotalMilliseconds / frames:0.00},{_overworld.ShownNear.Count()},{_overworld.Cover?.PieceCount ?? 0}");
                }
            }
            QualitySettings.SetQualityLevel(start, true);
            File.WriteAllLines(Path.Combine(Folder, "timings.csv"), lines);
            Debug.Log(string.Join("\n", lines));
        }

        [UnityTest]
        public IEnumerator SeeThroughMountainsOnMediumBeforeAndAfter()
        {
            QualitySettings.SetQualityLevel(1, true); // Medium: GPU occlusion culling on
            var (_, stand, look) = Spots()[0];
            yield return StandAt(stand, look);
            yield return Grab("seethrough_after_medium.png");
            var after = SkyBelowTheHorizon(_last);

            // As before ticket 173: the tiles drawn by the GPU Resident Drawer (no property block), its occlusion culling on.
            var tiles = _overworld.Shown.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Near" || r.name == "Far").ToList();
            foreach (var t in tiles) t.SetPropertyBlock(null);
            for (var i = 0; i < 8; i++) yield return null;
            yield return Grab("seethrough_before_medium.png");
            var before = SkyBelowTheHorizon(_last);
            foreach (var t in tiles) OverworldScene.OptOutOfGpuDrivenDrawing(t);
            File.WriteAllText(Path.Combine(Folder, "seethrough.txt"), $"sky below the horizon at the mountain's foot on Medium: with the fix {after:P1}; drawn by the Resident Drawer as before {before:P1}");
            Debug.Log($"see-through: after {after:P1}, before {before:P1}");
            Assert.That(after, Is.LessThan(0.2f), "the slope fills the lower half of the view");
        }
    }
}
