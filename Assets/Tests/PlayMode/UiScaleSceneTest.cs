using System.Collections;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Ticket 154 in a real scene: a screen drawing inside <see cref="UiScale.Begin"/> draws at the UI scale, the mouse comes into the same
    /// scaled space (so a click lands on what is drawn there), and the drawing is put back as it was afterwards.
    /// </summary>
    public class UiScaleSceneTest
    {
        /// <summary>Draws one frame at the UI scale and notes what IMGUI saw.</summary>
        private sealed class Probe : MonoBehaviour
        {
            public bool Drawn;
            public float ScaleInside;
            public Vector2 ClickInside;
            public Matrix4x4 After;

            private void OnGUI()
            {
                if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
                using (UiScale.Begin())
                {
                    ScaleInside = GUI.matrix.m00;
                    ClickInside = GUIUtility.ScreenToGUIPoint(new Vector2(300f, 200f)); // a click at pixel (300, 200)
                    GUI.Button(new Rect(10, 10, 120, 30), "probe");
                }
                After = GUI.matrix;
                Drawn = true;
            }
        }

        private bool _hadSetting;
        private int _setting;

        [UnitySetUp]
        public IEnumerator LoadGreybox()
        {
            _hadSetting = PlayerPrefs.HasKey(UiScale.PrefsKey);
            _setting = PlayerPrefs.GetInt(UiScale.PrefsKey, 100);
            TestSaves.UseFreshFolder(classId: "warrior");
            yield return SceneManager.LoadSceneAsync("Greybox", LoadSceneMode.Single);
            yield return null;
        }

        [TearDown]
        public void PutThePlayersSettingBack()
        {
            if (_hadSetting) PlayerPrefs.SetInt(UiScale.PrefsKey, _setting);
            else PlayerPrefs.DeleteKey(UiScale.PrefsKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator AScreenDrawsAtTheScaleAndClicksLandWhereItDraws()
        {
            foreach (var percent in new[] { 100, 200 })
            {
                UiScale.SetPercent(percent);
                var probe = new GameObject("UI scale probe").AddComponent<Probe>();
                for (var i = 0; i < 30 && !probe.Drawn; i++) yield return null;
                if (!probe.Drawn) Assert.Ignore("IMGUI does not draw in batch mode (with or without graphics): run this in the editor's Test Runner. The arithmetic is checked by UiScaleTest.");

                Assert.That(probe.ScaleInside, Is.EqualTo(UiScale.Factor).Within(1e-4f), $"{percent}%: drawn at the scale");
                Assert.That(probe.ClickInside.x, Is.EqualTo(300f / UiScale.Factor).Within(0.01f), $"{percent}%: a click comes into the scaled space");
                Assert.That(probe.ClickInside.y, Is.EqualTo(200f / UiScale.Factor).Within(0.01f));
                Assert.That(probe.After, Is.EqualTo(Matrix4x4.identity), "and the drawing is put back afterwards");
                Object.Destroy(probe.gameObject);
            }
        }
    }
}
