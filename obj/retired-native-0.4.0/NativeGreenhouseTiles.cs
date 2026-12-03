using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Wish;

namespace ForgottenGreenhouse
{
    internal sealed class NativeGreenhouseTiles : IDisposable
    {
        private static readonly FieldInfo PlacedTiles = AccessTools.Field(typeof(TileManager), "tiles");
        private static readonly FieldInfo HoedTiles = AccessTools.Field(typeof(TileManager), "hoedTiles");
        private static readonly FieldInfo WaterShader = AccessTools.Field(typeof(Water), "_liquidMaterial");
        private static readonly int[] TileForNeighbors = { 15, 12, 14, 13, 11, 8, 10, 9, 3, 0, 2, 1, 7, 4, 6, 5 };
        private const int MaxSamplesPerMap = 24000;
        private static Material riverWater;
        private readonly List<AsyncOperationHandle<IAssetBundleResource>> bundles =
            new List<AsyncOperationHandle<IAssetBundleResource>>();

        internal Sprite Grass { get; private set; }
        internal Sprite Pavers { get; private set; }
        internal Sprite Water { get; private set; }
        internal Sprite Shore { get; private set; }
        internal Sprite Indoor { get; private set; }
        internal Sprite Soil { get; private set; }
        internal Material WaterMaterial { get; private set; }
        internal TileBase[] PavingTiles { get; private set; }
        internal TileBase[] IndoorTiles { get; private set; }
        internal TileBase[] SoilTiles { get; private set; }
        internal Sprite[] ShoreTiles { get; private set; }

