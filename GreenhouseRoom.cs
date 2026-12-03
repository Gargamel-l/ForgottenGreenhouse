using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Wish;
using Object = UnityEngine.Object;

namespace ForgottenGreenhouse
{
    internal enum Place { Forest, Grounds, Interior }
    internal enum Stop { None, Trail, Door, Mira, Journal, Valve, Exit, Lantern, Well, PondBank }
    internal enum Chapter
    {
        Arrival, FindJournal, ReturnJournal, Repair, OpenValve, Harvest, Restored,
        CheckLantern, ReportLantern, OfferSoil, GatherSoil, OfferWater, SampleWater, ReportWater, Epilogue
    }

    internal sealed class GreenhouseArt : IDisposable
    {
        private const float MapPixelsPerUnit = 15;
        private const int MiraFrameSize = 48;
        private const int PortraitColumns = 4;
        private const int PortraitRows = 2;
        private static readonly string[] PortraitNames =
            { "spring", "summer", "fall", "winter", "swimsuit", "halloween", "wedding" };
        private readonly List<Object> assets = new List<Object>();
        private readonly Sprite[,] miraFrames, miraWeddingFrames;
        private readonly Sprite[,] miraPortraits = new Sprite[PortraitNames.Length, Enum.GetValues(typeof(MiraEmotion)).Length];
        private readonly Sprite springGrounds, summerGrounds, fallGrounds, winterGrounds;
        internal readonly Sprite Hall, Moonflowers, Trail, TrailSign, Book, Spark, Shadow, QuestPortrait, Lantern, Glow;

        internal GreenhouseArt(string folder)
        {
            try
            {
                summerGrounds = Read(folder, "grounds", new Vector2(0.5f, 0.5f), MapPixelsPerUnit);
                springGrounds = ReadSeasonalGrounds(folder, "grounds-spring");
                fallGrounds = ReadSeasonalGrounds(folder, "grounds-fall");
                winterGrounds = ReadSeasonalGrounds(folder, "grounds-winter");
                Hall = Read(folder, "hall", new Vector2(0.5f, 0.5f), MapPixelsPerUnit);
                Moonflowers = Read(folder, "moonflowers", new Vector2(0.5f, 0.13f));
                miraFrames = LoadMiraWalk(folder, "mira-walk");
                miraWeddingFrames = LoadMiraWalk(folder, "mira-walk-wedding");
                Trail = Read(folder, "forest-trail", new Vector2(0.5f, 0.45f));
                TrailSign = Read(folder, "forest-sign", new Vector2(0.5f, 0), 80);
                Book = Read(folder, "journal", new Vector2(0.5f, 0.5f));
                LoadMiraPortraits(folder);
                QuestPortrait = Read(folder, "mira-quest", new Vector2(0.5f, 0.5f), 100);
                Lantern = Read(folder, "lantern", new Vector2(0.18f, 0f));

                Texture2D glow = new Texture2D(3, 3, TextureFormat.RGBA32, false);
                glow.filterMode = FilterMode.Point;
                Color clear = Color.clear;
                Color edge = new Color(1f, 0.78f, 0.51f, 0.5f);
                glow.SetPixels(new[] { clear, edge, clear, edge, Color.white, edge, clear, edge, clear });
                glow.Apply();
                assets.Add(glow);
                Spark = MakeSprite(glow, new Vector2(0.5f, 0.5f), 20);
                Glow = MakeGlow();
                Shadow = MakeShadow();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal Sprite GroundsFor(Season season)
        {
            switch (season)
            {
                case Season.Spring: return springGrounds;
                case Season.Fall: return fallGrounds;
                case Season.Winter: return winterGrounds;
                default: return summerGrounds;
            }
        }

        internal Sprite MiraPortraitFor(MiraOutfit outfit, MiraEmotion emotion)
        {
            return miraPortraits[(int)outfit, (int)emotion];
        }

        private void LoadMiraPortraits(string folder)
        {
            for (int outfit = 0; outfit < PortraitNames.Length; outfit++)
            {
                Texture2D sheet = ReadTexture(folder, "mira-emotions-" + PortraitNames[outfit], true);
                if (sheet.width % PortraitColumns != 0 || sheet.height % PortraitRows != 0)
                    throw new InvalidDataException("Invalid Mira portrait atlas dimensions: " + sheet.name);

                int width = sheet.width / PortraitColumns;
                int height = sheet.height / PortraitRows;
                // Use the height and canvas pixel density of Sun Haven's full-body portraits.
                for (int emotion = 0; emotion < miraPortraits.GetLength(1); emotion++)
                {
                    var region = new Rect(emotion % PortraitColumns * width,
                        (PortraitRows - 1 - emotion / PortraitColumns) * height, width, height);
                    Sprite portrait = Sprite.Create(sheet, region, new Vector2(0.5f, 0.5f),
                        height * (24f / 211f), 0, SpriteMeshType.FullRect);
                    assets.Add(portrait);
                    miraPortraits[outfit, emotion] = portrait;
                }
            }
        }

        private Sprite ReadSeasonalGrounds(string folder, string name)
        {
            Texture2D texture = ReadTexture(folder, name);
            if (texture.width != summerGrounds.texture.width || texture.height != summerGrounds.texture.height)
                throw new InvalidDataException("Seasonal grounds must match the map dimensions: " + name);
            return MakeSprite(texture, new Vector2(0.5f, 0.5f), MapPixelsPerUnit);
        }

        private Sprite Read(string folder, string name, Vector2 pivot, float pixelsPerUnit = 20)
        {
            return MakeSprite(ReadTexture(folder, name), pivot, pixelsPerUnit);
        }

        private Texture2D ReadTexture(string folder, string name, bool discardCpuCopy = false)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            assets.Add(texture);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(Path.Combine(folder, name + ".png")), discardCpuCopy))
                throw new InvalidDataException("Invalid greenhouse asset: " + name);
            texture.name = name;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private Sprite MakeSprite(Texture2D texture, Vector2 pivot, float pixelsPerUnit)
        {
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            assets.Add(sprite);
            return sprite;
        }

