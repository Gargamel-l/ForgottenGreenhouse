using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private const string Forest = "ForestA";
        private const int ForestBuildIndex = 46;
        private static readonly FieldInfo TreeFruit = AccessTools.Field(typeof(ForageTree), "fruitItem");
        private ConfigEntry<string> entranceCoordinates;

        private static bool IsForest()
        {
            return ScenePortalManager.ActiveSceneIndex == ForestBuildIndex
                || string.Equals(ScenePortalManager.ActiveSceneName, Forest, StringComparison.OrdinalIgnoreCase);
        }

        private void MarkEntrance(Player player)
        {
            if (Inside || !IsForest() || TravelBlock(player) != null) return;
            Vector3 point = player.transform.position;
            entranceCoordinates.Value = string.Format(CultureInfo.InvariantCulture, "{0:R},{1:R}", point.x, point.y);
            SelectTarget(null, null);
            target = Stop.None;
            ClearGate();
            searchAfter = 0;
            Notify("Здесь начинается тропа к забытой оранжерее.");
        }

        private bool FindEntrancePoint(Player player, out Vector2 point)
        {
            point = Vector2.zero;
            string[] parts = entranceCoordinates.Value.Split(',');
            if (parts.Length == 2
                && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out point.x)
                && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out point.y)
                && !float.IsNaN(point.x) && !float.IsNaN(point.y) && !float.IsInfinity(point.x) && !float.IsInfinity(point.y))
                return true;

            if (TreeFruit == null) return false;
            var trees = new List<Vector2>();
            foreach (ForageTree tree in FindObjectsOfType<ForageTree>())
            {
                var fruit = TreeFruit.GetValue(tree) as ItemData;
                if (fruit == null || fruit.id != ItemID.Orange) continue;
                if (tree.gameObject.scene.buildIndex != ForestBuildIndex && tree.sceneID != ForestBuildIndex) continue;
                trees.Add(tree.transform.position);
            }

            float up = Mathf.Max(0.35f, Mathf.Abs(player.Camera.transform.up.y));
            return MatchOrangeGrove(trees, up, out point);
        }

        internal static bool MatchOrangeGrove(List<Vector2> trees, float up, out Vector2 point)
        {
            // Compare the tree roots in the reference clearing in units of the upper pair's spacing.
            var landmarks = new[]
            {
                new Vector2(0.25f, -0.75f),
                new Vector2(1.74f, 0.25f),
                new Vector2(1.77f, -0.50f)
            };
            point = Vector2.zero;
            float best = 0.13f;
            float second = float.PositiveInfinity;
            foreach (Vector2 left in trees)
            {
                foreach (Vector2 right in trees)
                {
                    float width = right.x - left.x;
                    if (width < 3 || width > 18 || Mathf.Abs(right.y - left.y) * up / width > 0.10f) continue;
                    float total = 0;
                    foreach (Vector2 landmark in landmarks)
                    {
                        float closest = float.PositiveInfinity;
                        foreach (Vector2 tree in trees)
                        {
                            if (tree == left || tree == right) continue;
                            Vector2 local = new Vector2((tree.x - left.x) / width, (tree.y - left.y) * up / width);
                            closest = Mathf.Min(closest, (local - landmark).sqrMagnitude);
                        }
                        total += closest;
                    }
                    if (total >= best)
                    {
                        second = Mathf.Min(second, total);
                        continue;
                    }
                    second = best;
                    best = total;
                    point = left + new Vector2(0.95f * width, -0.82f * width / up);
                }
            }
            return best < 0.13f && second - best > 0.015f;
        }
    }
}
