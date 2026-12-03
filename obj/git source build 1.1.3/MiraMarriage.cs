using System;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private const string MiraDatingKey = "Dating" + MiraKey;
        private const string MiraMarriedKey = "MarriedTo" + MiraKey;
        private const string MiraDateKey = Id + ".firstDate";
        private const string MiraCeremonyDayKey = Id + ".ceremonyDay";
        private const float MiraDatingThreshold = 25f;
        private const float MiraDateThreshold = 50f;
        private const float MiraProposalThreshold = 75f;

        private static bool MiraDating { get { return MiraRomanceFlag(MiraDatingKey); } }
        private static bool MiraMarried { get { return MiraRomanceFlag(MiraMarriedKey); } }
        private static bool MiraEngaged { get { return !MiraMarried && MiraCeremonyDay > 0; } }
        private static bool MiraWeddingAvailable
        {
            get
            {
                return MiraEngaged && DayCycle.Instance != null && DayCycle.Day >= MiraCeremonyDay
                    && !HasOtherCommitment();
            }
        }

        private bool MiraWearsWeddingOutfit
        {
            get { return CurrentPlace == Place.Interior && (miraWeddingDialogue || MiraWeddingAvailable); }
        }

        private static bool MiraDateAvailable
        {
            get
            {
                return MiraDating && !MiraEngaged && !MiraMarried && !MiraRomanceFlag(MiraDateKey)
                    && MiraRelationship >= MiraDateThreshold;
            }
        }

        private static float MiraRelationshipCap
        {
            get { return MiraMarried ? 100f : MiraDating || MiraEngaged ? 75f : 50f; }
        }

        private static bool MiraRomanceFlag(string key)
        {
            return GameSave.Instance != null && GameSave.Instance.CurrentSave != null
                && GameSave.CurrentCharacter != null && GameSave.Instance.GetProgressBoolCharacter(key);
        }

        private static int MiraCeremonyDay
        {
            get
            {
                return GameSave.Instance == null || GameSave.Instance.CurrentSave == null || GameSave.CurrentCharacter == null
                    ? 0
                    : GameSave.Instance.GetProgressIntCharacter(MiraCeremonyDayKey);
            }
        }

        private void AddMiraMarriagePatches()
        {
            Patch(typeof(NPCAI), "HandleWeddingRing", "PreventDuplicateMarriage");
        }

        private static bool PreventDuplicateMarriage(ref bool response, ref string __result)
        {
            if (active == null || (!MiraEngaged && !MiraMarried)) return true;
            Player player = Player.Instance;
            if (player == null || player.Inventory == null) return true;

            // The stock gift picker has already removed the ring when it calls HandleWeddingRing.
            player.Inventory.AddItem(ItemID.EngagementRing);
            response = false;
            __result = "Ты уже дал обещание Мире. Я верну тебе кольцо.";
            return false;
        }

        private static bool HasOtherCommitment()
        {
            var save = GameSave.Instance;
            return save.GetProgressBoolCharacter("Married") || save.GetProgressBoolCharacter("EngagedToRNPC")
                || !string.IsNullOrWhiteSpace(save.GetProgressStringCharacter("MarriedWith"));
        }

        private bool CanTalkToMiraHere(Player player)
        {
            return player != null && visitor == player && player == Player.Instance
                && CurrentPlace == Place.Interior && !GameManager.Multiplayer;
        }

        private bool TryMiraRomanceItem(Player player, int id, Func<bool> consume)
        {
            if (id != ItemID.LoveLetter && id != ItemID.EngagementRing && id != ItemID.MemoryLossPotion)
                return false;
            if (!CanTalkToMiraHere(player)) return true;

            switch (id)
            {
                case ItemID.LoveLetter: OfferMiraDating(consume); break;
                case ItemID.EngagementRing: OfferMiraProposal(consume); break;
                case ItemID.MemoryLossPotion: OfferMiraSeparation(consume); break;
            }
            return true;
        }

        private void OfferMiraDating(Func<bool> consume)
        {
            if (MiraDating || MiraEngaged || MiraMarried)
            {
                Speak(null, null, "[Happy]Я храню твоё письмо между страницами дневника. Одного мне хватает.");
                return;
            }
            if (HasOtherCommitment())
            {
                Speak(null, null, "[Sad]Мне приятно, что ты написал мне. Но у тебя уже есть обещание, которое я хочу уважать.");
                return;
            }
            if (MiraRelationship < MiraDatingThreshold)
            {
                Speak(null, null, "[Shy]Письмо очень тёплое. Давай пока будем чаще видеться? Когда лучше узнаем друг друга, я смогу ответить.");
                return;
            }
            Speak("Начать встречаться", delegate
            {
                if (MiraDating || MiraEngaged || MiraMarried || HasOtherCommitment() || MiraRelationship < MiraDatingThreshold)
                    return;
                if (!ConsumeRomanceItem(consume)) return;
                GameSave.Instance.SetProgressBoolCharacter(MiraDatingKey, true);
                Notify("Вы с Мирой теперь встречаетесь.");
            },
                "[Shy]Я прочла письмо дважды. Во второй раз усики всё равно выдали меня.",
                "[Happy]Да. Я тоже хочу видеться с тобой просто потому, что мне хорошо рядом.");
        }

        private bool TryMiraDate(Player player)
        {
            if (!CanTalkToMiraHere(player) || !MiraDateAvailable) return false;
            Speak("Остаться на чай", delegate
            {
                if (!MiraDateAvailable) return;
                GameSave.Instance.SetProgressBoolCharacter(MiraDateKey, true);
            },
                "[Shy]Я заварила мяту и поставила две чашки у окна. Посидишь со мной?",
                "[Happy]Когда дождь бьёт по стеклу, дедушка говорил, что крыша учится играть на барабане.",
                "[Laugh]А я училась заваривать чай. До сих пор иногда получается полив.",
                "[Shy]Рядом с тобой мне легко помолчать. Пусть у нас почаще будут такие вечера.");
            return true;
        }

        private void OfferMiraProposal(Func<bool> consume)
        {
            if (MiraMarried || MiraEngaged)
            {
                Speak(null, null, "[Laugh]Одно «да» от меня уже есть. Я помню, даже когда забываю поставить чайник.");
                return;
            }
            if (HasOtherCommitment())
            {
                Speak(null, null, "[Sad]Я не могу принять кольцо, пока у тебя есть другая помолвка или брак.");
                return;
            }
            if (!MiraDating || MiraRelationship < MiraProposalThreshold || !MiraRomanceFlag(MiraDateKey))
            {
                Speak(null, null, "[Shy]Давай дадим себе ещё немного времени. Сначала узнаем, каково нам на свидании и в обычные дни.");
                return;
            }
            Speak("Сделать предложение", delegate
            {
                if (!MiraDating || MiraEngaged || MiraMarried || HasOtherCommitment()
                    || MiraRelationship < MiraProposalThreshold || !MiraRomanceFlag(MiraDateKey))
                    return;
                if (!ConsumeRomanceItem(consume)) return;
                GameSave.Instance.SetProgressIntCharacter(MiraCeremonyDayKey, DayCycle.Day + 1);
                Notify("Вы помолвлены. Свадьбу можно сыграть в оранжерее со следующего дня.");
            },
                "[Worried]Кольцо… Можно я минутку подержу твою руку? Мне так легче собрать мысли.",
                "[Happy]Я хочу выйти за тебя. Давай устроим свадьбу прямо здесь, среди лунников.",
                "[Shy]Приходи с завтрашнего дня. Я успею повесить фонарики и повторить клятву, чтобы от волнения ничего не забыть.");
        }

        private bool TryMiraWedding(Player player)
        {
            if (!CanTalkToMiraHere(player) || !MiraEngaged) return false;
            if (HasOtherCommitment())
            {
                Speak(null, null, "[Sad]Для нашей свадьбы нужно сначала уладить другое обещание, которое ты дал.");
                return true;
            }
            if (DayCycle.Day < MiraCeremonyDay)
            {
                Speak(null, null, "[Happy]Завтра я буду ждать тебя здесь. Уже отложила две чашки для нашего первого семейного чая.");
                return true;
            }
            Show(MiraName, true, "Обменяться клятвами", delegate
            {
                if (!CanTalkToMiraHere(player) || !MiraWeddingAvailable)
                    return;
                var save = GameSave.Instance;
                save.SetProgressBoolCharacter(MiraMarriedKey, true);
                save.SetProgressBoolCharacter(MiraDatingKey, false);
                save.SetProgressIntCharacter(MiraCeremonyDayKey, 0);
                player.Inventory.AddItem(ItemID.EnchantedWeddingRing);
                Notify("Вы с Мирой поженились.");
                Show(MiraName, true, null, null, new[]
                {
                    "[Happy]Ну вот. Теперь эти лунники будут помнить нашу свадьбу."
                }, wedding: true);
            }, new[]
            {
                "[Shy]Я вышила на подоле первый лунник, который вырастила здесь. Думала, он поможет собраться с мыслями.",
                "[Shy]Я думала, что найду идеальные слова. А потом увидела тебя у двери и забыла всё, кроме самого простого.",
                "[Happy]Я обещаю оставлять тебе свет, слушать тебя и вместе с тобой начинать сначала, когда понадобится.",
                "[Laugh]И обещаю вырастить столько лунников, сколько поместится между нами и чайником.",
                "[Happy]Я выбираю тебя. Сегодня и во все дни после."
            }, wedding: true);
            return true;
        }

        private void OfferMiraSeparation(Func<bool> consume)
        {
            if (!MiraDating && !MiraEngaged && !MiraMarried)
            {
                Speak(null, null, "[Neutral]У нас нет обещаний, для которых нужно это зелье. Я оставлю его тебе.");
                return;
            }
            Speak(MiraMarried ? "Расторгнуть брак" : "Расстаться", delegate
            {
                if ((!MiraDating && !MiraEngaged && !MiraMarried) || !ConsumeRomanceItem(consume)) return;
                var save = GameSave.Instance;
                save.SetProgressBoolCharacter(MiraMarriedKey, false);
                save.SetProgressBoolCharacter(MiraDatingKey, false);
                save.SetProgressBoolCharacter(MiraDateKey, false);
                save.SetProgressIntCharacter(MiraCeremonyDayKey, 0);
                GameSave.CurrentCharacter.Relationships[MiraKey] = Math.Min(50f, MiraRelationship);
                Notify("Вы с Мирой решили остаться друзьями.");
            },
                "[Sad]Зелье забвения. Я понимаю, что это значит.",
                "[Neutral]Если ты уверен в решении, мы сможем остаться друзьями. Ты всегда сможешь зайти сюда на чай.");
        }

        private static bool ConsumeRomanceItem(Func<bool> consume)
        {
            if (consume != null && consume()) return true;
            Notify("Выбранного предмета уже нет в сумке.");
            return false;
        }
    }
}
