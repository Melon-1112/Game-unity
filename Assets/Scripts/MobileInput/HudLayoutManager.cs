using System;
using System.Collections.Generic;
using System.IO;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.MobileInput
{
    /// <summary>
    /// Manages configurable mobile HUD layout profiles, drag editing mode,
    /// and persistent JSON storage under <see cref="Application.persistentDataPath"/>.
    /// </summary>
    public sealed class HudLayoutManager
    {
        private readonly string storagePath;
        private readonly Dictionary<HudControlId, HudLayoutElement> elements = new Dictionary<HudControlId, HudLayoutElement>();

        public bool IsEditMode { get; private set; }
        public HudLayoutProfile ActiveProfile { get; private set; }

        public HudLayoutManager(string customStoragePath = null)
        {
            storagePath = string.IsNullOrEmpty(customStoragePath)
                ? Path.Combine(Application.persistentDataPath, "hud_layout.json")
                : customStoragePath;
        }

        public void RegisterElement(HudLayoutElement element)
        {
            if (element != null)
            {
                elements[element.ControlId] = element;
            }
        }

        public static HudLayoutProfile CreateDefaultProfile()
        {
            return new HudLayoutProfile
            {
                ProfileName = "DefaultLandscape",
                Elements = new[]
                {
                    new HudElementLayout { ControlId = HudControlId.VirtualJoystick, NormalizedAnchorPosition = new Vector2(0.14f, 0.24f), Scale = 1f, Opacity = 0.85f },
                    new HudElementLayout { ControlId = HudControlId.FireButton, NormalizedAnchorPosition = new Vector2(0.86f, 0.26f), Scale = 1.15f, Opacity = 0.90f },
                    new HudElementLayout { ControlId = HudControlId.JumpButton, NormalizedAnchorPosition = new Vector2(0.90f, 0.50f), Scale = 0.95f, Opacity = 0.85f },
                    new HudElementLayout { ControlId = HudControlId.CrouchButton, NormalizedAnchorPosition = new Vector2(0.75f, 0.16f), Scale = 0.90f, Opacity = 0.85f },
                    new HudElementLayout { ControlId = HudControlId.ReloadButton, NormalizedAnchorPosition = new Vector2(0.76f, 0.42f), Scale = 0.90f, Opacity = 0.85f },
                    new HudElementLayout { ControlId = HudControlId.WeaponSwitchButton, NormalizedAnchorPosition = new Vector2(0.62f, 0.16f), Scale = 0.90f, Opacity = 0.85f }
                }
            };
        }

        public HudLayoutProfile LoadOrCreateDefault()
        {
            if (File.Exists(storagePath))
            {
                try
                {
                    var json = File.ReadAllText(storagePath);
                    var loaded = JsonUtility.FromJson<HudLayoutProfile>(json);
                    if (loaded != null && loaded.Elements != null && loaded.Elements.Length > 0)
                    {
                        ApplyProfile(loaded);
                        return loaded;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CyberArena] Failed to load HUD layout profile, using default: {ex.Message}");
                }
            }

            var fallback = CreateDefaultProfile();
            ApplyProfile(fallback);
            return fallback;
        }

        public void ApplyProfile(HudLayoutProfile profile)
        {
            if (profile == null || profile.Elements == null)
            {
                return;
            }

            ActiveProfile = profile;
            for (var i = 0; i < profile.Elements.Length; i++)
            {
                var item = profile.Elements[i];
                if (elements.TryGetValue(item.ControlId, out var element))
                {
                    element.ApplyLayout(item);
                }
            }
        }

        public HudLayoutProfile CaptureAndSave()
        {
            var captured = new List<HudElementLayout>(elements.Count);
            foreach (var pair in elements)
            {
                captured.Add(pair.Value.CaptureLayout());
            }

            var profile = new HudLayoutProfile
            {
                ProfileName = ActiveProfile != null ? ActiveProfile.ProfileName : "Custom",
                Elements = captured.ToArray()
            };

            ActiveProfile = profile;
            SaveProfile(profile);
            return profile;
        }

        public void SaveProfile(HudLayoutProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            var dir = Path.GetDirectoryName(storagePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(storagePath, JsonUtility.ToJson(profile, true));
        }

        public HudLayoutProfile ResetToDefault()
        {
            var defaults = CreateDefaultProfile();
            ApplyProfile(defaults);
            SaveProfile(defaults);
            return defaults;
        }

        public void SetEditMode(bool enabled)
        {
            IsEditMode = enabled;
            foreach (var pair in elements)
            {
                pair.Value.SetEditMode(enabled);
            }
        }
    }
}
