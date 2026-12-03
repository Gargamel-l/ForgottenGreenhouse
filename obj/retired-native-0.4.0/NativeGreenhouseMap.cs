using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Wish;
using UnityGrid = UnityEngine.Grid;
using Object = UnityEngine.Object;

namespace ForgottenGreenhouse
{
    internal sealed class NativeGreenhouseMap : IDisposable
    {
        private const int GroundColumns = 42, GroundRows = 28;
        private const int HallColumns = 30, HallRows = 20;
        private readonly List<Tile> tiles = new List<Tile>();
        private readonly NativeGreenhouseProps props;
        private readonly Transform parent;
        private readonly Camera camera;
        private readonly Func<Vector2, Vector3> world;
        private readonly List<GameObject> seedlings = new List<GameObject>();
        private readonly List<GameObject> flowers = new List<GameObject>();
        private readonly Action<string> report;

        internal NativeGreenhouseMap(Transform parent, Camera camera, Func<Vector2, Vector3> world,
            bool grounds, NativeGreenhouseTiles palette, Action<string> report)
        {
            this.parent = parent;
            this.camera = camera;
            this.world = world;
            this.report = report;
            props = new NativeGreenhouseProps(report);
            try
            {
                if (grounds)
                {
                    MakeGrounds(palette);
                    DressGrounds();
                }
                else
                {
                    MakeHall(palette);
                    DressHall();
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void MakeGrounds(NativeGreenhouseTiles palette)
        {
            Sprite grass = palette.Grass;
            if (grass == null) throw new InvalidOperationException("No installed ForestA grass tile is available.");

            UnityGrid grid = MakeGrid(GroundColumns, GroundRows);
            Tilemap surface = CreateTilemap("Трава и брусчатка", grid, -30000);
            Tile lawn = TileFor(grass, grid);
            Tile pavers = TileFor(palette.Pavers, grid);
            Tile bank = TileFor(palette.Shore, grid);
            Tile water = palette.WaterMaterial == null ? TileFor(palette.Water, grid) : null;
            Tilemap shore = bank == null ? null : CreateTilemap("Берег пруда", grid, -29999);
            Tilemap pond = water == null ? null : CreateTilemap("Вода пруда", grid, -29998);
            if (pavers == null || (water == null && palette.WaterMaterial == null))
                throw new InvalidOperationException("The installed paving or pond asset could not be loaded.");
            Tile[] pavingVariants = Variants(palette.PavingTiles, pavers, grid);

            var surfaceTiles = new TileBase[GroundColumns * GroundRows];
            var shoreTiles = new TileBase[surfaceTiles.Length];
            var waterTiles = new TileBase[surfaceTiles.Length];
            for (int y = 0; y < GroundRows; y++)
            {
                for (int x = 0; x < GroundColumns; x++)
                {
                    int index = y * GroundColumns + x;
                    Vector2 point = TileCenter(x, y, GroundColumns, GroundRows);
                    surfaceTiles[index] = IsPath(point)
                        ? pavingVariants[NeighborMask(x, y, GroundColumns, GroundRows, IsPath)] : lawn;
                    if (IsPond(point))
                        waterTiles[index] = water;
                    else if (IsBank(point))
                        shoreTiles[index] = bank;
                }
            }

            BoundsInt bounds = new BoundsInt(0, 0, 0, GroundColumns, GroundRows, 1);
            surface.SetTilesBlock(bounds, surfaceTiles);
            if (shore != null) shore.SetTilesBlock(bounds, shoreTiles);
            if (pond != null) pond.SetTilesBlock(bounds, waterTiles);
            else DrawPondMaterial(grid, palette.WaterMaterial);
        }

        private void MakeHall(NativeGreenhouseTiles palette)
        {
            UnityGrid grid = MakeGrid(HallColumns, HallRows);
            Tilemap floor = CreateTilemap("Пол и грядки", grid, -30000);
            Tile paving = TileFor(palette.Indoor != null ? palette.Indoor : palette.Pavers, grid);
            Tile soil = TileFor(palette.Soil, grid);
            if (paving == null || soil == null)
                throw new InvalidOperationException("The installed indoor or field tile is unavailable.");

            Tile[] soilVariants = Variants(palette.SoilTiles, soil, grid);
            var layout = new TileBase[HallColumns * HallRows];
            for (int y = 0; y < HallRows; y++)
            {
                for (int x = 0; x < HallColumns; x++)
                {
                    Vector2 point = TileCenter(x, y, HallColumns, HallRows);
                    if (point.x < 0.064f || point.x > 0.937f || point.y < 0.18f) continue;
                    if (point.y > 0.91f && (point.x < 0.443f || point.x > 0.557f)) continue;
                    layout[y * HallColumns + x] = IsBed(point)
                        ? soilVariants[NeighborMask(x, y, HallColumns, HallRows, IsBed)] : paving;
                }
            }
            floor.SetTilesBlock(new BoundsInt(0, 0, 0, HallColumns, HallRows, 1), layout);
        }

        private UnityGrid MakeGrid(int columns, int rows)
        {
            UnityGrid grid = new GameObject("Сетка оранжереи").AddComponent<UnityGrid>();
            grid.transform.SetParent(parent, false);
            Vector3 bottom = world(new Vector2(0, 1));
            Vector3 top = world(new Vector2(1, 0));
            grid.transform.position = bottom + camera.transform.forward * 3f;
            grid.cellSize = new Vector3((top.x - bottom.x) / columns, (top.y - bottom.y) / rows, 1);
            return grid;
        }

        private static Tilemap CreateTilemap(string name, UnityGrid grid, int order)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(grid.transform, false);
            Tilemap map = child.AddComponent<Tilemap>();
            var renderer = child.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = order;
            renderer.mode = TilemapRenderer.Mode.Chunk;
            return map;
        }

        private Tile TileFor(Sprite sprite, UnityGrid grid)
        {
            if (sprite == null) return null;
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            Vector3 source = sprite.bounds.size;
            var scale = new Vector3(grid.cellSize.x / source.x, grid.cellSize.y / source.y, 1f);
            Vector3 offset = -Vector3.Scale(sprite.bounds.center, scale);
            tile.transform = Matrix4x4.TRS(offset, Quaternion.identity, scale);
            tiles.Add(tile);
            return tile;
        }

        private Tile[] Variants(TileBase[] options, Tile fallback, UnityGrid grid)
        {
            var variants = new Tile[16];
            for (int mask = 0; mask < variants.Length; mask++)
                variants[mask] = TileFor(NativeGreenhouseTiles.SpriteFor(options, mask), grid) ?? fallback;
            return variants;
        }

        private static int NeighborMask(int x, int y, int columns, int rows, Func<Vector2, bool> matches)
        {
            int mask = 0;
            if (x + 1 < columns && matches(TileCenter(x + 1, y, columns, rows))) mask |= 1;
            if (x > 0 && matches(TileCenter(x - 1, y, columns, rows))) mask |= 2;
            if (y + 1 < rows && matches(TileCenter(x, y + 1, columns, rows))) mask |= 4;
            if (y > 0 && matches(TileCenter(x, y - 1, columns, rows))) mask |= 8;
            return mask;
        }

        private void DrawPondMaterial(UnityGrid grid, Material material)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            var coordinates = new List<Vector2>();
            for (int y = 0; y < GroundRows; y++)
            {
                for (int x = 0; x < GroundColumns; x++)
                {
                    if (!IsPond(TileCenter(x, y, GroundColumns, GroundRows))) continue;
                    Vector3 lower = grid.CellToLocal(new Vector3Int(x, y, 0));
                    Vector3 upper = grid.CellToLocal(new Vector3Int(x + 1, y + 1, 0));
                    int index = vertices.Count;
                    vertices.Add(lower);
                    vertices.Add(new Vector3(lower.x, upper.y, 0));
                    vertices.Add(upper);
                    vertices.Add(new Vector3(upper.x, lower.y, 0));
                    coordinates.Add(new Vector2(x, y));
                    coordinates.Add(new Vector2(x, y + 1));
                    coordinates.Add(new Vector2(x + 1, y + 1));
                    coordinates.Add(new Vector2(x + 1, y));
                    indices.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
                }
            }

            var mesh = new Mesh { name = "Край пруда" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coordinates);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            var water = new GameObject("Пруд");
            water.transform.SetParent(grid.transform, false);
            water.transform.localPosition = -camera.transform.forward * 0.02f;
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -29998;
            pondMesh = mesh;
        }

        private Mesh pondMesh;

        private void DressGrounds()
        {
            Prop(ItemID.GreenhouseSpring, 0.503f, 0.482f, 6.1f, -5);
            Prop(ItemID.WoodenBench, 0.165f, 0.595f);
            Prop(ItemID.FlowerPlanter, 0.132f, 0.630f);
            Prop(ItemID.FlowerPlanter, 0.208f, 0.612f);
            Prop(ItemID.FlowerPlanter, 0.438f, 0.487f);
            Prop(ItemID.FlowerPlanter, 0.566f, 0.487f);
            FenceRow(0.105f, 0.173f, 0.416f, 3);
            FenceRow(0.108f, 0.187f, 0.703f, 4);
            DressForestEdge();
        }

        private void DressForestEdge()
        {
            var candidates = new List<Component>();
            candidates.AddRange(Object.FindObjectsOfType<DecorativeTree>());
            candidates.AddRange(Object.FindObjectsOfType<BigTree>());
            candidates.AddRange(Object.FindObjectsOfType<ForageTree>());
            candidates.AddRange(Object.FindObjectsOfType<Tree>());
            candidates.RemoveAll(tree => tree == null
                || (tree.gameObject.scene.name != "ForestA" && !(tree is Decoration
                && ((Decoration)tree).sceneID == 46)));
            candidates.Sort(delegate(Component a, Component b) { return string.CompareOrdinal(a.name, b.name); });
            if (candidates.Count == 0)
            {
                if (report != null) report("No ForestA tree visuals available for the greenhouse edge.");
                return;
            }

            float[,] border =
            {
                {0.022f, 0.185f}, {0.138f, 0.113f}, {0.256f, 0.115f}, {0.364f, 0.090f}, {0.476f, 0.075f},
                {0.596f, 0.086f}, {0.703f, 0.105f}, {0.810f, 0.112f}, {0.939f, 0.156f}, {0.987f, 0.290f},
                {0.013f, 0.350f}, {0.021f, 0.520f}, {0.044f, 0.737f}, {0.094f, 0.932f}, {0.212f, 0.979f},
                {0.334f, 0.991f}, {0.421f, 1.005f}, {0.574f, 1.004f}, {0.674f, 0.987f}, {0.802f, 0.974f},
                {0.935f, 0.925f}, {0.971f, 0.775f}, {0.998f, 0.595f}, {0.991f, 0.460f}
            };
            for (int i = 0; i < border.GetLength(0); i++)
            {
                Vector3 point = world(new Vector2(border[i, 0], border[i, 1]));
                float width = 3.8f + (i % 4) * 0.25f;
                props.AddSceneVisual(candidates[(i * 7) % candidates.Count], parent, point,
                    camera.transform.rotation, width, border[i, 1] > 0.88f ? 25 : -2);
            }
        }

        private void DressHall()
        {
            Prop(ItemID.PlantRack, 0.199f, 0.292f, 3.2f);
            Prop(ItemID.SmallWoodenBookshelf, 0.305f, 0.29f, 2.4f);
            Prop(ItemID.WoodenTable, 0.824f, 0.319f, 3.7f);
            Prop(ItemID.WoodenStool, 0.894f, 0.316f);
            Prop(ItemID.SmallPottedBush, 0.682f, 0.303f);
            Prop(ItemID.LineofPipes, 0.137f, 0.574f, 2.2f);
            Prop(ItemID.TShapedPipe, 0.161f, 0.588f, 0.95f);
            Prop(ItemID.WoodenBarrel, 0.128f, 0.891f);
            Prop(ItemID.FlowerPlanter, 0.860f, 0.881f);
            for (int i = 0; i < 4; i++)
            {
                float x = 0.172f + i * 0.216f;
                AddHousePart(ItemID.GreenhouseWalls, x, 0.247f, 6.3f, -22);
                AddHousePart(ItemID.GreenhouseWindows, x, 0.215f, 5.23f, -20);
            }
            FenceRow(0.101f, 0.435f, 0.93f, 9);
            FenceRow(0.565f, 0.899f, 0.93f, 9);

            float[] rows = { 0.437f, 0.489f, 0.689f, 0.744f };
            float[] columns = { 0.180f, 0.250f, 0.322f, 0.682f, 0.754f, 0.823f };
            foreach (float row in rows)
            {
                foreach (float col in columns)
                {
                    Vector3 point = world(new Vector2(col, row));
                    seedlings.Add(props.AddPlant(ItemID.MoonplantSeeds, parent, point, camera.transform.rotation, false));
                    flowers.Add(props.AddPlant(ItemID.MoonplantSeeds, parent, point, camera.transform.rotation, true));
                }
            }
        }

        private void AddHousePart(int id, float x, float y, float width, int order)
        {
            PSS.Database.GetData<PlayerHouseStructureData>(id, delegate(PlayerHouseStructureData data)
            {
                if (parent == null || data == null || data.tier1Sprite == null) return;
                var panel = new GameObject("Окна оранжереи");
                panel.transform.SetParent(parent, false);
                Vector3 point = world(new Vector2(x, y));
                panel.transform.position = point - camera.transform.up * data.tier1Sprite.bounds.min.y
                    * (width / data.tier1Sprite.bounds.size.x);
                panel.transform.rotation = camera.transform.rotation;
                panel.transform.localScale = Vector3.one * (width / data.tier1Sprite.bounds.size.x);
                var sprite = panel.AddComponent<SpriteRenderer>();
                sprite.sprite = data.tier1Sprite;
                sprite.sortingOrder = order;
            }, delegate { });
        }

        private GameObject Prop(int id, float x, float y, float width = 0, int order = -7)
        {
            return props.Add(id, parent, world(new Vector2(x, y)), camera.transform.rotation, width, order);
        }

        private void FenceRow(float start, float end, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var links = NativeGreenhouseProps.FenceLinks.None;
                if (i > 0) links |= NativeGreenhouseProps.FenceLinks.Left;
                if (i < count - 1) links |= NativeGreenhouseProps.FenceLinks.Right;
                float x = Mathf.Lerp(start, end, i / (float)(count - 1));
                props.Add(ItemID.WoodenFence, parent, world(new Vector2(x, y)), camera.transform.rotation,
                    width: (world(new Vector2(end, y)).x - world(new Vector2(start, y)).x) / (count - 1),
                    order: -2, links: links);
            }
        }

