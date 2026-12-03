using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Wish;
using Object = UnityEngine.Object;

namespace ForgottenGreenhouse
{
    // Displays the installed game's sprites without enabling a decoration, crop or portal.
    internal sealed class NativeGreenhouseProps : IDisposable
    {
        [Flags]
        internal enum FenceLinks { None = 0, Left = 1, Right = 2, Top = 4, Bottom = 8 }

        private sealed class ItemRequest
        {
            internal ItemData Item;
            internal UseItem Prefab;
            internal bool Complete;
            internal AsyncOperationHandle<GameObject> Handle;
            internal readonly List<Action<ItemData, UseItem>> Callbacks = new List<Action<ItemData, UseItem>>();
        }

        private struct Piece
        {
            internal Sprite Sprite;
            internal Vector3 Offset, Scale;
            internal Color Color;
            internal int Order;
            internal bool FlipX, FlipY, IsLink;
        }

        private static readonly Dictionary<FenceLinks, FieldInfo> FenceFields = new Dictionary<FenceLinks, FieldInfo>
        {
            { FenceLinks.Left, FenceField("leftConnector") },
            { FenceLinks.Right, FenceField("rightConnector") },
            { FenceLinks.Top, FenceField("topConnector") },
            { FenceLinks.Bottom, FenceField("bottomConnector") }
        };

        private readonly Dictionary<int, ItemRequest> requests = new Dictionary<int, ItemRequest>();
        private readonly Action<string> log;
        private bool disposed;

        internal NativeGreenhouseProps(Action<string> log = null)
        {
            this.log = log;
        }

        internal GameObject Add(int itemId, Transform parent, Vector3 position, Quaternion rotation,
            float width = 0, int order = 0, FenceLinks links = FenceLinks.None, bool mirror = false)
        {
            GameObject anchor = MakeAnchor("Sun Haven prop " + itemId, parent, position, rotation);
            Load(itemId, delegate(ItemData data, UseItem useItem)
            {
                if (anchor == null || data == null) return;
                Placeable placeable = useItem as Placeable;
                Decoration decoration = placeable == null ? null : placeable.Decoration;
                if (decoration != null && Draw(anchor.transform, decoration, width, order, links, mirror))
                    return;

                Sprite sprite = placeable == null ? null : placeable._previewSprite;
                if (sprite == null) sprite = data.icon;
                if (sprite != null) DrawSingle(anchor.transform, sprite, width, order, mirror);
                Report("Native prop " + itemId + ": " + (sprite == null ? "no sprite available." : "using native preview sprite."));
            });
            return anchor;
        }

        internal GameObject AddPlant(int seedId, Transform parent, Vector3 position, Quaternion rotation,
            bool mature, float width = 0, int order = 0)
        {
            GameObject anchor = MakeAnchor("Sun Haven crop " + seedId, parent, position, rotation);
            Load(seedId, delegate(ItemData data, UseItem useItem)
            {
                if (anchor == null) return;
                SeedData seed = data as SeedData;
                if (seed == null || seed.cropStages == null) return;
                CropStage[] stages = seed.cropStages;
                for (int distance = 0; distance < stages.Length; distance++)
                {
                    int index = mature ? stages.Length - 1 - distance : distance;
                    CropStage stage = stages[index];
                    if (stage == null || stage.sprite == null) continue;
                    DrawSingle(anchor.transform, stage.sprite, width, order, false);
                    return;
                }
                Report("Native crop " + seedId + ": no growth stage sprite available.");
            }, false);
            return anchor;
        }

        internal GameObject AddSceneVisual(Component source, Transform parent, Vector3 position,
            Quaternion rotation, float width = 0, int order = 0, bool mirror = false)
        {
            if (source == null || disposed) return null;
            GameObject anchor = MakeAnchor("Sun Haven scene visual", parent, position, rotation);
            if (Draw(anchor.transform, source, width, order, FenceLinks.None, mirror)) return anchor;
            Object.Destroy(anchor);
            return null;
        }

