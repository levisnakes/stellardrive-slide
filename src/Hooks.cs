using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Players.LocalClient.Controls.Model;
using Players.Physics;
using Players.Physics.Model;
using Players.Network.Model;
using Players.Values;
using UnityEngine;

namespace Slide
{
    /// <summary>What the slide needs to know about the step a player is in.</summary>
    internal sealed class Body
    {
        private static readonly ConditionalWeakTable<PlayerWalkingPhysics, Body> All = new ConditionalWeakTable<PlayerWalkingPhysics, Body>();
        public readonly PushHistory Pushes = new PushHistory();
        public bool On, WasJumping, WasGrounded, WasCrouching, Sliding;

        public static Body Of(PlayerWalkingPhysics physics) => All.GetOrCreateValue(physics);
    }

    [HarmonyPatch(typeof(PlayerWalkingPhysics), "UpdateWalkingPhysics")]
    internal static class StepStart
    {
        private static void Prefix(PlayerWalkingPhysics __instance, ref PlayerPhysicsState state, PlayerControlInput controlInput)
        {
            Body body = Body.Of(__instance);
            body.On = Link.Allowed;
            body.Sliding = false;
            body.WasJumping = state.IsJumping;
            body.WasGrounded = state.IsOnGround;
            body.WasCrouching = state.IsCrouching;
            body.Pushes.Begin(controlInput.ClientTick);
        }
    }

    [HarmonyPatch(typeof(PlayerWalkingPhysics), "ProcessGroundWalking")]
    internal static class GroundSlide
    {
        private delegate void Jump(PlayerWalkingPhysics physics, ref PlayerPhysicsState state, PlayerControlInput controlInput);
        private static readonly Jump DoJump = AccessTools.MethodDelegate<Jump>(AccessTools.Method(typeof(PlayerWalkingPhysics), "ProcessJump"));

        private static bool Prefix(PlayerWalkingPhysics __instance, ref PlayerPhysicsState state, PlayerControlInput controlInput,
            Vector3 ____groundContactNormal, Vector3 ____currentGravity, float ____deltaTime, PlayerProperties ____properties)
        {
            Body body = Body.Of(__instance);
            if (!body.On || !state.IsCrouching) return true;
            SlideSettings settings = Link.Settings;
            bool starting = !body.WasCrouching || (body.WasJumping && !body.WasGrounded);
            Vector3 velocity = state.Velocity;
            uint tick = controlInput.ClientTick;
            if (!SlideRules.Step(ref velocity, ____groundContactNormal, ____currentGravity, controlInput.CameraRotation * controlInput.HorizontalMoveInput,
                starting, body.Pushes.Ready(tick, settings.PushCooldown, ____deltaTime), ____properties.movementSettings.crouchSpeed, ____properties.movementSettings.sprintingSpeed,
                ____deltaTime, settings, out bool pushed)) return true;
            if (pushed) body.Pushes.Add(tick);
            state.Velocity = velocity;
            body.Sliding = true;
            DoJump(__instance, ref state, controlInput);
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerWalkingPhysics), "CalculateAirControl")]
    internal static class SlideJump
    {
        private static void Postfix(PlayerWalkingPhysics __instance, PlayerPhysicsState state, PlayerControlInput controlInput, Vector3 ____currentUp, PlayerProperties ____properties, ref Vector3 __result)
        {
            if (Body.Of(__instance).On)
                __result = SlideRules.KeepSpeed(__result, state.Velocity, ____currentUp, controlInput.CameraRotation * controlInput.HorizontalMoveInput, ____properties.movementSettings.sprintingSpeed);
        }
    }

    /// <summary>Sliding into something stops you but does not hurt. The bump still pushes what you hit.</summary>
    [HarmonyPatch(typeof(PlayerWalkingPhysics), "CheckCollision")]
    internal static class SoftBump
    {
        private static void Prefix(List<PlayerPhysicsCollision> ____collisions, out int __state) => __state = ____collisions.Count;

        private static void Postfix(PlayerWalkingPhysics __instance, List<PlayerPhysicsCollision> ____collisions, PlayerProperties ____properties, int __state)
        {
            if (!Body.Of(__instance).Sliding) return;
            for (int i = __state; i < ____collisions.Count; i++)
            {
                PlayerPhysicsCollision hit = ____collisions[i];
                hit.Impact = Vector3.ClampMagnitude(hit.Impact, ____properties.collisionDamageThreshold * 0.99f);
                ____collisions[i] = hit;
            }
        }
    }
}
