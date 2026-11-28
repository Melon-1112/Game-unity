using System;
using System.Collections.Generic;
using CyberArena.Core;
using CyberArena.Core.Contracts;
using UnityEngine;

namespace CyberArena.Gameplay
{
    /// <summary>
    /// Constructs the runtime player rig, weapon muzzle, mobile-friendly URP materials,
    /// and patrolling training bot targets inside <c>ArenaMain.unity</c>.
    /// </summary>
    public static class ArenaWorldBuilder
    {
        public sealed class ArenaWorldHandle
        {
            public ArenaPlayerController PlayerController { get; }
            public WeaponController WeaponController { get; }
            public IReadOnlyList<ArenaTargetBot> TargetBots { get; }

            public ArenaWorldHandle(
                ArenaPlayerController playerController,
                WeaponController weaponController,
                IReadOnlyList<ArenaTargetBot> targetBots)
            {
                PlayerController = playerController;
                WeaponController = weaponController;
                TargetBots = targetBots;
            }
        }

        public static ArenaWorldHandle BuildArenaWorld(
            IMobileInputSource inputSource,
            IAimAssistProcessor aimAssistProcessor,
            EventBus eventBus,
            Action<IAimAssistTarget> registerTargetCallback = null)
        {
            var shader = Shader.Find("CyberArena/MobileLit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard");

            var playerMaterial = CreateMaterial(shader, new Color(0.18f, 0.72f, 0.95f, 1f));
            var botMaterial = CreateMaterial(shader, new Color(0.92f, 0.30f, 0.25f, 1f));
            var tracerMaterial = CreateMaterial(shader, new Color(1.0f, 0.85f, 0.25f, 1f));

            // Player rig
            var playerGo = new GameObject("CyberArenaPlayer");
            playerGo.layer = 6; // Player layer
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0.1f, -10f);

            var cc = playerGo.AddComponent<CharacterController>();
            cc.radius = 0.42f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;

            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                mainCam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }

            mainCam.transform.SetParent(playerGo.transform, false);
            mainCam.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            mainCam.transform.localRotation = Quaternion.identity;

            var muzzleGo = new GameObject("WeaponMuzzle");
            muzzleGo.transform.SetParent(mainCam.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0.22f, -0.18f, 0.65f);

            // Simple first-person weapon barrel indicator
            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrel.name = "WeaponMesh";
            barrel.transform.SetParent(muzzleGo.transform, false);
            barrel.transform.localPosition = new Vector3(0f, 0f, -0.15f);
            barrel.transform.localScale = new Vector3(0.08f, 0.10f, 0.48f);
            var barrelCollider = barrel.GetComponent<Collider>();
            if (barrelCollider != null)
            {
                UnityEngine.Object.Destroy(barrelCollider);
            }
            var barrelRenderer = barrel.GetComponent<Renderer>();
            if (barrelRenderer != null && playerMaterial != null)
            {
                barrelRenderer.sharedMaterial = playerMaterial;
            }

            var weaponController = playerGo.AddComponent<WeaponController>();
            weaponController.Initialize(eventBus, muzzleGo.transform, playerGo.transform, tracerMaterial);

            var playerController = playerGo.AddComponent<ArenaPlayerController>();
            playerController.Initialize(mainCam.transform, weaponController, inputSource, aimAssistProcessor, eventBus);

            // Spawn 4 patrolling target bots (near, mid, occluded behind cover, crossing pair)
            var bots = new List<ArenaTargetBot>
            {
                SpawnTargetBot(1, new Vector3(-4f, 0f, 2f), Vector3.right, 3.0f, 1.4f, botMaterial, eventBus),
                SpawnTargetBot(2, new Vector3(3.5f, 0f, 5f), Vector3.right, 4.0f, 1.9f, botMaterial, eventBus),
                SpawnTargetBot(3, new Vector3(0f, 0f, 12f), Vector3.right, 2.5f, 1.1f, botMaterial, eventBus),
                SpawnTargetBot(4, new Vector3(-2f, 0f, 18f), Vector3.forward, 3.5f, 1.7f, botMaterial, eventBus)
            };

            if (registerTargetCallback != null)
            {
                for (var i = 0; i < bots.Count; i++)
                {
                    registerTargetCallback(bots[i]);
                }
            }

            return new ArenaWorldHandle(playerController, weaponController, bots);
        }

        private static ArenaTargetBot SpawnTargetBot(
            int id,
            Vector3 position,
            Vector3 patrolAxis,
            float amplitude,
            float speed,
            Material material,
            EventBus bus)
        {
            var botGo = new GameObject($"TrainingBot_{id}");
            botGo.layer = 10; // AimAssistTarget layer
            botGo.tag = "EnemyTarget";

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "BodyMesh";
            body.layer = 10;
            body.transform.SetParent(botGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            var renderer = body.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            var bot = botGo.AddComponent<ArenaTargetBot>();
            bot.Configure(id, position, patrolAxis, amplitude, speed, bus);
            return bot;
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            if (shader == null)
            {
                return null;
            }

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else if (mat.HasProperty("_Color"))
            {
                mat.color = color;
            }

            return mat;
        }
    }
}
