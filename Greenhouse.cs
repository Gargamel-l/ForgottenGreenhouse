using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Wish;

namespace ForgottenGreenhouse
{
    [BepInPlugin(Id, "Forgotten Greenhouse", "1.1.6")]
    [DefaultExecutionOrder(32000)]
    public sealed partial class Greenhouse : BaseUnityPlugin
    {
        private const string Id = "local.forgotten.greenhouse";
        private const string ProgressKey = Id + ".mira";
        private const float ForestPassageRadius = 0.9f;
        private const float ForestRearmRadius = 1.65f;
        private static Greenhouse active;

        private Harmony harmony;
        private GreenhouseArt art;
        private GreenhouseArea room;
        private SpriteRenderer gate;
        private Image forestSign;
        private Vector3 forestSignFoot;
        private float forestVertical;
        private bool forestPassageLocked;
        private Stop? lastPassage;
        private Vector3 lastPassagePosition;
        private Player visitor;
        private PlayerInteractions interactionOwner;
        private GreenhouseInteraction interaction;
        private Stop target;
        private Vector3 returnPosition;
        private bool transitioning;
        private float transitionStarted;
        private float searchAfter;
        private bool ready;
        private bool wasZoomOverridden;
        private float previousZoom;

        private bool Inside { get { return room != null; } }

        private void Awake()
        {
            try
            {
                var folder = Path.Combine(Path.GetDirectoryName(Info.Location), "Art");
                art = new GreenhouseArt(folder);
                MakeQuests();
                entranceCoordinates = Config.Bind("Forest", "EntranceCoordinates", "",
                    "Optional X,Y trailhead coordinates in ForestA. F7 marks the current position in that scene.");
                harmony = new Harmony(Id);
                Patch(typeof(Player), "SaveCurrentPosition", "SaveOutside");
                Patch(typeof(CameraBounds), "LateUpdate", "UseNativeCameraBounds");
                AddMiraDialoguePatches();
                AddMiraSocialMenuPatches();
                AddMiraMarriagePatches();
                Patch(typeof(QuestManager), "GetQuest", "FindGreenhouseQuest");
                Patch(typeof(QuestList), "StartQuest", "PrepareQuestPortrait",
                    new[] { typeof(QuestAsset), typeof(Dictionary<string, byte[]>), typeof(bool) });
                AddPondPatches();
                active = this;
                ready = true;
                Logger.LogInfo("Forgotten Greenhouse ready. Native dialogue and " + quests.Count + " quests registered.");
            }
            catch (Exception error)
            {
                if (harmony != null) harmony.UnpatchSelf();
                Logger.LogError(error);
            }
        }

        private void Patch(Type owner, string method, string prefix, Type[] parameters = null)
        {
            harmony.Patch(AccessTools.Method(owner, method, parameters),
                prefix: new HarmonyMethod(typeof(Greenhouse), prefix));
        }

        private void OnDestroy()
        {
            SelectTarget(null, null);
            if (visitor != null && Inside) ExitRoom(visitor, room.Contains(visitor.transform.position));
            ClearGate();
            if (harmony != null) harmony.UnpatchSelf();
            DestroyQuests();
            if (art != null) art.Dispose();
            active = null;
        }

        private static bool SaveOutside(Player __instance)
        {
            if (active == null || !active.Inside || active.visitor != __instance) return true;
            if (!active.room.Contains(__instance.transform.position)) return true;
            __instance.currentScene = Forest;
            __instance.currentPosition = active.returnPosition;
            return false;
        }

        private static bool UseNativeCameraBounds()
        {
            return active == null || !active.Inside;
        }