        private Sprite[,] LoadMiraWalk(string folder, string name)
        {
            Texture2D sheet = ReadTexture(folder, name);
            if (sheet.width != MiraFrameSize * 3 || sheet.height != MiraFrameSize * 4)
                throw new InvalidDataException("Invalid Mira animation atlas dimensions: " + name);
            var frames = new Sprite[4, 3];
            for (int direction = 0; direction < 4; direction++)
            {
                for (int pose = 0; pose < 3; pose++)
                {
                    var region = new Rect(pose * MiraFrameSize, (3 - direction) * MiraFrameSize,
                        MiraFrameSize, MiraFrameSize);
                    Sprite frame = Sprite.Create(sheet, region, new Vector2(0.5f, 4f / MiraFrameSize), 20,
                        0, SpriteMeshType.FullRect);
                    assets.Add(frame);
                    frames[direction, pose] = frame;
                }
            }
            return frames;
        }

        internal Sprite MiraFrame(MiraFacing facing, int pose, bool wedding = false)
        {
            return (wedding ? miraWeddingFrames : miraFrames)[(int)facing, pose];
        }

        private Sprite MakeShadow()
        {
            const int w = 15, h = 7;
            Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            var colors = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float distance = Mathf.Pow((x - 7) / 7f, 2) + Mathf.Pow((y - 3) / 3f, 2);
                    colors[y * w + x] = new Color(0.11f, 0.073f, 0.095f,
                        distance < 0.60f ? 0.39f : distance < 1 ? 0.23f : 0);
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            assets.Add(texture);
            return MakeSprite(texture, new Vector2(0.5f, 0.5f), 20);
        }

