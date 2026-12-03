using System;
using UnityEngine;
using Wish;

namespace ForgottenGreenhouse
{
    public sealed partial class Greenhouse
    {
        private Chapter Stage
        {
            get { return (Chapter)Mathf.Clamp(GameSave.Instance.GetProgressIntCharacter(ProgressKey), 0, (int)Chapter.Epilogue); }
        }

        private void SetStage(Chapter chapter)
        {
            GameSave.Instance.SetProgressIntCharacter(ProgressKey, (int)chapter);
            if (Inside) room.SetChapter(chapter);
            startNextQuest = true;
            Logger.LogInfo("Greenhouse chapter: " + chapter);
        }

        private void Interact(Player player, Stop stop)
        {
            switch (stop)
            {
                case Stop.Mira:
                    OpenMiraConversation(player);
                    break;
                case Stop.Journal:
                    if (Stage != Chapter.FindJournal) return;
                    SetStage(Chapter.ReturnJournal);
                    EnsureQuest(player);
                    Show("Журнал Миры", false, null, null,
                        "Между страницами лежит засушенный лунник. На полях чертежа написано: «Муфта опять течёт. Купить медь. Заварить чай».");
                    break;
                case Stop.Valve:
                    if (Stage == Chapter.OpenValve)
                    {
                        Show("Медный вентиль", false, "Открыть вентиль", delegate
                        {
                            SetStage(Chapter.Harvest);
                            EnsureQuest(player);
                            Notify("Лунники раскрылись. Поговори с Мирой.");
                        }, "Новая муфта плотно сидит на трубе. Можно открыть воду.");
                    }
                    else
                    {
                        Show("Медный вентиль", false, null, null, Stage >= Chapter.Harvest
                            ? "Вода тихо журчит в трубах."
                            : "Вентиль заклинило. На стыке не хватает медной муфты.");
                    }
                    break;
                case Stop.Lantern:
                    InspectLantern(player);
                    break;
                case Stop.Well:
                    TakeWaterSample(player, TookWellWater, "Старый колодец",
                        "На дне колодца прохладно даже летом. На камнях видны белые полоски.");
                    break;
                case Stop.PondBank:
                    TakeWaterSample(player, TookPondWater, "Пруд",
                        "У западного берега прозрачное мелководье. Между камнями прячутся крошечные рыбки.");
                    break;
            }
        }

        private void InspectLantern(Player player)
        {
            if (Stage != Chapter.CheckLantern) return;
            DayCycle cycle = DayCycle.Instance;
            if (cycle == null || (cycle.Time.Hour >= 5 && cycle.Time.Hour < 18))
            {
                Show("Фонарь", false, null, null, "Стекло чистое, фитиль цел. Стоит вернуться, когда фонарь зажжётся после шести вечера.");
                return;
            }
            Show("Фонарь", false, "Придержать ставню", delegate
            {
                SetStage(Chapter.ReportLantern);
                EnsureQuest(player);
            }, "Ветер треплет расшатанную ставню, и её тень то закрывает огонёк, то отступает.",
                "Стоит придержать ставню, и пятно света на дорожке перестаёт дрожать.");
        }

        private void TakeWaterSample(Player player, string id, string speaker, string description)
        {
            if (Stage != Chapter.SampleWater) return;
            GameSave save = GameSave.Instance;
            if (save.GetProgressBoolCharacter(id))
            {
                Show(speaker, false, null, null, "Бутылочка с пробой уже у тебя.");
                return;
            }
            Show(speaker, false, "Набрать воду", delegate
            {
                save.SetProgressBoolCharacter(id, true);
                if (save.GetProgressBoolCharacter(TookWellWater) && save.GetProgressBoolCharacter(TookPondWater))
                    SetStage(Chapter.ReportWater);
                EnsureQuest(player);
            }, description);
        }