        private void Load(int itemId, Action<ItemData, UseItem> callback, bool needsPrefab = true)
        {
            if (disposed) return;
            ItemRequest request;
            if (requests.TryGetValue(itemId, out request))
            {
                if (request.Complete) callback(request.Item, request.Prefab);
                else request.Callbacks.Add(callback);
                return;
            }

            request = new ItemRequest();
            request.Callbacks.Add(callback);
            requests.Add(itemId, request);
            PSS.Database.GetData<ItemData>(itemId, delegate(ItemData data)
            {
                if (disposed) return;
                request.Item = data;
                if (data == null || !needsPrefab || PlaceableAlreadyLoaded(data.useItem)
                    || data.addressableUseItem == null || !data.addressableUseItem.RuntimeKeyIsValid())
                {
                    Complete(request, data == null ? null : data.useItem);
                    return;
                }

                request.Handle = Addressables.LoadAssetAsync<GameObject>(data.addressableUseItem.RuntimeKey);
                request.Handle.Completed += delegate(AsyncOperationHandle<GameObject> result)
                {
                    if (disposed) return;
                    UseItem useItem = result.Status == AsyncOperationStatus.Succeeded && result.Result != null
                        ? result.Result.GetComponentInChildren<UseItem>(true) : data.useItem;
                    Complete(request, useItem);
                };
            }, delegate
            {
                Report("Native item " + itemId + ": couldn't load data.");
                Complete(request, null);
            });
        }

        private static bool PlaceableAlreadyLoaded(UseItem useItem)
        {
            Placeable placeable = useItem as Placeable;
            return placeable != null && placeable.Decoration != null;
        }

        private void Complete(ItemRequest request, UseItem useItem)
        {
            if (disposed) return;
            request.Prefab = useItem;
            request.Complete = true;
            foreach (Action<ItemData, UseItem> callback in request.Callbacks)
            {
                try { callback(request.Item, useItem); }
                catch (Exception error) { Report("Couldn't display a native prop: " + error.Message); }
            }
            request.Callbacks.Clear();
        }

        private static FieldInfo FenceField(string name)
        {
            return typeof(Fence).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        }

        private static Dictionary<Transform, FenceLinks> FenceConnectors(Component source)
        {
            var connectors = new Dictionary<Transform, FenceLinks>();
            Fence fence = source as Fence;
            if (fence == null) return connectors;
            foreach (var entry in FenceFields)
            {
                GameObject connector = entry.Value == null ? null : entry.Value.GetValue(fence) as GameObject;
                if (connector != null) connectors[connector.transform] = entry.Key;
            }
            return connectors;
        }

        private static bool VisiblePart(Transform part, Transform root, Dictionary<Transform, FenceLinks> connectors,
            FenceLinks links, out bool isLink)
        {
            isLink = false;
            for (Transform step = part; step != root && step != null; step = step.parent)
            {
                FenceLinks link;
                if (connectors.TryGetValue(step, out link))
                {
                    if ((links & link) == 0) return false;
                    isLink = true;
                }
                else if (!step.gameObject.activeSelf || step.GetComponent<ScenePortalSpot>() != null)
                    return false;
            }
            return true;
        }

        private static Vector3 ProjectOffset(Transform source, Transform part, Quaternion rotation)
        {
            Vector3 offset = source.InverseTransformPoint(part.position);
            Vector3 axes = Quaternion.Inverse(rotation) * offset;
            // Only the position in the sprite plane is shared. Draw order is managed per prop.
            return new Vector3(axes.x, axes.y, 0);
        }

        private static Vector3 RelativeScale(Transform source, Transform part)
        {
            Vector3 root = source.lossyScale;
            Vector3 scale = part.lossyScale;
            return new Vector3(Mathf.Abs(scale.x / root.x), Mathf.Abs(scale.y / root.y), 1);
        }