        internal static void CaptureRiverWater()
        {
            if (riverWater != null) return;
            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material != null && string.Equals(material.name, "RiverWater", StringComparison.OrdinalIgnoreCase))
                {
                    riverWater = material;
                    return;
                }
            }
        }

        internal static NativeGreenhouseTiles TryLoad(Action<string> report)
        {
            var result = new NativeGreenhouseTiles();
            CaptureRiverWater();
            result.WaterMaterial = riverWater;
            var pool = new Dictionary<Sprite, TerrainSprite>();
            var maps = new HashSet<Tilemap>();
            Scene source = SceneManager.GetSceneByName("ForestA");
            if (source.isLoaded)
            {
                foreach (GameObject root in source.GetRootGameObjects())
                {
                    foreach (Tilemap map in root.GetComponentsInChildren<Tilemap>(true))
                        maps.Add(map);
                    if (result.WaterMaterial == null)
                        result.WaterMaterial = FindWater(root.GetComponentsInChildren<Wish.Water>(true));
                }
            }

            GameManager game = GameManager.Instance;
            if (game != null && game.TileMaps != null)
            {
                foreach (Tilemap map in game.TileMaps)
                    if (map != null) maps.Add(map);
            }

            Vector3 playerPosition = Player.Instance == null ? Vector3.zero : Player.Instance.transform.position;
            foreach (Tilemap map in maps)
                InspectMap(map, playerPosition, pool, report);

            foreach (Sprite sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (sprite != null && !pool.ContainsKey(sprite) && LooksLikeTerrain(sprite))
                    pool.Add(sprite, new TerrainSprite(sprite));
            }

            TileManager tileManager = TileManager.Instance;
            var tiles = tileManager == null || PlacedTiles == null
                ? null : PlacedTiles.GetValue(tileManager) as List<List<TileBase>>;
            var soil = tileManager == null || HoedTiles == null
                ? null : HoedTiles.GetValue(tileManager) as List<TileBase>;
            result.PavingTiles = TileGroup(tiles, TileInfo.Brick);
            result.IndoorTiles = TileGroup(tiles, TileInfo.BrownTiledFloor);
            result.SoilTiles = soil == null ? new TileBase[0] : soil.ToArray();

            if (Pick(pool.Values, GrassSuitability) == null)
                result.LoadSprites(pool, "otherassets_assets_player_farm_grass_bundle_", report);
            if (Pick(pool.Values, ShoreSuitability) == null)
                result.LoadSprites(pool, "otherassets_assets_humantiles_clifs_update1_spring_", report);
            if (result.WaterMaterial == null)
                result.WaterMaterial = FindWater(UnityEngine.Object.FindObjectsOfType<Wish.Water>());
            if (result.WaterMaterial == null && Pick(pool.Values, WaterSuitability) == null)
                result.LoadSprites(pool, "otherassets_assets_beach_water_tiles_", report);
            if (SpriteFor(result.PavingTiles, 15) == null && Pick(pool.Values, PaverSuitability) == null)
                result.LoadSprites(pool, "otherassets_assets_sunhaven_town_center_tiles_", report);

            result.Grass = Pick(pool.Values, GrassSuitability);
            result.ShoreTiles = pool.Values.Where(candidate => IsShoreAtlas(candidate.Name))
                .OrderBy(candidate => candidate.Sprite.name, StringComparer.Ordinal)
                .Select(candidate => candidate.Sprite).ToArray();
            result.Shore = Pick(pool.Values, ShoreSuitability);
            result.Water = Pick(pool.Values, WaterSuitability);
            result.Pavers = SpriteFor(result.PavingTiles, 15) ?? Pick(pool.Values, PaverSuitability);
            result.Indoor = SpriteFor(result.IndoorTiles, 15) ?? result.Pavers;
            result.Soil = SpriteFor(result.SoilTiles, 15);

            if (report != null)
                report("Native terrain selected grass=" + Label(result.Grass)
                    + ", pavers=" + Label(result.Pavers)
                    + ", floor=" + Label(result.Indoor)
                    + ", soil=" + Label(result.Soil)
                    + ", water=" + Label(result.Water)
                    + ", water material=" + Label(result.WaterMaterial)
                    + ", shore=" + Label(result.Shore)
                    + "; " + result.ShoreTiles.Length + " shore sprite variants, "
                    + result.PavingTiles.Length + " path variants, " + result.IndoorTiles.Length
                    + " floor variants, " + result.SoilTiles.Length + " soil variants.");
            return result;
        }

        private void LoadSprites(Dictionary<Sprite, TerrainSprite> pool, string bundleName, Action<string> report)
        {
            IResourceLocation location = FindBundle(bundleName);
            if (location == null) return;
            AsyncOperationHandle<IAssetBundleResource> handle = default(AsyncOperationHandle<IAssetBundleResource>);
            try
            {
                // Use the same provider and operation cache as Addressables, even for
                // atlases present only as dependencies of other registered assets.
                handle = Addressables.ResourceManager.ProvideResource<IAssetBundleResource>(location);
                IAssetBundleResource resource = handle.WaitForCompletion();
                AssetBundle bundle = resource == null ? null : resource.GetAssetBundle();
                if (bundle == null) return;
                int before = pool.Count;
                foreach (string path in bundle.GetAllAssetNames())
                {
                    foreach (Sprite sprite in bundle.LoadAssetWithSubAssets<Sprite>(path))
                        if (sprite != null) Candidate(pool, sprite);
                }
                if (pool.Count == before)
                {
                    foreach (Sprite sprite in bundle.LoadAllAssets<Sprite>())
                        if (sprite != null) Candidate(pool, sprite);
                }
                bundles.Add(handle);
                handle = default(AsyncOperationHandle<IAssetBundleResource>);
                if (report != null)
                    report("Native tile atlas " + location.PrimaryKey + ": " + (pool.Count - before) + " new sprite references.");
            }
            catch (Exception error)
            {
                if (report != null) report("Native tile atlas unavailable: " + location.PrimaryKey + " (" + error.Message + ").");
            }
            finally
            {
                if (handle.IsValid()) Addressables.Release(handle);
            }
        }

        private static IResourceLocation FindBundle(string prefix)
        {
            foreach (IResourceLocator locator in Addressables.ResourceLocators)
            {
                foreach (object key in locator.Keys)
                {
                    string text = key as string;
                    if (text == null || !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    IList<IResourceLocation> locations;
                    if (locator.Locate(key, typeof(IAssetBundleResource), out locations) && locations.Count > 0)
                        return locations[0];
                }
            }
            return null;
        }

        public void Dispose()
        {
            foreach (AsyncOperationHandle<IAssetBundleResource> handle in bundles)
                if (handle.IsValid()) Addressables.Release(handle);
            bundles.Clear();
        }

        // The stock path mask is east=1, west=2, north=4, south=8.
        internal static Sprite SpriteFor(TileBase[] options, int neighborMask)
        {
            if (options == null || options.Length == 0) return null;
            int preferred = TileForNeighbors[neighborMask & 15];
            if (preferred < options.Length)
            {
                Sprite sprite = SpriteFor(options[preferred]);
                if (sprite != null) return sprite;
            }
            foreach (TileBase tile in options)
            {
                Sprite sprite = SpriteFor(tile);
                if (sprite != null) return sprite;
            }
            return null;
        }

        private static Sprite SpriteFor(TileBase tile)
        {
            var flat = tile as Tile;
            if (flat != null) return flat.sprite;
            var rule = tile as RuleTile;
            if (rule == null) return null;
            if (rule.m_DefaultSprite != null) return rule.m_DefaultSprite;
            if (rule.m_TilingRules != null)
            {
                foreach (RuleTile.TilingRule entry in rule.m_TilingRules)
                {
                    if (entry.m_Sprites == null) continue;
                    foreach (Sprite sprite in entry.m_Sprites)
                        if (sprite != null) return sprite;
                }
            }
            return null;
        }

        private static TileBase[] TileGroup(List<List<TileBase>> tiles, TileInfo type)
        {
            int index = (int)type - 1;
            if (tiles == null || index < 0 || index >= tiles.Count || tiles[index] == null)
                return new TileBase[0];
            return tiles[index].ToArray();
        }

        private static Material FindWater(IEnumerable<Wish.Water> liquids)
        {
            if (WaterShader == null) return null;
            foreach (Wish.Water liquid in liquids)
            {
                if (liquid == null) continue;
                Material material = WaterShader.GetValue(liquid) as Material;
                if (material != null && !Contains(material.name, "lava"))
                    return material;
            }
            return null;
        }

        private static void InspectMap(Tilemap map, Vector3 focus, Dictionary<Sprite, TerrainSprite> pool, Action<string> report)
        {
            if (map == null) return;
            string name = map.name;
            if (Contains(name, "collision") || Contains(name, "data layer") ||
                Contains(name, "datalayer") || Contains(name, "occlusion") ||
                map.GetComponent<TilemapRenderer>() == null) return;

            BoundsInt bounds = map.cellBounds;
            int filled = 0;
            var visible = new Dictionary<Sprite, int>();
            int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(
                (float)bounds.size.x * bounds.size.y * Mathf.Max(1, bounds.size.z) / MaxSamplesPerMap)));
            for (int z = bounds.zMin; z < bounds.zMax; z++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y += step)
                {
                    for (int x = bounds.xMin; x < bounds.xMax; x += step)
                    {
                        var cell = new Vector3Int(x, y, z);
                        Sprite sprite = map.GetSprite(cell);
                        if (sprite == null) continue;
                        int count;
                        visible.TryGetValue(sprite, out count);
                        visible[sprite] = count + 1;
                        filled++;
                    }
                }
            }

            foreach (KeyValuePair<Sprite, int> entry in visible)
            {
                TerrainSprite candidate = Candidate(pool, entry.Key);
                candidate.MapName += " " + name;
                candidate.Cells += entry.Value;
            }

            Vector3Int origin = map.WorldToCell(focus);
            for (int y = -4; y <= 4; y++)
                for (int x = -4; x <= 4; x++)
                {
                    Sprite local = map.GetSprite(new Vector3Int(origin.x + x, origin.y + y, 0));
                    if (local != null) Candidate(pool, local).NearPlayer++;
                }

            if (report != null && filled > 0)
            {
                string sample = string.Join(", ", visible.OrderByDescending(entry => entry.Value)
                    .Take(10).Select(entry => entry.Key.name + "=" + entry.Value).ToArray());
                report("Native tilemap " + name + ": " + filled + " sampled cells, "
                    + visible.Count + " sprites [" + sample + "].");
            }
        }

        private static TerrainSprite Candidate(Dictionary<Sprite, TerrainSprite> pool, Sprite sprite)
        {
            TerrainSprite candidate;
            if (!pool.TryGetValue(sprite, out candidate))
            {
                candidate = new TerrainSprite(sprite);
                pool.Add(sprite, candidate);
            }
            return candidate;
        }

        private static Sprite Pick(IEnumerable<TerrainSprite> pool, Func<TerrainSprite, int> rate)
        {
            Sprite best = null;
            int bestScore = 0;
            foreach (TerrainSprite candidate in pool)
            {
                int score = rate(candidate);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate.Sprite;
                }
            }
            return best;
        }

        private static int GrassSuitability(TerrainSprite candidate)
        {
            if (string.Equals(candidate.Sprite.name, "HumanClifTiles_32", StringComparison.OrdinalIgnoreCase))
                return 240 + Mathf.Min(20, candidate.Cells);
            string name = candidate.Name;
            if (Contains(name, "decals") || Contains(name, "grass_props") || IsShoreAtlas(name) ||
                Contains(name, "water") || Contains(name, "fence") || Contains(name, "dirt") ||
                Contains(name, "flowers") || Contains(name, "weeds") || Contains(name, "stompgrass") ||
                Contains(name, "elven") || Contains(name, "icon") || candidate.Sprite.rect.width > 48 ||
                candidate.Sprite.rect.height > 48) return 0;
            int score = Contains(name, "player_farm_grass_bundle") ? 120 : Contains(name, "grass") ? 65 : 0;
            if (candidate.Cells > 0 && candidate.NearPlayer > 20)
                score += 30 + Mathf.Min(candidate.NearPlayer, 80);
            if (score > 0) score += Mathf.Min(candidate.Cells, 30);
            if (Contains(candidate.MapName, "grass") || Contains(candidate.MapName, "base")) score += 20;
            return score;
        }

        private static int PaverSuitability(TerrainSprite candidate)
        {
            return candidate.Sprite.rect.width <= 32 && candidate.Sprite.rect.height <= 32
                && (Contains(candidate.Name, "paver") || Contains(candidate.Name, "cobble") ||
                Contains(candidate.Name, "town_center_tiles")) ? 40 + Mathf.Min(20, candidate.Cells) : 0;
        }

        private static int ShoreSuitability(TerrainSprite candidate)
        {
            if (IsShoreAtlas(candidate.Name)) return 50 + Mathf.Min(20, candidate.Cells);
            return Contains(candidate.Name, "shore") || Contains(candidate.Name, "riverbank") ? 35 : 0;
        }

        private static int WaterSuitability(TerrainSprite candidate)
        {
            if (Contains(candidate.Name, "watertiles") || Contains(candidate.Name, "water_tiles"))
            {
                int center = candidate.Sprite.name.EndsWith("_4", StringComparison.Ordinal) ? 15 : 0;
                return 50 + center + Mathf.Min(20, candidate.Cells);
            }
            return 0;
        }

        private static bool LooksLikeTerrain(Sprite sprite)
        {
            string name = sprite.name + " " + (sprite.texture == null ? "" : sprite.texture.name);
            return string.Equals(sprite.name, "HumanClifTiles_32", StringComparison.OrdinalIgnoreCase)
                || Contains(name, "grass") || Contains(name, "paver") || Contains(name, "cobble") ||
                IsShoreAtlas(name) || Contains(name, "shore") || Contains(name, "riverbank") ||
                Contains(name, "water_tiles") || Contains(name, "town_center_tiles");
        }

        private static bool IsShoreAtlas(string name)
        {
            return Contains(name, "humantiles_clifs_update1");
        }

        private static bool Contains(string value, string part)
        {
            return value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Label(UnityEngine.Object value)
        {
            return value == null ? "(unavailable)" : value.name;
        }

        private sealed class TerrainSprite
        {
            internal readonly Sprite Sprite;
            internal readonly string Name;
            internal string MapName = "";
            internal int Cells;
            internal int NearPlayer;

            internal TerrainSprite(Sprite sprite)
            {
                Sprite = sprite;
                Name = sprite.name + " " + (sprite.texture == null ? "" : sprite.texture.name);
            }
        }
    }
}
