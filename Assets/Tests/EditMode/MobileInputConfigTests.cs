using System;
using System.IO;
using CyberArena.Core.Contracts;
using CyberArena.MobileInput;
using NUnit.Framework;
using UnityEngine;

namespace CyberArena.Tests.EditMode
{
    [TestFixture]
    public sealed class MobileInputConfigTests
    {
        [Test]
        public void SensitivitySettingsStore_SaveAndLoad_ClampsAndPersists()
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"cyberarena_sens_{Guid.NewGuid():N}.json");
            try
            {
                var store = new SensitivitySettingsStore(tempFile);
                var saved = store.Save(new ControlSensitivityConfig
                {
                    LookSensitivityX = 9.0f,
                    LookSensitivityY = 0.01f,
                    AimDownSightsMultiplier = 0.75f,
                    JoystickDeadzone = 0.90f,
                    InvertY = true
                });

                Assert.AreEqual(1.50f, saved.LookSensitivityX, 0.001f);
                Assert.AreEqual(0.05f, saved.LookSensitivityY, 0.001f);
                Assert.AreEqual(0.45f, saved.JoystickDeadzone, 0.001f);
                Assert.IsTrue(saved.InvertY);

                var loaded = store.LoadOrDefault();
                Assert.AreEqual(saved.LookSensitivityX, loaded.LookSensitivityX, 0.001f);
                Assert.IsTrue(loaded.InvertY);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        [Test]
        public void HudLayoutManager_DefaultProfileAndPersistence_ContainsAllControls()
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"cyberarena_hud_{Guid.NewGuid():N}.json");
            try
            {
                var manager = new HudLayoutManager(tempFile);
                var profile = manager.LoadOrCreateDefault();

                Assert.IsNotNull(profile);
                Assert.AreEqual(6, profile.Elements.Length);

                profile.Elements[0].NormalizedAnchorPosition = new Vector2(0.20f, 0.30f);
                manager.SaveProfile(profile);

                var reloaded = new HudLayoutManager(tempFile).LoadOrCreateDefault();
                Assert.AreEqual(0.20f, reloaded.Elements[0].NormalizedAnchorPosition.x, 0.001f);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }
    }
}
