using System;
using System.Collections.Generic;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private const string MiraMetKey = "TalkedTo" + MiraKey;
        private const string MiraLastTalkDay = Id + ".lastTalkDay";

        private static float MiraRelationship
        {
            get
            {
                GameSave save = GameSave.Instance;
                CharacterData character = save == null || save.CurrentSave == null ? null : GameSave.CurrentCharacter;
                float points;
                return character != null && character.Relationships.TryGetValue(MiraKey, out points) ? points : 0f;
            }
        }

        private static void ChangeMiraRelationship(float points, bool fromGift)
        {
            Player player = Player.Instance;
            GameSave save = GameSave.Instance;
            if (save == null || save.CurrentSave == null || GameSave.CurrentCharacter == null || points == 0f) return;
            if (points > 0f && fromGift && player != null
                && Utilities.Chance(player.GetStat(StatType.RomanceBonus) / 5f))
                points += 1f;

            float previous = MiraRelationship;
            float current = Mathf.Clamp(previous + points, 0f, MiraRelationshipCap);
            if (current == previous) return;
            GameSave.CurrentCharacter.Relationships[MiraKey] = current;
            ShowMiraRelationshipChange(previous, current);
        }

        private static void RegisterMiraMeeting()
        {
            GameSave save = GameSave.Instance;
            if (save.GetProgressBoolCharacter(MiraMetKey)) return;
            save.SetProgressBoolCharacter(MiraMetKey, true);
            Dictionary<string, float> relationships = GameSave.CurrentCharacter.Relationships;
            if (!relationships.ContainsKey(MiraKey)) relationships.Add(MiraKey, 0f);
        }

        private void OpenMiraConversation(Player player)
        {
            RegisterMiraMeeting();
            Action selected = null;
            var responses = new Dictionary<int, Response>
            {
                { 0, MakeResponse("Поговорить", delegate { selected = ChatWithMira; }) },
                { 1, MakeResponse("Об оранжерее", delegate { selected = delegate
                    {
                        CountMiraConversation();
                        TalkToMira(player);
                    }; }) },
                { 2, MakeResponse("Подарить подарок", delegate { selected = delegate { TryMiraGift(player); }; }) }
            };
            if (MiraEngaged)
                responses.Add(3, MakeResponse("О нашей свадьбе", delegate { selected = delegate { TryMiraWedding(player); }; }));
            else if (MiraDateAvailable)
                responses.Add(3, MakeResponse("Сходить на свидание", delegate { selected = delegate { TryMiraDate(player); }; }));
            else
                responses.Add(3, MakeResponse("До встречи", delegate { }));
            PresentGreenhouseDialogue(MiraName, true, responses, delegate
            {
                if (selected != null) selected();
            }, new[] { MiraGreeting() });
        }

        private static string MiraGreeting()
        {
            if (MiraMarried) return "[Happy]Вот ты где. Подожди минутку, я поставлю лейку.";
            if (MiraEngaged) return "[Shy]Я всё ещё верчу кольцо, когда задумываюсь. Слышишь? Оно тихонько звенит о горшок.";
            if (MiraDating) return "[Happy]Как хорошо, что ты пришёл. Я как раз освободила место рядом с собой.";
            if (MiraRelationship >= 25f) return "[Happy]Я уже научилась узнавать твои шаги. Как ты сегодня?";
            return "[Shy]Привет! Проходи, у окна сейчас светлее всего.";
        }

        private static void CountMiraConversation()
        {
            if (DayCycle.Instance == null) return;
            GameSave save = GameSave.Instance;
            int day = DayCycle.Day;
            int previous;
            if (save.TryGetProgressIntCharacter(MiraLastTalkDay, out previous) && previous == day) return;
            save.SetProgressIntCharacter(MiraLastTalkDay, day);
            ChangeMiraRelationship(1f, false);
        }

        private void ChatWithMira()
        {
            CountMiraConversation();
            int day = DayCycle.Instance == null ? 0 : DayCycle.Day;
            bool alternate = day % 2 == 0;
            if (MiraMarried)
            {
                if (alternate)
                    Speak(null, null, "[Happy]У нас в журнале теперь две закладки. Твоя отмечает полив, моя — страницу, где мы записали наши клятвы.",
                        "[Shy]Я часто открываю её, даже когда собиралась свериться с поливом.");
                else
                    Speak(null, null, "[Happy]Взгляни на лунник у двери. Я пересадила его в горшок, который мы поставили там на свадьбе.",
                        "[Laugh]Он растёт прямо в проход. Видимо, ему тоже хочется встречать тебя первым.");
                return;
            }
            if (MiraEngaged)
            {
                Speak(null, null, "[Shy]Я подсыпала корицы в чай, пока придумывала, что сказать тебе на свадьбе.",
                    "[Laugh]Слова всё ещё путаются. Зато чай получился отличный.");
                return;
            }
            if (MiraDating)
            {
                if (MiraDateAvailable)
                    Speak(null, null, "[Shy]Я освободила вечер. Если хочешь, можем посидеть только вдвоём и оставить лейки в покое.",
                        "[Happy]Я бы назвала это настоящим свиданием.");
                else if (MiraRelationship >= 75f)
                    Speak(null, null, "[Happy]Раньше я берегла переднюю грядку для редкого цветка. Кажется, теперь хочу поставить там две чашки и усадить тебя рядом.",
                        "[Shy]Если захочешь сделать мне предложение, я приму обручальное кольцо.");
                else if (alternate)
                    Speak(null, null, "[Happy]Перенесла наш чай к двери. Оттуда удобно смотреть, как сумерки ползут от пруда к деревьям.",
                        "[Shy]Вчера я хотела взять тебя за руку. Сегодня, кажется, уже смогу.");
                else
                    Speak(null, null, "[Laugh]Я училась писать твоё имя пером. Теперь каждую страницу с кляксой можно считать любовной запиской.",
                        "[Shy]Оставлю лучшую тебе.");
                return;
            }
            if (MiraRelationship >= 25f)
            {
                if (alternate)
                    Speak(null, null, "[Shy]К тебе я привыкла быстрее, чем к звону новой лейки. Когда дверь открывается, сначала надеюсь, что это ты.",
                        "[Happy]Если тебе хочется, чтобы между нами было что-то большее, можешь подарить мне любовное письмо.");
                else
                    Speak(null, null, "[Sad]Дедушка говорил, что сад легче растить вдвоём. Я долго думала, что он имел в виду тяжёлые лейки.",
                        "[Happy]А теперь замечаю, как приятно делить даже тихий день с тобой.");
                return;
            }
            if (MiraRelationship >= 10f)
            {
                if (alternate)
                    Speak(null, null, "[Happy]Я рисую в журнале всё, что приносят из леса. У тебя всегда найдётся история даже для самого обычного яблока.",
                        "[Laugh]Моя история для яблока обычно короткая. Его уже нет.");
                else
                    Speak(null, null, "[Worried]С утра перепутала горшки. Теперь у одного лунника на бирке расписание подкормки на неделю, а у другого написано «чай».",
                        "[Laugh]Надеюсь, они не умеют читать.");
                return;
            }
            if (alternate)
                Speak(null, null, "[Shy]Я люблю работать рано утром. Стекло ещё прохладное, а между горшками слышно, как просыпается лес.",
                    "[Happy]Если заглянешь пораньше, покажу тебе, где первые лучи падают на лунники.");
            else
                Speak(null, null, "[Neutral]Иногда я составляю каталог семян. Заходи, если найдёшь в лесу что-нибудь необычное.",
                    "[Shy]Только предупреди, если оно жужжит. Усики от этого ужасно щекочет.");
        }
    }
}
