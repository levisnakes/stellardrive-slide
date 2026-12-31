using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slide
{
    /// <summary>The numbers behind a slide, in metres and seconds. In multiplayer everyone uses the host's.</summary>
    public struct SlideSettings
    {
        /// <summary>Slower than this, crouching is just crouching.</summary>
        public float StartSpeed;
        public float Push;
        /// <summary>The push never takes you past this.</summary>
        public float PushTopSpeed;
        public float TopSpeed;
        /// <summary>Speed lost each second on flat ground.</summary>
        public float Friction;
        /// <summary>How strongly slopes speed you up or slow you down. 1 is real gravity.</summary>
        public float SlopePull;
        public float SteerDegrees;
        public float PushCooldown;

        public static readonly SlideSettings Default = new SlideSettings
        {
            StartSpeed = 5f, Push = 2.5f, PushTopSpeed = 10f, TopSpeed = 20f, Friction = 3f, SlopePull = 2f, SteerDegrees = 40f, PushCooldown = 1f
        };
    }

    /// <summary>The slide itself. No game services here, so the tests can run it outside the game.</summary>
    public static class SlideRules
    {
        /// <summary>The game's gravity on the starting planet, times its player multiplier. Friction is weaker where gravity is.</summary>
        private const float FullGravity = 12.26f;
        /// <summary>How steep a downhill must be, as a sine, before nothing slows the slide. About 8 degrees.</summary>
        private const float FreeSlope = 0.14f;

        /// <summary>
        /// Moves a slide on by one step. Returns false when this is not a slide, and the game's own crouch walk should be used.
        /// Everything it needs is in the player's own movement state, so the host and the player always agree.
        /// </summary>
        public static bool Step(ref Vector3 velocity, Vector3 normal, Vector3 gravity, Vector3 steer, bool starting, bool canPush, float crouchSpeed, float sprintSpeed, float deltaTime, SlideSettings s, out bool pushed)
        {
            pushed = false;
            Vector3 v = Flat(velocity, normal);
            float speed = v.magnitude;
            if (speed <= crouchSpeed + 0.25f || (starting && speed < s.StartSpeed)) return false;
            Vector3 direction = v / speed;

            if (starting && canPush && speed >= sprintSpeed * 0.9f && speed < s.PushTopSpeed)
            {
                speed = Math.Min(speed + s.Push, s.PushTopSpeed);
                pushed = true;
            }
            Vector3 pull = Flat(gravity, normal);
            // Friction fades as the hill gets steeper, so going downhill always gains speed instead of fighting it.
            float down = Vector3.Dot(pull, direction) / Math.Max(gravity.magnitude, 1e-4f);
            float drag = Math.Max(0f, Math.Min(1f, 1f - down / FreeSlope));
            v = direction * speed + pull * (s.SlopePull * deltaTime);
            speed = v.magnitude;
            if (speed < 1e-4f) { velocity = Vector3.zero; return true; }
            direction = v / speed;
            float grip = Math.Max(0.4f, Math.Min(1f, gravity.magnitude / FullGravity));
            speed = Math.Min(Math.Max(0f, speed - s.Friction * grip * drag * deltaTime), s.TopSpeed);

            Vector3 wish = Flat(steer, normal);
            // Pulling back does not turn you round.
            if (wish.magnitude > 0.01f && Vector3.Dot(wish.normalized, direction) > -0.2f)
                direction = Turn(direction, wish.normalized, normal, s.SteerDegrees * deltaTime * (float)Math.PI / 180f);
            velocity = direction * speed;
            return true;
        }

        /// <summary>The game pulls a jump back to running speed. This leaves out that pull, so speed from a slide lasts through a jump.</summary>
        public static Vector3 KeepSpeed(Vector3 control, Vector3 velocity, Vector3 up, Vector3 steer, float sprintSpeed)
        {
            Vector3 level = Flat(velocity, up);
            float speed = level.magnitude;
            if (speed <= sprintSpeed + 0.1f) return control;
            Vector3 direction = level / speed;
            Vector3 wish = Flat(steer, up);
            if (wish.magnitude > 0.01f && Vector3.Dot(wish.normalized, direction) < -0.1f) return control;
            float against = Vector3.Dot(control, direction);
            return against < 0f ? control - direction * against : control;
        }

        public static Vector3 Flat(Vector3 v, Vector3 normal) => v - normal * (Vector3.Dot(v, normal) / Vector3.Dot(normal, normal));

        private static Vector3 Turn(Vector3 from, Vector3 to, Vector3 normal, float most)
        {
            float angle = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(from, to))));
            if (angle <= most) return to;
            Vector3 side = Vector3.Cross(normal, from);
            if (Vector3.Dot(side, to) < 0f) side = -side;
            return (from * (float)Math.Cos(most) + side.normalized * (float)Math.Sin(most)).normalized;
        }
    }

    /// <summary>
    /// When one player last got a push. The game replays recent steps when the host corrects a player,
    /// so pushes are kept by step number and later ones are forgotten when an earlier step is replayed.
    /// </summary>
    public sealed class PushHistory
    {
        private readonly List<uint> _pushes = new List<uint>();
        private uint _last;

        public void Begin(uint tick)
        {
            bool replay = tick < _last;
            _pushes.RemoveAll(p => p > tick || (replay && p == tick));
            // A few seconds is longer than any replay.
            if (_pushes.Count > 16) _pushes.RemoveAt(0);
            _last = tick;
        }

        public bool Ready(uint tick, float cooldown, float deltaTime) => _pushes.TrueForAll(p => (tick - p) * deltaTime >= cooldown);
        public void Add(uint tick) { if (!_pushes.Contains(tick)) _pushes.Add(tick); }
    }
}