        private void Update()
        {
            if (!ready) return;
            Player player = Player.Instance;
            if (!HasPlayer(player))
            {
                SelectTarget(null, null);
                if (Inside) ClearVisit();
                ClearGate();
                visitor = null;
                transitioning = false;
                migratedCharacter = null;
                startNextQuest = false;
                return;
            }

            if (transitioning && Time.unscaledTime - transitionStarted < 8f) return;
            transitioning = false;

            if (Inside && (!IsForest() || player != visitor || !room.Contains(player.transform.position)))
            {
                if (player == visitor) ExitRoom(player, false);
                else ClearVisit();
            }

            if (!GameManager.Multiplayer) UpdateQuests(player);
            if (GameManager.Multiplayer || !IsForest())
            {
                SelectTarget(null, null);
                ClearGate();
                return;
            }

            if (!Inside && Input.GetKeyDown(KeyCode.F7)) MarkEntrance(player);
            if (!Inside && gate == null && Time.unscaledTime >= searchAfter)
            {
                searchAfter = Time.unscaledTime + 2f;
                FindEntrance(player);
            }

            CheckPassage(player);
            if (transitioning) return;
            Stop next = Inside ? room.Target(player.transform.position, Stage) : Stop.None;
            UpdateTarget(player, next);
        }

        private static bool HasPlayer(Player player)
        {
            return player != null && !player.IsMainMenuPlayer && player.IsOwner && player.Camera != null
                && !UIHandler.unloadingGame && GameSave.Instance != null && GameSave.Instance.CurrentSave != null;
        }

        private void CheckPassage(Player player)
        {
            Vector3 position = player.transform.position;
            if (!Inside && forestPassageLocked)
            {
                // Give an arriving player room to walk past the trail without returning immediately.
                if (AtForestPassage(position, ForestRearmRadius)) return;
                forestPassageLocked = false;
            }

            Stop passage = Inside ? room.Passage(position)
                : AtForestPassage(position, ForestPassageRadius) ? Stop.Trail : Stop.None;
            Stop? previous = lastPassage;
            Vector3 approach = lastPassagePosition;
            lastPassage = passage;
            lastPassagePosition = position;

            if (passage == Stop.None || !previous.HasValue || previous.Value == passage || TravelBlock(player) != null)
                return;

            Place destination = passage == Stop.Door ? Place.Interior
                : passage == Stop.Trail || CurrentPlace == Place.Interior ? Place.Grounds : Place.Forest;
            StartFade(player, destination, approach);
        }

        private static string TravelBlock(Player player)
        {
            if (ScenePortalManager.LoadingScenes || GameManager.SceneTransitioning)
                return "Подожди, пока загрузится локация.";
            if (player.PassedOut || player.Sleeping)
                return "Дождись, пока персонаж проснётся.";
            if (active != null && active.CurrentPlace == Place.Grounds && player.IsFishing)
                return "Сначала закончи рыбалку.";
            if (Cutscene.Active || Cutscene.WithinMultipartCutscene)
                return "Дождись окончания сюжетной сцены.";
            if (DialogueController.Instance != null && DialogueController.Instance.DialogueOnGoing)
                return "Заверши текущий диалог.";
            if (RewardPanelOpen() || UIHandler.InventoryOpen)
                return "Закрой открытое окно.";
            if (EventSystem.current != null && UIHandler.IsInputFieldFocused())
                return "Закончи ввод текста.";
            return player.pause ? "Подожди, пока персонаж снова сможет двигаться." : null;
        }

        private static void Notify(string message)
        {
            if (NotificationStack.Instance != null) NotificationStack.Instance.SendNotification(message, unique: true);
        }

