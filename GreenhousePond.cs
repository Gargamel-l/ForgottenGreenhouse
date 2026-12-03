using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Wish;
using Object = UnityEngine.Object;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private void AddPondPatches()
        {
            harmony.Patch(AccessTools.Method(typeof(FishingRod), "CheckForWater"),
                postfix: new HarmonyMethod(typeof(Greenhouse), "CheckPondCast"));
            Patch(typeof(FishingRod), "GetBobberHeight", "KeepPondAim");
            harmony.Patch(AccessTools.Method(typeof(Bobber), "Bobbing"),
                postfix: new HarmonyMethod(typeof(Greenhouse), "WatchPondBobber"));
        }

        private static GreenhousePond PondFor(FishingRod rod)
        {
            if (active == null || active.transitioning || !active.Inside
                || rod == null || rod.Player != active.visitor) return null;
            return active.room.Pond;
        }

        private static void CheckPondCast(FishingRod __instance, Vector2 currentPosition,
            float ____power, Vector2 ___offset, ref bool __result)
        {
            GreenhousePond pond = PondFor(__instance);
            if (pond == null) return;
            // Check the actual landing point. The normal tile check looks a little farther than the animation.
            Vector2 displacement = new Vector2(___offset.x, ___offset.y * 1.4142135f);
            __result = pond.Contains(currentPosition + displacement * (__instance.ThrowDistance * ____power));
        }

        private static void WatchPondBobber(Bobber __instance, bool bobbing)
        {
            if (!bobbing || !__instance.isActiveAndEnabled) return;
            GreenhousePond pond = PondFor(__instance.FishingRod);
            if (pond != null) pond.Watch(__instance);
        }

        private static bool KeepPondAim(FishingRod __instance, ref float __result)
        {
            GreenhousePond pond = PondFor(__instance);
            if (pond == null) return true;
            // The pond is at the map's ground level. Keep the aim from the release check.
            __result = pond.SurfaceHeight;
            return false;
        }
    }

    internal sealed class GreenhousePond : IDisposable
    {
        internal static readonly Vector2[] Shore =
        {
            new Vector2(0.657f, 0.666f), new Vector2(0.672f, 0.620f),
            new Vector2(0.703f, 0.602f), new Vector2(0.760f, 0.580f),
            new Vector2(0.785f, 0.557f), new Vector2(0.826f, 0.544f),
            new Vector2(0.852f, 0.519f), new Vector2(0.891f, 0.524f),
            new Vector2(0.931f, 0.568f), new Vector2(0.927f, 0.635f),
            new Vector2(0.898f, 0.657f), new Vector2(0.882f, 0.705f),
            new Vector2(0.825f, 0.748f), new Vector2(0.788f, 0.769f),
            new Vector2(0.731f, 0.767f), new Vector2(0.691f, 0.746f),
            new Vector2(0.670f, 0.720f)
        };

        internal static readonly Vector2[] Water =
        {
            new Vector2(0.674f, 0.673f), new Vector2(0.686f, 0.636f),
            new Vector2(0.718f, 0.619f), new Vector2(0.777f, 0.605f),
            new Vector2(0.799f, 0.575f), new Vector2(0.839f, 0.566f),
            new Vector2(0.859f, 0.537f), new Vector2(0.889f, 0.543f),
            new Vector2(0.919f, 0.576f), new Vector2(0.920f, 0.620f),
            new Vector2(0.887f, 0.649f), new Vector2(0.867f, 0.702f),
            new Vector2(0.810f, 0.743f), new Vector2(0.778f, 0.756f),
            new Vector2(0.733f, 0.754f), new Vector2(0.697f, 0.734f)
        };

        private static readonly int[] Species =
        {
            ItemID.Carp, ItemID.BlueGill, ItemID.GoldFish, ItemID.RainbowTrout
        };
        private static readonly Vector2 WaterCenter = new Vector2(0.792f, 0.674f);
        private static readonly FieldInfo NativeFish = AccessTools.Field(typeof(FishSpawnManager), "_fish");
        private static readonly Action<Fish, Collider2D> CheckBite =
            AccessTools.MethodDelegate<Action<Fish, Collider2D>>(AccessTools.Method(typeof(Fish), "OnTriggerStay2D"));

        private readonly Transform parent;
        private readonly Func<Vector2, Vector3> worldPoint;
        private readonly Func<Vector3, Vector2> mapPoint;
        private readonly List<Fish> templates = new List<Fish>();
        private Bobber bobber;
        private Fish fish;
        private GameObject fishObject;
        private float settleAt;

        internal GreenhousePond(Transform parent, Func<Vector2, Vector3> worldPoint, Func<Vector3, Vector2> mapPoint)
        {
            this.parent = parent;
            this.worldPoint = worldPoint;
            this.mapPoint = mapPoint;
            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer < 0) return;
            var surface = new GameObject("Вода пруда");
            surface.layer = waterLayer;
            surface.transform.SetParent(parent, false);
            surface.transform.position = worldPoint(WaterCenter);
            var collider = surface.AddComponent<PolygonCollider2D>();
            var path = new Vector2[Water.Length];
            for (int i = 0; i < path.Length; i++) path[i] = worldPoint(Water[i]) - surface.transform.position;
            collider.isTrigger = true;
            collider.SetPath(0, path);
        }

        internal bool Contains(Vector2 position) { return InOutline(mapPoint(position), Water); }
        internal float SurfaceHeight { get { return worldPoint(WaterCenter).z; } }

        internal static bool InOutline(Vector2 point, Vector2[] outline)
        {
            bool inside = false;
            for (int i = 0, previous = outline.Length - 1; i < outline.Length; previous = i++)
            {
                Vector2 a = outline[previous], b = outline[i];
                if ((a.y > point.y) != (b.y > point.y)
                    && point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                    inside = !inside;
            }
            return inside;
        }

        internal void Watch(Bobber next)
        {
            Dispose();
            bobber = next;
            // Native bobbing begins half a second before the horizontal tween finishes.
            settleAt = Time.time + 0.65f;
        }

        internal void Update()
        {
            if (bobber == null || Time.time < settleAt) return;
            FishingRod rod = bobber.FishingRod;
            if (fish != null && rod != null && rod.CurrentFishBeingCaught == fish) return;
            if (!bobber.gameObject.activeInHierarchy || rod == null)
            {
                Dispose();
                return;
            }
            if (fish != null)
            {
                if (rod.TargetFish == null && rod.ReadyForFish && !rod.Reeling && !fish.Caught)
                {
                    Collider2D lure = bobber.GetComponent<Collider2D>();
                    if (lure != null) CheckBite(fish, lure);
                }
                return;
            }

            Vector2 landed = mapPoint(bobber.transform.position);
            if (!rod.ReadyForFish || rod.Reeling || !InOutline(landed, Water))
            {
                Dispose();
                return;
            }
            FishSpawnManager manager = FishSpawnManager.Instance;
            if (manager == null || !PlaySettingsManager.PlaySettings.spawnFish)
            {
                bobber = null;
                return;
            }
            if (templates.Count == 0)
            {
                foreach (Fish template in (List<Fish>)NativeFish.GetValue(manager))
                    if (template != null && template.fishData != null
                        && Array.IndexOf(Species, template.fishData.id) >= 0)
                        templates.Add(template);
                if (templates.Count == 0)
                {
                    bobber = null;
                    return;
                }
            }
            Vector2 home = Vector2.MoveTowards(landed, WaterCenter, 0.034f);
            if (!InOutline(home, Water)) home = landed;
            fish = Object.Instantiate(templates[UnityEngine.Random.Range(0, templates.Count)],
                worldPoint(home), Quaternion.identity, parent);
            fishObject = fish.gameObject;
            fish.Scene = ScenePortalManager.ActiveSceneName;
            fish.SetAIState(AIState.Still);
        }

        public void Dispose()
        {
            if (fish != null)
            {
                fish.StartMinigame();
                fish.Flee();
            }
            if (fishObject != null) Object.Destroy(fishObject);
            fishObject = null;
            fish = null;
            bobber = null;
        }
    }
}
