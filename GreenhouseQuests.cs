using System;
using System.Collections.Generic;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private const string JournalQuest = Id + ".journal";
        private const string RepairQuest = Id + ".repair";
        private const string WaterQuest = Id + ".water";
        private const string LanternQuest = Id + ".lantern";
        private const string SoilQuest = Id + ".soil";
        private const string SamplesQuest = Id + ".samples";
        private const string FoundJournal = Id + ".foundJournal";
        private const string OpenedValve = Id + ".openedValve";
        private const string CheckedLantern = Id + ".checkedLantern";
        private const string TookWellWater = Id + ".tookWellWater";
        private const string TookPondWater = Id + ".tookPondWater";
        private const int Planks = 5;
        private const int Copper = 2;
        private const int Compost = 3;
        private const int Sand = 2;
        private readonly Dictionary<string, QuestAsset> quests = new Dictionary<string, QuestAsset>(StringComparer.Ordinal);
        private CharacterData migratedCharacter;
        private bool startNextQuest;

        private void MakeQuests()
        {
            QuestAsset journal = MakeQuest(JournalQuest, "Потерянный журнал",
                "Мира потеряла журнал с чертежом полива. Поищи его на рабочем столе в оранжерее.",
                100, 40);
            journal.questRequirements = QuestRequirementEnum.Progress;
            journal.questProgressRequirements.Add(ProgressObjective(FoundJournal, "Найди журнал Миры"));

            QuestAsset repair = MakeQuest(RepairQuest, "Детали для полива",
                "Принеси Мире доски для опор и медные слитки для новой муфты.",
                200, 80);
            RequireItems(repair, Reward(ItemID.WoodPlank, Planks), Reward(ItemID.CopperBar, Copper));

            QuestAsset water = MakeQuest(WaterQuest, "Первое цветение",
                "Открой медный вентиль у западных грядок. Затем вернись к Мире.",
                750, 200, Reward(ItemID.MoonplantSeeds, 3));
            water.questRequirements = QuestRequirementEnum.Progress;
            water.questProgressRequirements.Add(ProgressObjective(OpenedValve, "Запусти полив"));

            QuestAsset lantern = MakeQuest(LanternQuest, "Огонёк на поляне",
                "Осмотри фонарь слева от главной дорожки после 18:00 и расскажи Мире, почему он мерцает.",
                450, 120);
            lantern.questRequirements = QuestRequirementEnum.Progress;
            lantern.questProgressRequirements.Add(ProgressObjective(CheckedLantern, "Осмотри фонарь после 18:00"));

            QuestAsset soil = MakeQuest(SoilQuest, "Грядка для упрямцев",
                "Принеси Мире три порции компоста и две порции песка. Мира хочет смешать новую почву для лунников.",
                600, 160, Reward(ItemID.MoonplantSeeds, 2));
            RequireItems(soil, Reward(ItemID.Compost, Compost), Reward(ItemID.Sand, Sand));

            QuestAsset samples = MakeQuest(SamplesQuest, "Две капли",
                "Набери воду из колодца и с западного берега пруда на поляне. Отнеси обе пробы Мире.",
                850, 220, Reward(ItemID.SimpleWaterFertilizer, 5));
            samples.questRequirements = QuestRequirementEnum.Progress;
            samples.questProgressRequirements.Add(ProgressObjective(TookWellWater, "Взять пробу из колодца"));
            samples.questProgressRequirements.Add(ProgressObjective(TookPondWater, "Взять пробу из пруда"));
        }

        private static void RequireItems(QuestAsset asset, params SerializedItemDataAmount[] items)
        {
            asset.questRequirements = QuestRequirementEnum.Items;
            asset.itemRequirements.Add(new ItemCollectionQuestRequirement
            {
                items = new List<ItemInfo>(),
                items2 = new List<SerializedItemDataAmount>(items),
                takeItems = true
            });
        }

        private QuestAsset MakeQuest(string id, string title, string description, int coins, int bonusExperience,
            params SerializedItemDataAmount[] rewards)
        {
            QuestAsset asset = ScriptableObject.CreateInstance<QuestAsset>();
            asset.name = id;
            asset.questName = title;
            asset.questDescription = description;
            asset.npcToTurnInTo = MiraKey;
            asset.keyNPCToTurnInTo = MiraName;
            asset.overrideTurnInText = "Вернуться к Мире в оранжерею";
            asset.keyOverrideTurnInText = string.Empty;
            asset.questType = QuestType.SunHavenNorml;
            asset.daysToDo = -1;
            asset.questProgressRequirements = new List<QuestProgressRequirement>();
            asset.itemRequirements = new List<ItemCollectionQuestRequirement>();
            asset.killRequirements = new List<QuestKillRequirement>();
            asset.acceptQuestItems2 = new List<SerializedItemDataAmount>();
            asset.removeItemsOnComplete2 = new List<SerializedItemDataAmount>();
            asset.giveItemsOnComplete2 = new List<SerializedItemDataAmount>();
            asset.guaranteeRewards2 = new List<SerializedItemDataAmount> { Reward(ItemID.Coins, coins) };
            asset.guaranteeRewards2.AddRange(rewards);
            asset.choiceRewards2 = new List<SerializedItemDataAmount>
            {
                Reward(ItemID.Coins, coins),
                Reward(ItemID.FarmingEXP, bonusExperience),
                Reward(ItemID.ExplorationEXP, bonusExperience)
            };
            quests.Add(id, asset);
            return asset;
        }

        private static SerializedItemDataAmount Reward(int item, int amount)
        {
            return new SerializedItemDataAmount { id = item, amount = amount };
        }

        private static QuestProgressRequirement ProgressObjective(string id, string title)
        {
            return new QuestProgressRequirement
            {
                progressName = title,
                questProgress = new List<QuestProgress> { new QuestProgress { progress = id, amount = 1 } }
            };
        }

        private static bool FindGreenhouseQuest(string name, ref QuestAsset __result)
        {
            return active == null || name == null || !active.quests.TryGetValue(name, out __result);
        }

        private static void PrepareQuestPortrait(QuestAsset questAsset)
        {
            if (active == null || questAsset == null || questAsset.npcToTurnInTo != MiraKey) return;
            if (NPCManager.Instance != null) NPCManager.Instance.npcImages[MiraKey] = active.art.QuestPortrait;
        }

        private static string QuestFor(Chapter chapter)
        {
            switch (chapter)
            {
                case Chapter.FindJournal:
                case Chapter.ReturnJournal: return JournalQuest;
                case Chapter.Repair: return RepairQuest;
                case Chapter.OpenValve:
                case Chapter.Harvest: return WaterQuest;
                case Chapter.CheckLantern:
                case Chapter.ReportLantern: return LanternQuest;
                case Chapter.GatherSoil: return SoilQuest;
                case Chapter.SampleWater:
                case Chapter.ReportWater: return SamplesQuest;
                default: return null;
            }
        }

        private void EnsureQuest(Player player)
        {
            string id = QuestFor(Stage);
            if (id == null || player.QuestList == null) return;

            if (!player.QuestList.HasQuest(id) && !GameSave.Instance.GetProgressBoolCharacter(id))
            {
                player.QuestList.StartQuest(quests[id]);
                if (player.QuestList.HasQuest(id)) Logger.LogInfo("Greenhouse quest registered in player journal: " + id);
            }

            if (!player.QuestList.HasQuest(id)) return;
            Quest quest = player.QuestList.GetQuest(id);
            quest.questAsset = quests[id];
            if (Stage == Chapter.ReturnJournal && quest.GetProgress(FoundJournal) < 1)
                quest.SetProgress(FoundJournal, 1);
            if (Stage == Chapter.Harvest && quest.GetProgress(OpenedValve) < 1)
                quest.SetProgress(OpenedValve, 1);
            if (Stage == Chapter.ReportLantern && quest.GetProgress(CheckedLantern) < 1)
                quest.SetProgress(CheckedLantern, 1);
            if (Stage == Chapter.SampleWater || Stage == Chapter.ReportWater)
            {
                SyncSample(quest, TookWellWater);
                SyncSample(quest, TookPondWater);
            }
        }

        private static void SyncSample(Quest quest, string id)
        {
            if (GameSave.Instance.GetProgressBoolCharacter(id) && quest.GetProgress(id) < 1)
                quest.SetProgress(id, 1);
        }

        private void UpdateQuests(Player player)
        {
            if (player.QuestList == null || ScenePortalManager.Instance == null
                || !ScenePortalManager.Instance.FinishedLoadingGame) return;

            CharacterData character = GameSave.CurrentCharacter;
            if (ReferenceEquals(character, migratedCharacter) && !startNextQuest) return;
            if (Stage != Chapter.Arrival) RegisterMiraMeeting();
            EnsureQuest(player);
            migratedCharacter = character;
            startNextQuest = false;
        }

        private static bool RewardPanelOpen()
        {
            return QuestRewards.Instance != null && QuestRewards.Instance.AcceptingRewards;
        }

        private void FinishQuest(Player player, Chapter expected, Chapter next)
        {
            if (Stage != expected || RewardPanelOpen()) return;
            string id = QuestFor(expected);
            if (id == null || player.QuestList == null || !HasQuestMaterials(player, id)) return;
            EnsureQuest(player);
            if (!player.QuestList.HasQuest(id)) return;
            player.QuestList.CompleteQuest(id, delegate
            {
                SetStage(next);
            });
        }

        private bool HasQuestMaterials(Player player, string id)
        {
            foreach (ItemCollectionQuestRequirement requirement in quests[id].itemRequirements)
                foreach (SerializedItemDataAmount item in requirement.items2)
                    if (!player.Inventory.HasEnough(item.id, item.amount)) return false;
            return true;
        }

        private void DestroyQuests()
        {
            if (NPCManager.Instance != null) NPCManager.Instance.npcImages.Remove(MiraKey);
            foreach (QuestAsset quest in quests.Values) Destroy(quest);
            quests.Clear();
        }
    }
}
