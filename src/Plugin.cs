using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(Slide.Plugin), "Slide", "0.1.1", "levisnakes")]
[assembly: MelonGame("CuriousOwlGames", "StellarDrive")]

namespace Slide
{
    public sealed class Plugin : MelonMod
    {
        internal static MelonLogger.Instance Log;
        private static MelonPreferences_Entry<float> _start, _push, _pushTop, _top, _friction, _slope, _steer, _cooldown;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            MelonPreferences_Category file = MelonPreferences.CreateCategory("Slide", "Slide");
            SlideSettings d = SlideSettings.Default;
            _start = Add(file, "StartSpeed", d.StartSpeed, "Slowest speed that starts a slide, in m/s. Sprinting is 7.5.");
            _push = Add(file, "Push", d.Push, "Speed added when a slide starts, in m/s.");
            _pushTop = Add(file, "PushTopSpeed", d.PushTopSpeed, "The starting push never takes you past this, in m/s.");
            _top = Add(file, "TopSpeed", d.TopSpeed, "Fastest slide, in m/s.");
            _friction = Add(file, "Friction", d.Friction, "Speed lost each second on flat ground, in m/s. Fades out downhill. Lower slides further.");
            _slope = Add(file, "SlopePull", d.SlopePull, "How strongly slopes speed you up or slow you down. 1 is real gravity.");
            _steer = Add(file, "SteerDegrees", d.SteerDegrees, "How far you can turn each second while sliding, in degrees.");
            _cooldown = Add(file, "PushCooldown", d.PushCooldown, "Seconds before the next slide gets a push.");
            // The file keeps the numbers of the version that first wrote it, so old standard numbers are updated once.
            MelonPreferences_Entry<int> version = file.CreateEntry("SettingsVersion", 1, "SettingsVersion", "Used by the mod. Leave it alone.");
            if (version.Value < 2)
            {
                if (_top.Value == 16f) _top.Value = d.TopSpeed;
                if (Mathf.Abs(_friction.Value - 5.2f) < 0.001f) _friction.Value = d.Friction;
                version.Value = 2;
            }
        }

        private static MelonPreferences_Entry<float> Add(MelonPreferences_Category file, string name, float value, string about)
            => file.CreateEntry(name, value, name, about + " In multiplayer the host's value is used.");

        /// <summary>The settings on this computer, kept within limits that cannot break movement.</summary>
        internal static SlideSettings OwnSettings() => new SlideSettings
        {
            StartSpeed = Mathf.Clamp(_start.Value, 2.5f, 20f), Push = Mathf.Clamp(_push.Value, 0f, 20f), PushTopSpeed = Mathf.Clamp(_pushTop.Value, 0f, 40f),
            TopSpeed = Mathf.Clamp(_top.Value, 5f, 40f), Friction = Mathf.Clamp(_friction.Value, 0.5f, 50f), SlopePull = Mathf.Clamp(_slope.Value, 0f, 5f),
            SteerDegrees = Mathf.Clamp(_steer.Value, 0f, 360f), PushCooldown = Mathf.Clamp(_cooldown.Value, 0f, 10f)
        };

        public override void OnUpdate() => Link.Update();
    }
}