        private void FindEntrance(Player player)
        {
            if (ScenePortalManager.LoadingScenes || GameManager.SceneTransitioning) return;
            Vector2 point;
            if (!FindEntrancePoint(player, out point)) return;
            float groundDepth = GameManager.Instance.Depth(point);
            Vector3 position = new Vector3(point.x, point.y, groundDepth);
            ClearGate();
            Transform view = player.Camera.transform;
            forestVertical = Mathf.Max(0.35f, Mathf.Abs(view.up.y));
            gate = art.Render("Тропа к забытой оранжерее", art.Trail, null, position - Vector3.forward * 0.06f, -8);
            gate.transform.localScale = new Vector3(1, 1 / forestVertical, 1);
            // Stand on the clearing between the orange tree and the mushroom.
            forestSignFoot = position + new Vector3(-3.25f, 3.80f / forestVertical, 0);
            var signRoot = new GameObject("Указатель к оранжерее", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = signRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            canvas.targetDisplay = player.Camera.targetDisplay;
            var signObject = new GameObject("Доска указателя", typeof(RectTransform), typeof(Image));
            signObject.transform.SetParent(signRoot.transform, false);
            forestSign = signObject.GetComponent<Image>();
            forestSign.sprite = art.TrailSign;
            forestSign.raycastTarget = false;
            forestSign.rectTransform.pivot = new Vector2(0.5f, 0);
            forestSign.enabled = false;
            Scene scene = SceneManager.GetSceneByBuildIndex(ForestBuildIndex);
            if (scene.isLoaded)
            {
                SceneManager.MoveGameObjectToScene(gate.gameObject, scene);
                SceneManager.MoveGameObjectToScene(signRoot, scene);
            }
            Logger.LogInfo("ForestA trailhead at " + point.ToString("F2") + ".");
        }

        private void UpdateForestSign(Player player)
        {
            if (forestSign == null) return;
            forestSign.enabled = !Inside && !transitioning && !ScenePortalManager.LoadingScenes
                && !GameManager.SceneTransitioning && IsForest() && HasPlayer(player);
            if (!forestSign.enabled) return;

            Camera camera = player.Camera;
            Vector3 foot = camera.WorldToScreenPoint(forestSignFoot);
            float pixelsPerUnit = camera.pixelHeight / (2 * camera.orthographicSize);
            RectTransform signRect = forestSign.rectTransform;
            Vector2 size = (Vector2)art.TrailSign.bounds.size * pixelsPerUnit;
            if (foot.z <= 0 || foot.x + size.x / 2 < 0 || foot.x - size.x / 2 > Screen.width
                || foot.y + size.y < 0 || foot.y > Screen.height)
            {
                forestSign.enabled = false;
                return;
            }
            // Project the feet from the forest each frame while drawing above native terrain depth.
            signRect.position = new Vector3(Mathf.Round(foot.x), Mathf.Round(foot.y), 0);
            signRect.sizeDelta = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
            DayCycle cycle = DayCycle.Instance;
            Light light = cycle == null ? null : cycle.GlobalLight;
            Color tint = light == null ? Color.white : GreenhouseArea.GroundLightTint(light.color, light.intensity);
            if (gate != null) gate.color = tint;
            forestSign.color = Color.Lerp(tint, Color.white, 0.18f);
        }

        private void ClearGate()
        {
            if (gate != null)
            {
                gate.enabled = false;
                Destroy(gate.gameObject);
            }
            gate = null;
            if (forestSign != null)
            {
                forestSign.enabled = false;
                Destroy(forestSign.transform.parent.gameObject);
            }
            forestSign = null;
            forestPassageLocked = false;
            lastPassage = null;
        }

        private bool AtForestPassage(Vector3 position, float radius)
        {
            if (gate == null) return false;
            Vector3 offset = position - gate.transform.position;
            return new Vector2(offset.x, offset.y * forestVertical).sqrMagnitude <= radius * radius;
        }

        private void UpdateTarget(Player player, Stop next)
        {
            PlayerInteractions owner = player.Interactions;
            if (next == target && owner == interactionOwner) return;
            target = next;
            if (next == Stop.None || owner == null)
            {
                SelectTarget(null, null);
                return;
            }

            Transform anchor = room.Anchor(next);
            string text;
            switch (next)
            {
                case Stop.Mira: text = "Поговорить с Мирой"; break;
                case Stop.Journal: text = "Взять журнал"; break;
                case Stop.Valve: text = "Осмотреть вентиль"; break;
                case Stop.Lantern: text = "Проверить фонарь"; break;
                case Stop.Well: text = "Взять пробу из колодца"; break;
                case Stop.PondBank: text = "Взять пробу из пруда"; break;
                default: return;
            }
            SelectTarget(owner, new GreenhouseInteraction(anchor, text, delegate
            {
                if (!HasPlayer(player) || transitioning || TravelBlock(player) != null) return;
                if (!Inside || room.Target(player.transform.position, Stage) != next) return;
                Interact(player, next);
            }));
        }

        private void SelectTarget(PlayerInteractions owner, GreenhouseInteraction next)
        {
            if (interactionOwner != null && interaction != null) interactionOwner.RemoveInteractable(interaction);
            interactionOwner = owner;
            interaction = next;
            if (owner != null && next != null) owner.AddInteractable(next);
        }

        private Place CurrentPlace { get { return Inside ? room.Place : Place.Forest; } }

        private void StartFade(Player player, Place destination, Vector3 approach)
        {
            ScenePortalManager portal = ScenePortalManager.Instance;
            if (portal == null) return;
            visitor = player;
            transitioning = true;
            transitionStarted = Time.unscaledTime;
            if (!Inside)
            {
                returnPosition = approach;
                wasZoomOverridden = player.OverrideCameraZoomLevel;
                previousZoom = player.CameraZoomLevel;
            }
            SelectTarget(null, null);
            target = Stop.None;

            portal.ScreenFadeInOut(Color.black, 14, delegate
            {
                try
                {
                    if (player != Player.Instance || !IsForest()) return;
                    if (destination == Place.Forest) ExitRoom(player, true);
                    else MoveTo(player, destination);
                }
                catch (Exception error)
                {
                    Logger.LogError(error);
                    if (Inside) ExitRoom(player, true);
                    Notify("Не удалось открыть оранжерею.");
                }
            }, delegate
            {
                lastPassage = null;
                transitioning = false;
                if (!Inside) visitor = null;
            });
        }

        private void MoveTo(Player player, Place destination)
        {
            Place previous = CurrentPlace;
            player.UnMount();
            if (room != null) room.Dispose();
            room = new GreenhouseArea(art, player.Camera, destination, previous, Stage);
            player.SetPosition(room.Spawn);
            room.Frame(player, false, MiraWearsWeddingOutfit);
            EnsureQuest(player);
            Logger.LogInfo(destination == Place.Interior ? "Entered the greenhouse interior." : "Entered the greenhouse grounds.");
        }

        private void ExitRoom(Player player, bool moveToForest)
        {
            ClearVisit();
            if (moveToForest)
            {
                player.SetPosition(returnPosition);
                forestPassageLocked = true;
            }
            player.OverrideCameraZoomLevel = wasZoomOverridden;
            if (wasZoomOverridden) player.CameraZoomLevel = previousZoom;
            Logger.LogInfo("Returned from the greenhouse area to ForestA.");
        }

        private void ClearVisit()
        {
            SelectTarget(null, null);
            target = Stop.None;
            lastPassage = null;
            CloseConversation();
            if (room != null) room.Dispose();
            room = null;
        }

        private void LateUpdate()
        {
            UpdateForestSign(Player.Instance);
            Player player = visitor;
            if (!Inside || player == null || !room.Contains(player.transform.position)) return;
            room.Frame(player, TalkingToMira, MiraWearsWeddingOutfit);
        }
    }

    internal sealed class GreenhouseInteraction : IInteractable
    {
        private readonly Action interact;
        private readonly InteractionInfo info;

        internal GreenhouseInteraction(Transform anchor, string text, Action interact)
        {
            this.interact = interact;
            info = new InteractionInfo
            {
                transform = anchor,
                interactionText = new List<string> { text },
                interactionType = InteractionType.HitboxOnly
            };
        }

        public InteractionInfo InteractionPoint
        {
            get
            {
                info.canInteract = info.transform != null;
                if (info.canInteract) info.interactionPoint = info.transform.position + Vector3.up * 0.6f;
                return info;
            }
        }

        public void Interact(int interactType) { interact(); }
        public void EndInteract(int interactType) { }
        public void Target() { }
        public void UnTarget() { }
    }
}