        private Sprite MakeGlow()
        {
            const int size = 48;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var offset = new Vector2((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f);
                    float fade = Mathf.Clamp01(1f - offset.sqrMagnitude);
                    colors[y * size + x] = new Color(1, 1, 1, fade * fade * fade);
                }
            }
            texture.SetPixels(colors);
            texture.Apply();
            assets.Add(texture);
            return MakeSprite(texture, new Vector2(0.5f, 0.5f), size);
        }

        internal SpriteRenderer Render(string name, Sprite sprite, Transform parent, Vector3 position, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        public void Dispose()
        {
            foreach (Object asset in assets) Object.Destroy(asset);
            assets.Clear();
        }
    }

    internal sealed class GreenhouseArea : IDisposable
    {
        private readonly GameObject root;
        private readonly GreenhouseArt art;
        private readonly SpriteRenderer floor;
        private readonly SpriteRenderer mira, miraShadow, book, marker;
        private readonly List<SpriteRenderer> lamps = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> lampPools = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> lampBulbs = new List<SpriteRenderer>();
        private readonly MiraPatrol patrol;
        private readonly GreenhouseWeather weather;
        private readonly SpriteRenderer[] pollen = new SpriteRenderer[12];
        private readonly List<SpriteRenderer> blossoms = new List<SpriteRenderer>();
        private readonly Camera camera;
        private readonly Vector3 center;
        private readonly float vertical;
        private readonly float cameraDistance;
        private readonly float initialSize;
        private readonly float width, height;
        private readonly Dictionary<Stop, Transform> anchors = new Dictionary<Stop, Transform>();
        private Vector2 lastSafe;
        private bool markerOnMira;

        internal readonly Place Place;
        internal readonly GreenhousePond Pond;