        private void TalkToMira(Player player)
        {
            EnsureQuest(player);
            switch (Stage)
            {
                case Chapter.Arrival:
                    Speak("Я поищу", delegate { SetStage(Chapter.FindJournal); },
                        "[Shy]Ой, привет! Ты открываешь дверь куда тише, чем ветер.",
                        "[Happy]Я Мира. Эту оранжерею построил мой дедушка. Здесь даже зимой цвели лунники.",
                        "[Worried]Я хочу снова их вырастить. Без полива они долго не протянут.",
                        "[Shy]В моём журнале есть чертёж труб. Я оставила его на рабочем столе, кажется. Посмотришь?");
                    break;
                case Chapter.FindJournal:
                    Speak(null, null, "[Neutral]Стол у дальней стены, справа.",
                        "[Laugh]Если увидишь рядом пустую чашку, я уже нашла её. Журнал пока ускользает.");
                    break;
                case Chapter.ReturnJournal:
                    Speak("Отдать журнал", delegate { FinishQuest(player, Chapter.ReturnJournal, Chapter.Repair); },
                        "[Happy]Вот он! Видишь цветок между страницами? Это первый лунник, который я вырастила сама.",
                        "[Neutral]А вот и чертёж. Пять досок на опоры и два медных слитка на муфту. Сможешь их принести?");
                    break;
                case Chapter.Repair:
                    if (!HasQuestMaterials(player, RepairQuest))
                    {
                        Speak(null, null,
                            "[Neutral]Мне нужны пять досок и два медных слитка. Когда починим трубу, вместе проверим, пойдёт ли вода.",
                            "[Angry]Вот упрямая труба. Я уже пообещала ей новое имя, если она протечёт ещё раз.");
                        return;
                    }
                    Speak("Отдать материалы", delegate { FinishQuest(player, Chapter.Repair, Chapter.OpenValve); },
                        "[Happy]Спасибо! Теперь можно укрепить трубу.",
                        "[Laugh]Только держи крылья подальше от горячей муфты… А, верно. Это я себе.",
                        "[Neutral]Вентиль слева, между грядками. Повернёшь его? Я отсюда услышу, пошла ли вода.");
                    break;
                case Chapter.OpenValve:
                    Speak(null, null, "[Neutral]Поверни вентиль слева, между грядками.",
                        "[Happy]У исправной трубы такой звук, будто кто-то играет на флейте.");
                    break;
                case Chapter.Harvest:
                    Speak("Принять награду", delegate { FinishQuest(player, Chapter.Harvest, Chapter.Restored); },
                        "[Laugh]Слышишь? Всё-таки флейта! А вон тот цветок уже раскрылся.",
                        "[Happy]Дедушка говорил, что лунники узнают того, кто их поливает.",
                        "[Shy]Я отложила тебе немного семян. Посадишь их на ферме? Будем смотреть, у кого зацветут раньше.");
                    break;
                case Chapter.Restored:
                    Speak("Проверю фонарь", delegate { SetStage(Chapter.CheckLantern); },
                        "[Happy]Я записала в журнал, что теперь у лунников два садовника. И нарисовала тебя рядом.",
                        "[Laugh]Усики на рисунке мои, честное слово.",
                        "[Worried]Каждый вечер фонарь слева от главной дорожки мигает. Вчера я чуть не свернула к пруду в темноте. Посмотришь, когда он зажжётся после шести?");
                    break;
                case Chapter.CheckLantern:
                    Speak(null, null,
                        "[Worried]Как выйдешь на поляну, посмотри налево от главной дорожки. После шести будет видно, почему дрожит свет.",
                        "[Laugh]С ним всё в порядке днём. Может, он просто стесняется, когда я смотрю.");
                    break;
                case Chapter.ReportLantern:
                    Speak("Рассказать о ставне", delegate { FinishQuest(player, Chapter.ReportLantern, Chapter.OfferSoil); },
                        "[Happy]Ставня разболталась? Хорошо. Найду в ящике новый винт и подтяну её.",
                        "[Shy]Спасибо. Когда у дорожки горит ровный свет, мне проще задержаться здесь допоздна.");
                    break;
                case Chapter.OfferSoil:
                    Speak("Принесу смесь", delegate { SetStage(Chapter.GatherSoil); },
                        "[Worried]Посмотри на новую грядку. Половина лунников уже потянулась к свету, а вторая половина будто решила остаться под землёй.",
                        "[Angry]Я им уже и место уступила у тёплого стекла, и горшки переставила. Упрямые.",
                        "[Happy]Попробую дедушкину смесь. Мне нужны три порции компоста и две порции песка.");
                    break;
                case Chapter.GatherSoil:
                    if (!HasQuestMaterials(player, SoilQuest))
                    {
                        Speak(null, null, "[Neutral]Три порции компоста и две порции песка.",
                            "[Laugh]Я пока оставила у горшка табличку «Начинай расти, как будешь готов». Думаю, у меня с этими лунниками общий характер.");
                        return;
                    }
                    Speak("Отдать компост и песок", delegate { FinishQuest(player, Chapter.GatherSoil, Chapter.OfferWater); },
                        "[Happy]Как раз хватит на пробную грядку. Песок пустит воздух к корням, а компост даст росткам еды.",
                        "[Laugh]Если ничего не взойдёт, в табличке можно будет заменить «расти» на «поспи ещё пять минут».");
                    break;
                case Chapter.OfferWater:
                    Speak("Возьму две пробы", delegate { SetStage(Chapter.SampleWater); },
                        "[Neutral]Почву я записала. Теперь хочу понять, откуда лучше брать воду для молодых лунников.",
                        "[Shy]Мне нужны две пробы. Набери одну в колодце справа от оранжереи, другую на западном берегу пруда. Вот две бутылочки.");
                    break;
                case Chapter.SampleWater:
                    bool hasWell = GameSave.Instance.GetProgressBoolCharacter(TookWellWater);
                    bool hasPond = GameSave.Instance.GetProgressBoolCharacter(TookPondWater);
                    Speak(null, null, hasWell
                        ? "[Happy]Проба из колодца уже есть. Осталась вода с западного берега пруда."
                        : hasPond
                            ? "[Happy]Проба из пруда уже есть. Осталась вода из колодца справа от оранжереи."
                            : "[Neutral]Колодец справа от оранжереи. К пруду подойди с запада, там бережок пологий.");
                    break;
                case Chapter.ReportWater:
                    Speak("Передать обе пробы", delegate { FinishQuest(player, Chapter.ReportWater, Chapter.Epilogue); },
                        "[Happy]Две бутылочки! Воду из пруда я сначала процежу через ткань, а потом полью два одинаковых горшочка.",
                        "[Shy]Ты ведь заметишь, если один зацветёт раньше меня? У меня теперь глаза разбегаются от всех этих грядок.");
                    break;
                case Chapter.Epilogue:
                    SmallTalk();
                    break;
            }
        }

