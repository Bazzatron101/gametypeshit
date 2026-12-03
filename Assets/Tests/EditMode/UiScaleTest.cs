using HunterSystem.Game;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 154: one scale for every screen, from the screen's height and the player's setting.</summary>
    public class UiScaleTest
    {
        private bool _hadSetting;
        private int _setting;

        [SetUp]
        public void KeepThePlayersSetting()
        {
            _hadSetting = PlayerPrefs.HasKey(UiScale.PrefsKey);
            _setting = PlayerPrefs.GetInt(UiScale.PrefsKey, 100);
            PlayerPrefs.DeleteKey(UiScale.PrefsKey);
        }

        [TearDown]
        public void PutThePlayersSettingBack()
        {
            UiScale.ScreenOverride = null;
            if (_hadSetting) PlayerPrefs.SetInt(UiScale.PrefsKey, _setting);
            else PlayerPrefs.DeleteKey(UiScale.PrefsKey);
            PlayerPrefs.Save();
        }

        [TestCase(1920, 1080, 1f)]
        [TestCase(1280, 720, 0.6667f)]
        [TestCase(2560, 1440, 1.3333f)]
        [TestCase(3840, 2160, 2f)]
        public void TheScreensAreDrawnAsAt1080WhateverTheScreen(int width, int height, float factor)
        {
            UiScale.ScreenOverride = new Vector2(width, height);
            Assert.That(UiScale.SettingPercent, Is.EqualTo(100), "100% until the player picks another");
            Assert.That(UiScale.Factor, Is.EqualTo(factor).Within(1e-3f));
            Assert.That(UiScale.Height, Is.EqualTo(1080f).Within(0.01f), "every screen lays itself out on a 1080-high screen");
            Assert.That(UiScale.Width, Is.EqualTo(1080f * width / height).Within(0.01f));
        }

        [Test]
        public void ThePlayersSettingMakesEverythingBiggerOrSmallerAndIsKept()
        {
            UiScale.ScreenOverride = new Vector2(1920, 1080);
            UiScale.SetPercent(150);
            Assert.That(UiScale.SettingPercent, Is.EqualTo(150));
            Assert.That(PlayerPrefs.GetInt(UiScale.PrefsKey), Is.EqualTo(150), "kept for the next session");
            Assert.That(UiScale.Factor, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That((UiScale.Width, UiScale.Height), Is.EqualTo((1280f, 720f)), "a 1280 × 720 layout, drawn 1.5 times as big");

            UiScale.SetPercent(500);
            Assert.That(UiScale.SettingPercent, Is.EqualTo(200), "no bigger than 200%");
            UiScale.SetPercent(10);
            Assert.That(UiScale.SettingPercent, Is.EqualTo(75), "no smaller than 75%");
        }

        [Test]
        public void TheEscapeMenusButtonStepsUpAndWrapsRound()
        {
            Assert.That(UiScale.Next(100), Is.EqualTo(115));
            Assert.That(UiScale.Next(175), Is.EqualTo(200));
            Assert.That(UiScale.Next(200), Is.EqualTo(75), "past the largest, back to the smallest");
        }

        [Test]
        public void ALabelOverSomethingInTheWorldLandsWhereTheCameraSeesIt()
        {
            UiScale.ScreenOverride = new Vector2(3840, 2160);
            // The camera's screen point is in pixels from the bottom left; the scaled space is from the top left, at half size on 4K.
            var at = UiScale.FromScreen(new Vector3(1920f, 540f, 10f));
            Assert.That(at.x, Is.EqualTo(960f).Within(1e-3f));
            Assert.That(at.y, Is.EqualTo(810f).Within(1e-3f));
        }
    }
}