        internal GreenhouseArea(GreenhouseArt art, Camera camera, Place place, Place previous, Chapter chapter)
        {
            this.art = art;
            this.camera = camera;
            Place = place;
            initialSize = camera.orthographicSize;
            bool outdoors = place == Place.Grounds;
            center = new Vector3(outdoors ? 1024 : 1152, -1024, 0);
            weather = new GreenhouseWeather(outdoors, center);
            Sprite map = outdoors ? art.GroundsFor(Season.Summer) : art.Hall;
            width = map.bounds.size.x;
            height = map.bounds.size.y;
            Vector3 forward = camera.transform.forward;
            vertical = Mathf.Clamp(Mathf.Abs(camera.transform.up.y), 0.35f, 1f);
            cameraDistance = Mathf.Clamp(51f / Mathf.Max(0.25f, Mathf.Abs(forward.z)), 30f, 95f);
            root = new GameObject(outdoors ? "Поляна лунников" : "Забытая оранжерея");
            try
            {
                floor = art.Render("Карта", map, root.transform, center + forward * 3, -30000);
                floor.transform.localScale = new Vector3(1, 1 / vertical, 1);
                if (outdoors)
                {
                    AddAnchor(Stop.Lantern, QuestLantern);
                    AddAnchor(Stop.Well, WellSpot);
                    AddAnchor(Stop.PondBank, PondBankSpot);
                    lastSafe = previous == Place.Interior ? GroundDoorSpawn : GroundTrailSpawn;
                    Pond = new GreenhousePond(root.transform, WorldPoint, MapPoint);
                    AddLanterns();
                }
                else
                {
                    patrol = new MiraPatrol(width, height, vertical);
                    mira = ObjectSprite("Мира", art.MiraFrame(patrol.Facing, 0), patrol.Position, 0);
                    miraShadow = ObjectSprite("Тень Миры", art.Shadow, patrol.Position, -1);
                    book = ObjectSprite("Журнал", art.Book, BookSprite, 1);
                    marker = ObjectSprite("Цель задания", art.Spark, patrol.Position, 10);
                    anchors.Add(Stop.Mira, mira.transform);
                    anchors.Add(Stop.Journal, book.transform);
                    AddAnchor(Stop.Valve, ValveSpot);
                    lastSafe = HallSpawn;
                    AddFlowers();
                }

                for (int i = 0; i < pollen.Length; i++)
                    pollen[i] = ObjectSprite("Пыльца", art.Spark, Vector2.zero, 8);
                SetChapter(chapter);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal Vector3 Spawn { get { return WorldPoint(lastSafe); } }

        internal Transform Anchor(Stop stop)
        {
            return anchors[stop];
        }

        private void AddAnchor(Stop stop, Vector2 point)
        {
            var anchor = new GameObject(stop.ToString()).transform;
            anchor.SetParent(root.transform, false);
            anchor.position = WorldPoint(point);
            anchors.Add(stop, anchor);
        }

        private SpriteRenderer ObjectSprite(string name, Sprite sprite, Vector2 point, int order)
        {
            SpriteRenderer renderer = art.Render(name, sprite, root.transform, WorldPoint(point), order);
            renderer.transform.rotation = camera.transform.rotation;
            return renderer;
        }

        private void AddFlowers()
        {
            float[] rows = { 0.445f, 0.487f, 0.692f, 0.735f };
            float[] columns = { 0.183f, 0.250f, 0.315f, 0.683f, 0.750f, 0.817f };
            foreach (float y in rows)
            {
                foreach (float x in columns)
                {
                    int index = blossoms.Count;
                    SpriteRenderer flower = ObjectSprite("Лунники", art.Moonflowers, new Vector2(x, y), -12);
                    flower.transform.localScale = Vector3.one * (0.55f + index % 3 * 0.045f);
                    flower.flipX = index % 2 == 0;
                    blossoms.Add(flower);
                }
            }
        }

        private void AddLanterns()
        {
            foreach (Vector2 point in LanternSites)
            {
                SpriteRenderer shadow = ObjectSprite("Тень фонаря", art.Shadow, point, -29998);
                shadow.transform.localScale = Vector3.one * 1.5f;
                SpriteRenderer pool = ObjectSprite("Свет на земле", art.Glow, point, -29997);
                pool.transform.localScale = new Vector3(7f, 4.8f, 1f);
                lampPools.Add(pool);
                SpriteRenderer lamp = ObjectSprite("Фонарь", art.Lantern, point, -3);
                lamps.Add(lamp);
                SpriteRenderer bulb = ObjectSprite("Свет фонаря", art.Glow, point, -2);
                bulb.transform.position += camera.transform.up * (art.Lantern.bounds.size.y * 0.72f)
                    + camera.transform.right * (art.Lantern.bounds.size.x * 0.53f);
                bulb.transform.localScale = Vector3.one * 1.45f;
                lampBulbs.Add(bulb);
            }
        }

        private void UpdateGrounds(float time)
        {
            DayCycle cycle = DayCycle.Instance;
            Sprite map = art.GroundsFor(cycle == null ? Season.Summer : cycle.Season);
            if (floor.sprite != map) floor.sprite = map;

            Light sunlight = cycle == null ? null : cycle.GlobalLight;
            float intensity = sunlight == null ? 1f : sunlight.intensity;
            Color shade = GroundLightTint(sunlight == null ? Color.white : sunlight.color, intensity);
            float glow = sunlight == null ? 0f : 1f - Mathf.Clamp01(intensity * 1.4f - 0.5f);
            floor.color = shade;
            for (int i = 0; i < lamps.Count; i++)
            {
                lamps[i].color = shade;
                lampPools[i].enabled = lampBulbs[i].enabled = glow > 0f;
                float brightness = glow * (0.96f + 0.04f * Mathf.Sin(time * 3f + i * 3.7f));
                lampPools[i].color = new Color(1f, 0.65f, 0.29f, brightness * 0.42f);
                lampBulbs[i].color = new Color(1f, 0.79f, 0.42f, brightness * 0.92f);
            }
        }

        internal static Color GroundLightTint(Color sunlight, float intensity)
        {
            // The painted map uses an unlit sprite, so apply the current scene light to its RGB.
            return new Color(Mathf.Clamp01(sunlight.r * intensity), Mathf.Clamp01(sunlight.g * intensity),
                Mathf.Clamp01(sunlight.b * intensity), 1f);
        }

        private Vector3 WorldPoint(Vector2 point)
        {
            return center + new Vector3((point.x - 0.5f) * width, (0.5f - point.y) * height / vertical, 0);
        }

        private Vector2 MapPoint(Vector3 position)
        {
            Vector3 local = position - center;
            return new Vector2(local.x / width + 0.5f, 0.5f - local.y * vertical / height);
        }

        internal bool Contains(Vector3 position)
        {
            Vector2 pixel = MapPoint(position);
            return pixel.x > -0.4f && pixel.x < 1.4f && pixel.y > -0.4f && pixel.y < 1.4f;
        }

        internal Stop Passage(Vector3 position)
        {
            Vector2 point = MapPoint(position);
            if (Place == Place.Grounds)
            {
                if (GroundDoorPassage.Contains(point)) return Stop.Door;
                if (GroundTrailPassage.Contains(point)) return Stop.Exit;
                return Stop.None;
            }
            return HallExitPassage.Contains(point) ? Stop.Exit : Stop.None;
        }

        internal Stop Target(Vector3 position, Chapter stage)
        {
            Vector2 point = MapPoint(position);
            if (Place == Place.Grounds)
            {
                if (stage == Chapter.CheckLantern && Near(point, QuestLantern, 1.5f)) return Stop.Lantern;
                if (stage == Chapter.SampleWater && Near(point, WellSpot, 1.65f)) return Stop.Well;
                if (stage == Chapter.SampleWater && Near(point, PondBankSpot, 1.5f)) return Stop.PondBank;
                return Stop.None;
            }
            if (stage == Chapter.FindJournal && Near(point, JournalSpot, 1.45f)) return Stop.Journal;
            if (stage == Chapter.OpenValve && Near(point, ValveSpot, 1.25f)) return Stop.Valve;
            if (Near(point, patrol.Position, 1.65f)) return Stop.Mira;
            if (Near(point, ValveSpot, 1.25f)) return Stop.Valve;
            return Stop.None;
        }

        private bool Near(Vector2 point, Vector2 anchor, float radius)
        {
            return Vector2.Distance(WorldPoint(point), WorldPoint(anchor)) <= radius;
        }

        internal void SetChapter(Chapter chapter)
        {
            if (Place == Place.Grounds) return;
            foreach (SpriteRenderer flower in blossoms) flower.enabled = chapter >= Chapter.Harvest;
            book.enabled = chapter <= Chapter.FindJournal;
            marker.enabled = chapter != Chapter.Epilogue && chapter != Chapter.CheckLantern && chapter != Chapter.SampleWater;
            markerOnMira = chapter != Chapter.FindJournal && chapter != Chapter.OpenValve;
            Vector2 mark = chapter == Chapter.FindJournal ? BookSprite
                : chapter == Chapter.OpenValve ? ValveSpot : patrol.Position;
            float lift = markerOnMira ? 2.25f : 0.6f;
            marker.transform.position = WorldPoint(mark) + camera.transform.up * lift;
        }

        internal void FacePlayer(Player player, bool wedding)
        {
            if (patrol == null) return;
            patrol.Face(MapPoint(player.transform.position));
            mira.sprite = art.MiraFrame(patrol.Facing, 0, wedding);
        }

        internal void Frame(Player player, bool talkingToMira, bool miraWeddingAttire)
        {
            Vector3 position = player.transform.position;
            Vector2 current = MapPoint(position);
            bool outdoors = Place == Place.Grounds;
            Rect bounds = outdoors ? GroundsBounds : HallBounds;
            Rect[] obstacles = outdoors ? GroundObstacles : HallObstacles;
            Vector2 candidate = new Vector2(
                Mathf.Clamp(current.x, bounds.xMin, bounds.xMax),
                Mathf.Clamp(current.y, bounds.yMin, bounds.yMax));

            if (BlockedByScene(candidate, obstacles))
            {
                Vector2 slideX = new Vector2(candidate.x, lastSafe.y);
                Vector2 slideY = new Vector2(lastSafe.x, candidate.y);
                candidate = !BlockedByScene(slideX, obstacles) ? slideX
                    : !BlockedByScene(slideY, obstacles) ? slideY : lastSafe;
            }
            if ((candidate - current).sqrMagnitude > 0.000001f)
            {
                Vector3 corrected = WorldPoint(candidate);
                corrected.z = position.z;
                player.transform.position = corrected;
            }
            lastSafe = candidate;

            float view = outdoors ? Mathf.Clamp(initialSize, 7.2f, 9.3f)
                : Mathf.Max(height * 0.52f, width * 0.52f / Mathf.Max(0.5f, camera.aspect));
            camera.orthographicSize = view;
            Vector3 aim = center;
            if (outdoors)
            {
                Vector3 local = WorldPoint(candidate) - center;
                float horizontal = Mathf.Max(0, width / 2 - view * camera.aspect);
                float verticalLimit = Mathf.Max(0, height / 2 - view);
                aim.x += Mathf.Clamp(local.x, -horizontal, horizontal);
                aim.y += Mathf.Clamp(local.y * vertical, -verticalLimit, verticalLimit) / vertical;
            }
            camera.transform.position = aim - camera.transform.forward * cameraDistance;

            weather.Update(player);
            float time = Time.unscaledTime;
            if (outdoors)
            {
                UpdateGrounds(time);
                Pond.Update();
            }
            else
            {
                patrol.Advance(Time.deltaTime, candidate, talkingToMira);
                Vector3 feet = WorldPoint(patrol.Position);
                mira.transform.position = feet;
                miraShadow.transform.position = feet + camera.transform.forward * 0.02f;
                mira.sprite = art.MiraFrame(patrol.Facing, patrol.Pose, miraWeddingAttire);
                if (markerOnMira) marker.transform.position = feet + camera.transform.up * 2.25f;
                marker.color = new Color(1f, 0.85f, 0.59f, 0.73f + Mathf.Sin(time * 3f) * 0.25f);
                marker.transform.localScale = Vector3.one * (1.45f + Mathf.Sin(time * 3f) * 0.28f);
            }

            for (int i = 0; i < pollen.Length; i++)
            {
                float x = 0.14f + (i * 91 % 73) * 0.01f;
                float y = 0.22f + (i * 57 % 64) * 0.01f;
                pollen[i].transform.position = WorldPoint(new Vector2(x + Mathf.Sin(time * 0.65f + i) * 0.015f, y + Mathf.Cos(time * 0.8f + i) * 0.014f));
                pollen[i].color = new Color(1f, 0.83f, 0.59f, 0.31f + Mathf.Sin(time * 1.2f + i) * 0.25f);
            }
        }

        private bool BlockedByScene(Vector2 candidate, Rect[] obstacles)
        {
            if (patrol != null && Near(candidate, patrol.Position, 0.43f)) return true;
            if (Pond != null)
            {
                if (GreenhousePond.InOutline(candidate, GreenhousePond.Shore)) return true;
                Vector2 bedOffset = candidate - BedCenter;
                if (Mathf.Pow(bedOffset.x / 0.079f, 2) + Mathf.Pow(bedOffset.y / 0.071f, 2) < 1f)
                    return true;
                foreach (Vector2 site in LanternSites)
                    if (Near(candidate, site, 0.32f)) return true;
            }
            foreach (Rect obstacle in obstacles)
                if (obstacle.Contains(candidate)) return true;
            return false;
        }

        public void Dispose()
        {
            weather.Dispose();
            if (camera != null) camera.orthographicSize = initialSize;
            if (Pond != null) Pond.Dispose();
            if (root == null) return;
            root.SetActive(false);
            Object.Destroy(root);
        }

        // The trigger strips span the doorway and walkable map edges, clear of the arrival points.
        private static readonly Rect GroundDoorPassage = Rect.MinMaxRect(0.473f, 0.477f, 0.524f, 0.510f);
        private static readonly Rect GroundTrailPassage = Rect.MinMaxRect(0.458f, 0.936f, 0.512f, 1.05f);
        private static readonly Vector2 GroundDoorSpawn = new Vector2(0.502f, 0.535f);
        private static readonly Vector2 GroundTrailSpawn = new Vector2(0.493f, 0.876f);
        private static readonly Rect GroundsBounds = Rect.MinMaxRect(0.061f, 0.118f, 0.943f, 0.957f);
        private static readonly Vector2 QuestLantern = new Vector2(0.428f, 0.576f);
        private static readonly Vector2 WellSpot = new Vector2(0.815f, 0.422f);
        private static readonly Vector2 PondBankSpot = new Vector2(0.642f, 0.664f);
        private static readonly Vector2[] LanternSites =
        {
            QuestLantern, new Vector2(0.537f, 0.810f), new Vector2(0.734f, 0.550f)
        };
        private static readonly Rect[] GroundObstacles =
        {
            Rect.MinMaxRect(0.329f, 0.209f, 0.657f, 0.491f),
            Rect.MinMaxRect(0.371f, 0.183f, 0.623f, 0.210f),
            Rect.MinMaxRect(0.454f, 0.164f, 0.551f, 0.183f),
            Rect.MinMaxRect(0.066f, 0.405f, 0.084f, 0.602f),
            Rect.MinMaxRect(0.117f, 0.389f, 0.200f, 0.446f),
            Rect.MinMaxRect(0.098f, 0.339f, 0.149f, 0.377f),
            Rect.MinMaxRect(0.406f, 0.616f, 0.425f, 0.813f),
            Rect.MinMaxRect(0.786f, 0.362f, 0.843f, 0.443f),
            Rect.MinMaxRect(0.091f, 0.875f, 0.457f, 0.958f),
            Rect.MinMaxRect(0.534f, 0.875f, 0.924f, 0.958f)
        };
        private static readonly Vector2 BedCenter = new Vector2(0.292f, 0.721f);

        private static readonly Vector2 BookSprite = new Vector2(0.83f, 0.253f);
        private static readonly Vector2 JournalSpot = new Vector2(0.83f, 0.345f);
        private static readonly Vector2 ValveSpot = new Vector2(0.147f, 0.578f);
        private static readonly Rect HallExitPassage = Rect.MinMaxRect(0.449f, 0.936f, 0.551f, 1.05f);
        private static readonly Vector2 HallSpawn = new Vector2(0.50f, 0.858f);
        private static readonly Rect HallBounds = Rect.MinMaxRect(0.096f, 0.26f, 0.906f, 0.957f);
        private static readonly Rect[] HallObstacles =
        {
            Rect.MinMaxRect(0.13f, 0.374f, 0.36f, 0.524f), Rect.MinMaxRect(0.64f, 0.374f, 0.868f, 0.524f),
            Rect.MinMaxRect(0.13f, 0.635f, 0.36f, 0.793f), Rect.MinMaxRect(0.64f, 0.635f, 0.868f, 0.793f),
            Rect.MinMaxRect(0.095f, 0.244f, 0.408f, 0.334f), Rect.MinMaxRect(0.589f, 0.244f, 0.905f, 0.332f),
            Rect.MinMaxRect(0.102f, 0.841f, 0.172f, 0.899f), Rect.MinMaxRect(0.784f, 0.835f, 0.901f, 0.90f),
            Rect.MinMaxRect(0.09f, 0.890f, 0.448f, 0.967f), Rect.MinMaxRect(0.552f, 0.890f, 0.91f, 0.967f)
        };
    }
}
