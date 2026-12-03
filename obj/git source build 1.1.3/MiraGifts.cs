using System.Collections;
using System.Linq;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private const string MiraGiftDayKey = Id + ".giftDay";
        private const string MiraGiftPause = "gifting";
        private const int LovedGift = 4;
        private const int LikedGift = 3;
        private const int NeutralGift = 1;
        private const int DislikedGift = -1;

        private struct GiftPreference
        {
            public readonly int ItemId;
            public readonly string Name;
            public readonly int Points;

            public GiftPreference(int itemId, string name, int points)
            {
                ItemId = itemId;
                Name = name;
                Points = points;
            }
        }

        private static readonly GiftPreference[] MiraGiftPreferences =
        {
            new GiftPreference(ItemID.Moonplant, "лунник", LovedGift),
            new GiftPreference(ItemID.LavenderHoney, "лавандовый мёд", LovedGift),
            new GiftPreference(ItemID.Tea, "чай", LovedGift),
            new GiftPreference(ItemID.Orchid, "орхидея", LovedGift),
            new GiftPreference(ItemID.Lavender, "лаванда", LikedGift),
            new GiftPreference(ItemID.Lily, "лилия", LikedGift),
            new GiftPreference(ItemID.Honey, "мёд", LikedGift),
            new GiftPreference(ItemID.Silk, "шёлк", LikedGift),
            new GiftPreference(ItemID.BlueberryPie, "черничный пирог", LikedGift),
            new GiftPreference(ItemID.Coal, "уголь", DislikedGift),
            new GiftPreference(ItemID.StickySap, "липкий сок", DislikedGift),
            new GiftPreference(ItemID.ToughTrashBag, "мешок с мусором", DislikedGift)
        };

        private static string MiraGiftPreferencesText
        {
            get
            {
                return "Любимые подарки, +4\n" + GiftNames(LovedGift)
                    + "\n\nНравятся, +3\n" + GiftNames(LikedGift)
                    + "\n\nОбычные подарки, +1"
                    + "\n\nНе нравятся, −1\n" + GiftNames(DislikedGift);
            }
        }

        private static string GiftNames(int points)
        {
            return string.Join(", ", MiraGiftPreferences.Where(gift => gift.Points == points).Select(GiftName));
        }

        private static string GiftName(GiftPreference gift)
        {
            ItemInfoDatabase catalog = ItemInfoDatabase.Instance;
            ItemSellInfo item;
            return catalog != null && catalog.allItemSellInfos != null
                && catalog.allItemSellInfos.TryGetValue(gift.ItemId, out item)
                ? LocalizeText.TranslateText(item.keyName, item.name)
                : gift.Name;
        }

        private static int MiraGiftPoints(int itemId)
        {
            foreach (GiftPreference gift in MiraGiftPreferences)
                if (gift.ItemId == itemId) return gift.Points;
            return NeutralGift;
        }

        private static bool MiraGiftedToday
        {
            get
            {
                int lastDay;
                return GameSave.Instance != null && GameSave.Instance.CurrentSave != null
                    && GameSave.Instance.TryGetProgressIntCharacter(MiraGiftDayKey, out lastDay)
                    && lastDay == DayCycle.Day;
            }
        }

        private static bool IsOccupiedSlot(Inventory bag, int index)
        {
            return bag != null && bag.Items != null && index >= 0 && index < bag.Items.Count
                && bag.Items[index] != null && bag.Items[index].amount > 0 && bag.Items[index].item != null;
        }

        private bool TryMiraGift(Player player)
        {
            if (!HasPlayer(player) || visitor != player || CurrentPlace != Place.Interior
                || UIHandler.Instance == null || UIHandler.InventoryOpen || player.PlayerInventory == null) return false;

            CharacterData character = GameSave.CurrentCharacter;
            PlayerInventory inventory = player.PlayerInventory;
            player.AddPauseObject(MiraGiftPause);
            UIHandler.Instance.OpenInventory(0, true, false);
            inventory.SetGiftingMode(true, item =>
            {
                player.RemovePauseObject(MiraGiftPause);
                int index = PlayerInventory.GIFT_INDEX;
                if (item != null && IsOccupiedSlot(inventory, index))
                    StartCoroutine(ResolveMiraGift(player, character, item, inventory.Items[index].amount));
            });
            return true;
        }

        private IEnumerator ResolveMiraGift(Player player, CharacterData character, Item item, int amount)
        {
            // The stock picker clears its gift slot after the close callback returns.
            yield return null;
            if (!HasPlayer(player) || !ReferenceEquals(character, GameSave.CurrentCharacter)) yield break;

            int id = item.ID();
            if (id == ItemID.LoveLetter || id == ItemID.EngagementRing || id == ItemID.MemoryLossPotion)
            {
                ReturnMiraGift(player, item, amount);
                if (CanResolveMiraGift(player, character))
                    TryMiraRomanceItem(player, id, () => CanResolveMiraGift(player, character)
                        && TryConsumeMiraGiftFromBag(player, item));
                yield break;
            }

            bool canResolve = CanResolveMiraGift(player, character);
            if (!canResolve || MiraGiftedToday || !PSS.Database.ValidID(id))
            {
                ReturnMiraGift(player, item, amount);
                if (canResolve && MiraGiftedToday)
                    Speak(null, null, "[Happy]Я уже получила от тебя подарок сегодня. Спасибо, что снова вспомнил обо мне.");
                yield break;
            }

            PSS.Database.GetData<ItemData>(id, data =>
            {
                if (!HasPlayer(player) || !ReferenceEquals(character, GameSave.CurrentCharacter)) return;
                if (!CanResolveMiraGift(player, character) || MiraGiftedToday)
                {
                    ReturnMiraGift(player, item, amount);
                    return;
                }
                if (data == null || data.category == ItemCategory.Quest)
                {
                    ReturnMiraGift(player, item, amount);
                    Speak(null, null, "[Worried]Сохрани это пока у себя. Похоже, оно ещё тебе пригодится.");
                    return;
                }

                // The picker already consumed this selection. Keep one item and return any excess.
                if (amount > 1) ReturnMiraGift(player, item, amount - 1);
                GameSave.Instance.SetProgressIntCharacter(MiraGiftDayKey, DayCycle.Day);
                int points = MiraGiftPoints(id);
                ChangeMiraRelationship(points, true);
                switch (points)
                {
                    case LovedGift:
                        Speak(null, null, "[Happy]Это же одно из моих любимых! Я оставлю его рядом с журналом, чтобы почаще видеть.");
                        break;
                    case LikedGift:
                        Speak(null, null, "[Shy]Как мило, что ты обо мне подумал. Спасибо, я очень рада.");
                        break;
                    case DislikedGift:
                        Speak(null, null, "[Worried]Эм… спасибо. Пожалуй, оставлю это у двери, подальше от грядок.");
                        break;
                    default:
                        Speak(null, null, "[Happy]Спасибо за подарок! Найду для него место.");
                        break;
                }
            }, () =>
            {
                if (HasPlayer(player) && ReferenceEquals(character, GameSave.CurrentCharacter))
                    ReturnMiraGift(player, item, amount);
            });
        }

        private bool CanResolveMiraGift(Player player, CharacterData character)
        {
            return HasPlayer(player) && ReferenceEquals(character, GameSave.CurrentCharacter)
                && visitor == player && CurrentPlace == Place.Interior && !transitioning;
        }

        private static void ReturnMiraGift(Player player, Item item, int amount)
        {
            player.Inventory.AddItem(item, amount, 0, false, false);
        }

        private static bool TryConsumeMiraGiftFromBag(Player player, Item item)
        {
            Inventory bag = player.Inventory;
            if (bag == null || bag.Items == null) return false;
            int slots = Mathf.Min(bag.maxSlots, bag.Items.Count);
            for (int i = 0; i < slots; i++)
            {
                if (!IsOccupiedSlot(bag, i)) continue;
                Item inSlot = bag.Items[i].item;
                if (inSlot.ID() != item.ID() || !inSlot.EquivalentItem(item)) continue;
                bag.RemoveItemAt(i, 1);
                return true;
            }
            return false;
        }
    }
}