        internal GameObject AddJournal()
        {
            return Prop(ItemID.PurpleBook, 0.83f, 0.25f, 0.62f, 2);
        }

        internal void ShowFlowers(bool blooming)
        {
            foreach (GameObject plant in seedlings) plant.SetActive(!blooming);
            foreach (GameObject flower in flowers) flower.SetActive(blooming);
        }

        internal static bool IsPond(Vector2 point)
        {
            int x = Mathf.FloorToInt(point.x * GroundColumns);
            int y = Mathf.FloorToInt((1f - point.y) * GroundRows);
            Vector2 cell = TileCenter(x, y, GroundColumns, GroundRows);
            return PondBounds.Contains(cell) && PondShape(cell) < 1;
        }

        private static bool IsBank(Vector2 point)
        {
            return PondShape(point) < 1.26f;
        }

        private static float PondShape(Vector2 point)
        {
            float y = (point.y - .657f) / .115f;
            float x = (point.x - .788f) / .128f + y * .55f;
            return x * x + y * y;
        }

        private static readonly Rect PondBounds = Rect.MinMaxRect(0.641f, 0.524f, 0.931f, 0.775f);

        private static bool IsPath(Vector2 point)
        {
            bool loop = point.x > .330f && point.x < .678f && point.y > .162f && point.y < .548f
                && !(point.x > .380f && point.x < .622f && point.y > .219f && point.y < .491f);
            bool trail = point.x > .450f && point.x < .550f && point.y >= .485f;
            bool seatPath = point.x > .151f && point.x < .363f && point.y > .586f && point.y < .636f;
            bool turn = point.x > .309f && point.x < .365f && point.y > .498f && point.y < .636f;
            return loop || trail || seatPath || turn;
        }

        private static bool IsBed(Vector2 point)
        {
            return ((point.x >= .131f && point.x < .361f) || (point.x >= .638f && point.x < .878f))
                && ((point.y >= .378f && point.y < .525f) || (point.y >= .632f && point.y < .792f));
        }

        private static Vector2 TileCenter(int x, int y, int columns, int rows)
        {
            return new Vector2((x + .5f) / columns, 1f - (y + .5f) / rows);
        }

        public void Dispose()
        {
            props.Dispose();
            foreach (Tile tile in tiles) Object.Destroy(tile);
            if (pondMesh != null) Object.Destroy(pondMesh);
        }
    }
}