        private void SmallTalk()
        {
            DayCycle cycle = DayCycle.Instance;
            if (MiraCalendar.Select(cycle, false, false) == MiraOutfit.Halloween)
            {
                Speak(null, null, "[Shy]Узнаёшь костюм? Сегодня я Синобу Котё. Весь вечер вышивала эти прожилки на хаори.",
                    "[Laugh]Попыталась скопировать её спокойную улыбку. Лунники впечатлились и все как один продолжили спать.");
                return;
            }
            if (cycle != null && cycle.Season == Season.Winter && (cycle.LightSnow || cycle.Raining))
            {
                Speak(null, null, "[Happy]Снежинки оседают на стекле. В солнечный день я рисую на нём цветы, а сегодня оно само украсилось.",
                    "[Laugh]Слабо верится, что под таким сугробом по-прежнему стоит моя лейка.");
                return;
            }
            if (cycle != null && cycle.Raining)
            {
                Speak(null, null, "[Happy]Послушай, как дождь стрекочет по крыше. В горшках тихо, а над головой целый концерт.",
                    "[Laugh]Ведро я всё равно оставила у двери. Старая привычка.");
                return;
            }
            if (cycle != null && cycle.Time.Hour >= 19)
            {
                Speak(null, null, "[Sad]Вечером я иногда жду, что дедушка снова щёлкнет задвижкой и спросит, остыл ли чай.",
                    "[Happy]Когда слышу твои шаги, иду за второй чашкой.");
                return;
            }
            switch (cycle == null ? Season.Spring : cycle.Season)
            {
                case Season.Summer:
                    Speak(null, null, "[Happy]После обеда камни у пруда прогреваются. На самом плоском я оставляю полотенце.",
                        "[Shy]Однажды утром заметила, что на нём уже кто-то спал. Оставил следы лап и одно перо.");
                    break;
                case Season.Fall:
                    Speak(null, null, "[Angry]Я закрываю дверь ровно настолько, чтобы листья не залетали. Каждый лист на поляне воспринимает это как вызов.",
                        "[Laugh]Вчера веник у меня отобрал ветер. Пришлось искать его у колодца.");
                    break;
                case Season.Winter:
                    Speak(null, null, "[Worried]Сегодня на стекле иней. По углам особенно холодно, поэтому я перенесла к лампе самые маленькие горшки.",
                        "[Shy]И свою чашку тоже. Она у меня ужасно мерзлявая.");
                    break;
                default:
                    Speak(null, null, "[Happy]Сегодня раскрылись три цветка. Считаю до тех пор, пока могу запомнить, какой был первым.",
                        "[Shy]Хочешь, покажу? У одного лепесток заворачивается, как кончик моего усика.");
                    break;
            }
        }

        private void Speak(string accept, Action action, params string[] pages)
        {
            Show(MiraName, true, accept, action, pages);
        }
    }
}