        private static bool Draw(Transform anchor, Component source, float width, int order, FenceLinks links, bool mirror)
        {
            Transform root = source.transform;
            Dictionary<Transform, FenceLinks> connectors = FenceConnectors(source);
            var pieces = new List<Piece>();
            var meshTransforms = new HashSet<Transform>();
            foreach (MeshGenerator mesh in source.GetComponentsInChildren<MeshGenerator>(true))
            {
                bool isLink;
                if (mesh.sprite == null || !VisiblePart(mesh.transform, root, connectors, links, out isLink)) continue;
                meshTransforms.Add(mesh.transform);
                pieces.Add(new Piece
                {
                    Sprite = mesh.sprite, Offset = ProjectOffset(root, mesh.transform, anchor.rotation),
                    Scale = RelativeScale(root, mesh.transform), Color = Color.white, FlipX = mesh.flip, IsLink = isLink,
                    Order = isLink ? -1 : 0
                });
            }
            foreach (SpriteRenderer renderer in source.GetComponentsInChildren<SpriteRenderer>(true))
            {
                bool isLink;
                if (renderer.sprite == null || meshTransforms.Contains(renderer.transform)
                    || !VisiblePart(renderer.transform, root, connectors, links, out isLink)) continue;
                if (!renderer.enabled && !isLink) continue;
                pieces.Add(new Piece
                {
                    Sprite = renderer.sprite, Offset = ProjectOffset(root, renderer.transform, anchor.rotation),
                    Scale = RelativeScale(root, renderer.transform), Color = renderer.color, FlipX = renderer.flipX,
                    FlipY = renderer.flipY, IsLink = isLink, Order = isLink ? -1 : 0
                });
            }
            if (pieces.Count == 0) return false;

            // The greenhouse decoration has one full-building sprite and a separate portal graphic.
            if (source is Wish.Greenhouse)
            {
                Piece building = pieces[0];
                for (int i = 1; i < pieces.Count; i++)
                    if (Area(pieces[i].Sprite) > Area(building.Sprite)) building = pieces[i];
                DrawSingle(anchor, building.Sprite, width, order, mirror != building.FlipX);
                return true;
            }

            Bounds bounds = new Bounds();
            bool started = false;
            foreach (Piece part in pieces)
            {
                if (part.IsLink) continue;
                Bounds shape = part.Sprite.bounds;
                var center = new Vector3(part.FlipX ? -shape.center.x : shape.center.x,
                    part.FlipY ? -shape.center.y : shape.center.y, 0);
                Bounds scaled = new Bounds(part.Offset + Vector3.Scale(center, part.Scale),
                    Vector3.Scale(shape.size, part.Scale));
                if (started) bounds.Encapsulate(scaled);
                else bounds = scaled;
                started = true;
            }

            // Fence links meet at the adjacent native tile, one world unit away horizontally.
            float nativeWidth = connectors.Count > 0 ? 1 : bounds.size.x;
            float size = width > 0 && nativeWidth > 0 ? width / nativeWidth : 1;
            Vector3 foot = started ? new Vector3(bounds.center.x, bounds.min.y, 0) : Vector3.zero;
            foreach (Piece part in pieces)
            {
                Vector3 offset = (part.Offset - foot) * size;
                if (mirror) offset.x = -offset.x;
                AddSprite(anchor, part.Sprite, offset, part.Scale * size, order + part.Order,
                    mirror != part.FlipX, part.FlipY, part.Color);
            }
            return true;
        }

        private static float Area(Sprite sprite)
        {
            Rect rectangle = sprite.rect;
            return rectangle.width * rectangle.height;
        }

        private static GameObject MakeAnchor(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(position, rotation);
            return obj;
        }

        private static void DrawSingle(Transform anchor, Sprite sprite, float width, int order, bool mirror)
        {
            Bounds bounds = sprite.bounds;
            float size = width > 0 && bounds.size.x > 0 ? width / bounds.size.x : 1;
            Vector3 offset = new Vector3((mirror ? bounds.center.x : -bounds.center.x) * size,
                -bounds.min.y * size, 0);
            AddSprite(anchor, sprite, offset, Vector3.one * size, order, mirror, false, Color.white);
        }

        private static void AddSprite(Transform parent, Sprite sprite, Vector3 offset, Vector3 scale,
            int order, bool flipX, bool flipY, Color color)
        {
            GameObject obj = new GameObject(sprite.name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = offset;
            obj.transform.localScale = scale;
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.flipX = flipX;
            renderer.flipY = flipY;
            renderer.color = color;
        }

        private void Report(string message)
        {
            if (!disposed && log != null) log(message);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (ItemRequest request in requests.Values)
                if (request.Handle.IsValid()) Addressables.Release(request.Handle);
            requests.Clear();
        }
    }
}
