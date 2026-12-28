using System.Collections.Generic;

namespace SixtyFun.Cats
{
    /// <summary>English lines by their Russian original. Jokes are written anew, not translated word for word; the tone is in Docs/Tone_Principle.md: pride may be hurt, cats may not.</summary>
    public static class LocEnglish
    {
        public static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            // ---- the cats and the devices
            { "Рыжий", "Ginger" }, { "Бордо", "Bordo" },
            { "Клавиатура и мышь", "Keyboard and mouse" }, { "Стрелки", "Arrow keys" }, { "Геймпад", "Gamepad" }, { "Левый стик", "Left stick" },
            { "Пробел", "Space" }, { "ЛКМ", "LMB" }, { "Пр. Ctrl", "R Ctrl" }, { "Пр. Shift", "R Shift" }, { "Квадрат", "Square" }, { "Круг", "Circle" }, { "Треугольник", "Triangle" },

            // ---- main menu, pause, settings
            { "Играть", "Play" }, { "Как играть", "How to play" }, { "Настройки", "Settings" }, { "Выход", "Quit" }, { "Назад", "Back" },
            { "Маляр делает ремонт: не дайте закончить 75%.\nА из его вещей постройте дом на чердаке.", "The painter is redecorating: keep him under 75%.\nAnd build a house in the attic from his things." },
            { "Точно уходите?", "Leaving already?" }, { "Остаться", "Stay" }, { "Выйти", "Leave" }, { "Мяукнуть", "Meow" }, { "МЯУ!", "MEOW!" },
            { "ПАУЗА", "PAUSED" }, { "Продолжить", "Resume" }, { "Смена заново", "Restart shift" }, { "Пропустить урок", "Skip the lesson" }, { "Управление", "Controls" }, { "Сменить игроков", "Change players" }, { "В главное меню", "Main menu" },
            { "Урок подождёт", "The lesson can wait" }, { "Осталось {0} с, ремонт {1}%", "{0} s left, {1}% decorated" }, { "Вернуться в игру", "Back to the game" }, { "Геймпад отключился", "Gamepad disconnected" },
            { "Портить ремонт", "Ruin the renovation" }, { "Прыгать", "Jump" }, { "Отвлекать маляра", "Distract the painter" }, { "Сделать невинный вид", "Look innocent" }, { "Брать, толкать, спасать", "Grab, shove, rescue" },
            { "Открываем квартиру", "Opening the flat" }, { "Готово!", "Ready!" }, { "Готовим шейдеры: комната {0} из {1}", "Preparing shaders: room {0} of {1}" }, { "Готовим шейдеры: клочья и эффекты", "Preparing shaders: scraps and effects" },
            { "Графика", "Graphics" }, { "Высокая", "High" }, { "Средняя", "Medium" }, { "Низкая", "Low" },
            { "Ищи, чем занять маляра. Пока он занят, громи!", "Keep the painter busy. While he is, wreck the place!" }, { "Попался? Друг может тебя вытащить.", "Caught? Your friend can get you out." }, { "Сделай невинный вид, и маляр засомневается.", "Look innocent and the painter will doubt himself." },
            { "Угол обзора", "Field of view" }, { "Дистанция камеры", "Camera distance" }, { "Мышь", "Mouse speed" }, { "Общая громкость", "Master volume" }, { "Музыка", "Music" }, { "Звуки", "Sounds" },
            { "Тряска камеры", "Camera shake" }, { "Страшная поимка", "Scary catches" }, { "Полный экран", "Full screen" }, { "Вкл", "On" }, { "Выкл", "Off" },

            // ---- choosing players
            { "Дерите обои, пока маляр не доклеил. К звонку должно быть меньше 75%.", "Shred the wallpaper before he's done hanging it. Keep him under 75% at the bell." },
            { "Esc / B: назад", "Esc / B: back" }, { "{0}: готов!", "{0}: ready!" }, { "Нажми, чтобы войти", "Press to join" }, { "Ждёт второго кота", "Waiting for a second cat" },
            { "{0} драть     {4} брать, толкать, спасать\n{1} прыжок     {2} мяу     {3} невинный вид", "{0} shred     {4} grab, shove, rescue\n{1} jump     {2} meow     {3} look innocent" }, { "Здесь голо, иди дальше", "Bare here, move on" },
            { "Клавиатура и мышь: {0}     Геймпад: {1}\nСтрелки: {2}", "Keyboard and mouse: {0}     Gamepad: {1}\nArrow keys: {2}" },
            { "Второй кот, входи! Или {0}: начать одному", "Second cat, come in! Or {0}: start alone" }, { "{0} / {1}: поехали!", "{0} / {1}: let's go!" },
            { "     {0}: обучение", "     {0}: tutorial" }, { "<size=22>     Сначала минутка обучения</size>", "<size=22>     A minute of practice first</size>" },

            // ---- the shift
            { "сдача 75%", "done at 75%" }, { "он сдаёт работу!", "he's passing!" }, { "СМЕНА {0}", "SHIFT {0}" }, { "СМЕНА 1", "SHIFT 1" }, { "ОБУЧЕНИЕ {0}", "PRACTICE {0}" }, { "не спеши", "no rush" }, { "финал!", "last call!" },
            { "Стоп! {0}", "Stop! {0}" }, { "Три пакости", "Three pranks" }, { "Пакость: {0}", "Prank: {0}" }, { "ДЕРИ!", "SHRED!" }, { "ЗВОНОК!", "TIME'S UP!" },
            { "Без валика он не работает!", "No roller, no renovation!" }, { "{0} попался: он {1}", "{0} got caught: he {1}" }, { "{0} попался. Вытащи!", "{0} got caught. To the rescue!" }, { "Подстава!", "Framed!" },
            { "Темно. Он почти слепой!", "Lights out. He can barely see!" }, { "Свет починили", "The lights are back" },
            { "15 секунд! Ломайте всё!", "15 seconds! Wreck everything!" }, { "15 секунд! Не дайте починить!", "15 seconds! Don't let him fix it!" }, { "Он перешёл 75%!", "He's past 75%!" },

            // ---- one player's half
            { "{0} с", "{0} s" }, { "Попался: он {0}", "Caught: he {0}" }, { "Попался!", "Caught!" }, { "Он {0}. Ещё {1} с", "He {0}. {1} s to go" }, { "Взаперти: {0} с", "Locked up: {0} s" },
            { "Валик у тебя", "You have the roller" }, { "Он всё видел!", "He saw everything!" }, { "Я тут просто сижу", "I'm just sitting here" }, { "Лапы в краске", "Paint on your paws" }, { "Тыгыдык!", "Zoomies!" },
            { "Кинуть другу", "Throw to friend" }, { "Бросить", "Throw" }, { "Держи: вытащить друга", "Hold: free your friend" }, { "Стащить валик", "Steal the roller" }, { "Держи: драть", "Hold: shred" }, { "Невинный вид", "Look innocent" },

            // ---- things to use
            { "Выставить за дверь", "Show the door" }, { "Сбросить ведро", "Drop the bucket" }, { "Столкнуть", "Knock off" }, { "Опрокинуть", "Tip over" }, { "Распахнуть", "Fling open" },
            { "Хлопнуть дверью", "Slam the door" }, { "Вырубить свет", "Kill the lights" }, { "Разлить клей", "Spill the glue" }, { "Нырнуть", "Dive in" },

            // ---- what the painter is up to, and why he came
            { "Моет пол", "Mopping" }, { "Клеит обои", "Hanging wallpaper" }, { "Идёт работать", "Back to work" }, { "Прилип!", "Stuck!" }, { "Ведро на голове!", "Bucket head!" }, { "Шлёпнулся!", "Down he goes!" },
            { "Ищет, кто шумел", "Who's there?" }, { "Поверил!", "He bought it!" }, { "Гонится", "Chasing" }, { "Кидает тапок!", "Slipper!" }, { "Прыгнул!", "He dives!" }, { "Орёт на кота", "Yelling" }, { "Возится с котом", "Cat in hand" },
            { "Чинит свет", "Fixing lights" }, { "Любуется", "Admiring it" }, { "Выдохся", "Out of breath" }, { "Без валика!", "No roller!" },
            { "подставил друг", "was set on you by a friend" }, { "искал свой валик", "wanted his roller back" }, { "услышал когти", "heard claws" }, { "услышал возню", "heard scuffling" }, { "услышал грохот", "heard a crash" },
            { "увидел грязные лапы", "spotted dirty paws" }, { "увидел, как ты дерёшь", "saw you shredding" }, { "видел, что ты натворил", "saw what you did" },

            // ---- pranks
            { "Ведро маляру на голову", "Bucket on the painter's head" }, { "Приклеить маляра к полу", "Glue the painter to the floor" }, { "Прокатить маляра по краске", "Send him sliding on paint" }, { "Дверцей по носу", "Door to the nose" },
            { "Украсть валик", "Steal the roller" }, { "Обмануть честными глазами", "Fool him with innocent eyes" }, { "Удрать от погони дважды", "Outrun him twice" }, { "Проехать по вентиляции дважды", "Ride the vents twice" }, { "Испортить 25 м²", "Ruin 25 m²" },
            { "Вытащить друга из плена", "Spring your friend" }, { "Перекинуть валик другу", "Pass the roller to a friend" }, { "Подставить друга", "Frame your friend" }, { "Не попасться ни разу", "Never get caught" },

            // ---- mum, the fan, the ladder
            { "Потянуть провод", "Pull the cord" }, { "Позвонить его маме", "Call his mum" }, { "Это мама!", "That's Mum!" }, { "Да, мама…", "Yes, Mum…" }, { "Кушаю, мам…", "I'm eating, Mum…" }, { "Квартира хорошая, мам…", "The flat is lovely, Mum…" }, { "Я ВСЁ ВИДЕЛ!", "I SAW ALL OF THAT!" }, { "Говорит с мамой", "On the phone with Mum" }, { "Мама звонит! Громи!", "It's Mum! Go wild!" },
            { "Повернуть вентилятор", "Turn the fan" }, { "Включить вентилятор", "Switch the fan on" }, { "МОИ ЛИСТЫ!", "MY SHEETS!" }, { "М-м-мф!", "Mmmf!" }, { "Ловит листы", "Chasing his sheets" }, { "Листы! Громи!", "Paper! Go wild!" }, { "Пустить листы по ветру", "Blow his sheets away" },
            { "Держи: катить маляра", "Hold: roll the painter" }, { "Теперь бордюр!", "Now the border!" }, { "Э-Э-ЭЙ!", "WHO-O-OA!" }, { "Тормоз! Где тормоз?!", "The brake! Where's the brake?!" }, { "Кто это сделал?!", "Who did that?!" }, { "Лезет на лестницу", "Up the ladder" }, { "Едет!", "Rolling!" }, { "Поехали! Громи!", "Off he goes! Go wild!" }, { "Прокатить маляра на лестнице", "Take him for a ladder ride" },

            // ---- elastic, staring
            { "Привязать на резинку", "Tie it with elastic" }, { "Готово… ждём", "Done… now wait" }, { "КУДА?!", "HEY, COME BACK!" }, { "Улетел! Громи!", "It flew! Go wild!" }, { "Тянет валик", "Pulling the roller" }, { "Валик на резинке", "Roller on elastic" },
            { "Держи: столкнуть, глядя в глаза", "Hold: push it, eyes on him" }, { "Не-не…", "No-no…" }, { "Не-не-не!", "No-no-no!" }, { "НЕТ!!!", "NOOO!!!" }, { "Фу-ух…", "Phew…" }, { "Умоляет: не надо!", "Begging you not to" }, { "Столкнуть, глядя в глаза", "Drop it while staring at him" },

            // ---- revenge
            { "Мамины носочки!", "Mum's socks!" }, { "Подумай о своём поведении.", "Think about what you did." }, { "Царапай теперь!", "Scratch now, will you!" }, { "Я же заклеил!", "But I taped it shut!" }, { "Это ЧТО на полу?!", "WHAT is that on my floor?!" }, { "Следы! Громи!", "Paw prints! Go wild!" },
            { "Стянуть носки", "Pull the socks off" }, { "Ты в носках! Бегай, слетят", "You're in socks! Run them off" }, { "Держи: рви плёнку!", "Hold: claw the plastic!" }, { "Заклеивает дверь", "Taping the door" }, { "Надевает носки", "Socks on!" }, { "Оттирает следы", "Wiping paw prints" }, { "Провести маляра по следам", "Lead him along your prints" },

            // ---- the cats' house
            { "Рулон обоев", "Wallpaper roll" }, { "Газетная шапка", "Paper hat" }, { "Валик", "Roller" }, { "Ведро", "Bucket" }, { "Лампа", "Lamp" },
            { "Утащить рулон", "Drag off the roll" }, { "Стащить шапку", "Snatch the hat" }, { "Утащить валик", "Drag off the roller" }, { "Укатить ведро", "Shove the bucket" }, { "Утащить лампу", "Drag off the lamp" },
            { "Рулон у тебя", "You have the roll" }, { "Шапка у тебя", "You have the hat" }, { "Ведро у тебя", "You have the bucket" }, { "Лампа у тебя", "You have the lamp" },
            { "Рулон обоев. Теперь это стены!", "A wallpaper roll. Now it's walls!" }, { "Газетная шапка. Теперь это крыша!", "A paper hat. Now it's a roof!" }, { "Валик. Теперь это когтеточка!", "A roller. Now it's a scratching post!" }, { "Ведро. Теперь это лежанка!", "A bucket. Now it's a bed!" }, { "Лампа. Теперь тут светло!", "A lamp. Now it's cosy!" },
            { "Рулон на чердак: будут стены!", "Roll to the attic: we need walls!" }, { "Шапку на чердак: будет крыша!", "Hat to the attic: we need a roof!" }, { "Валик на чердак: будет когтеточка!", "Roller to the attic: we need a scratching post!" }, { "Ведро на чердак: будет лежанка!", "Bucket to the attic: we need a bed!" }, { "Лампу на чердак: будет свет!", "Lamp to the attic: we need light!" },
            { "Унести рулон на чердак", "Get the roll to the attic" }, { "Унести шапку на чердак", "Get the hat to the attic" }, { "Унести валик на чердак", "Get the roller to the attic" }, { "Укатить ведро на чердак", "Get the bucket to the attic" }, { "Унести лампу на чердак", "Get the lamp to the attic" },
            { "МОЙ РУЛОН!", "MY WALLPAPER!" }, { "МОЯ ШАПКА!", "MY HAT!" }, { "ГДЕ МОЁ ВЕДРО?!", "WHERE'S MY BUCKET?!" }, { "КТО ВЗЯЛ ЛАМПУ?!", "WHO TOOK MY LAMP?!" }, { "НАШЕ!", "OURS!" }, { "Наше!", "Ours!" }, { "Последний рулон!", "Last roll I've got!" },
            { "Хватай, пока он плачет!", "Grab it while he's crying!" }, { "Хватай сейчас!", "Grab it now!" }, { "Неси на чердак!", "Take it to the attic!" }, { "Уже на чердаке!", "Safe in the attic!" }, { "Маляр звонит инспектору!", "He's calling the inspector!" },
            { "Ушёл за рулоном", "Fetching a new roll" }, { "увидел, что ты тащишь", "saw what you were dragging" },
            { "Дом готов! Все пять вещей наши", "The house is ready! All five things are ours" }, { "Утащили сами: коготь на память!", "Stolen fair and square!" }, { "Маляр забыл её сам. В другой раз утащите!", "He left it behind. Steal the next one!" },
            { "{0}: пока у маляра.", "{0}: he still has it." }, { "В доме котов новая вещь ({0} из {1}).", "Something new in the cats' house ({0} of {1})." }, { "Историю с начала", "Restart the story" }, { "Точно? Нажми ещё раз", "Sure? Press again" },
            { "Дом готов! Поиграем ещё?\n<size=24><color=#F4EDDB>{0} — поехали!     {1} — сменить игроков</color></size>", "The house is ready! Keep playing?\n<size=24><color=#F4EDDB>{0}: let's go!     {1}: change players</color></size>" },
            { "Дальше: следующая смена\n<size=24><color=#F4EDDB>{0} — поехали!     {1} — сменить игроков</color></size>", "On to the next shift\n<size=24><color=#F4EDDB>{0}: let's go!     {1}: change players</color></size>" },
            { "Попробуем ещё раз?\n<size=24><color=#F4EDDB>{0} — поехали!     {1} — сменить игроков</color></size>", "One more try?\n<size=24><color=#F4EDDB>{0}: let's go!     {1}: change players</color></size>" },

            // ---- results
            { "Ремонт готов на", "Decorated" }, { "РЕМОНТ СОРВАН!", "RENOVATION RUINED!" }, { "МАЛЯР УСПЕЛ", "HE MADE IT" }, { "Готово {0}. {1}", "{0} done. {1}" },
            { "Инспектор в ярости, коты ни при чём.", "The inspector is furious. The cats know nothing." }, { "Инспектор доволен. Коты наказаны ужином без добавки.", "The inspector is pleased. No second dinner for the cats." },
            { "«Они просто сидели»", "“They were just sitting there”" }, { "«Образцовый ремонт»", "“Textbook renovation”" },
            { "Испорчено {0} м²     Попался {1}     Спас {2}     Подстроил {3}", "Ruined {0} m²     Caught {1}     Rescued {2}     Traps {3}" },
            { "Ещё смену?\n<size=24><color=#F4EDDB>{0} — ещё!     {1} — сменить игроков</color></size>", "Another shift?\n<size=24><color=#F4EDDB>{0}: go again!     {1}: change players</color></size>" },
            { "Служба спасения", "Emergency Services" }, { "Лучший друг (нет)", "Best Friend (Not)" }, { "Постоянный клиент стиралки", "Laundry Regular" }, { "Мастер подстав", "Trap Artist" }, { "Сама невинность", "Innocence Itself" },
            { "Неуловимый", "The Uncatchable" }, { "Похититель валиков", "Roller Burglar" }, { "Главный по обоям", "Head of Wallpaper" }, { "Чистые лапы", "Clean Paws" }, { "Группа поддержки", "Moral Support" },

            // ---- the coach and the lesson
            { "Так его!", "That's it!" }, { "Спас!", "Rescued!" }, { "Ушёл!", "Got away!" }, { "Валик твой!", "The roller is yours!" }, { "Вытащи друга!", "Free your friend!" }, { "Ныряй в вентиляцию!", "Into the vent!" }, { "Удирай! Спрячься за угол", "Run! Hide round a corner" },
            { "Он ищет! Держи: честные глаза", "He's looking! Hold: innocent eyes" }, { "Подкрадись и стащи валик", "Sneak up, steal the roller" }, { "Держи: дери обои", "Hold: shred the wallpaper" },
            { "Беги к обоям", "Run to the wallpaper" }, { "Не дай ремонту дойти до 75%", "Don't let him reach 75%" }, { "Он видел! Удирай за угол", "He saw you! Get round a corner" }, { "Замри. Ты ни при чём", "Freeze. You did nothing" }, { "Он идёт! Держи: честные глаза", "He's coming! Hold: innocent eyes" },
            { "Идёт прямо в клей…", "Walking right into the glue…" }, { "Мяукни: заманишь его в клей", "Meow: lure him into the glue" }, { "Разлей клей", "Spill the glue" }, { "Клей сейчас нальётся", "The glue is refilling" },
            { "Держи: вытащи друга", "Hold: free your friend" }, { "Попался! Друг тебя вытащит", "Caught! Your friend will free you" }, { "Стащи валик у маляра", "Steal his roller" }, { "Дождись, пока он красит", "Wait until he's working" },
            { "Позвони в дверь: он уйдёт", "Ring the bell: he'll walk off" }, { "Подсунь ему розовую краску", "Slip him the pink paint" }, { "Друг отвлечёт его. Жди у обоев", "Your friend will lure him. Wait by the wall" }, { "Он уходит! Скорее к обоям", "He's leaving! Get to the wall" }, { "Когти сильнее! Дери!", "Stronger claws! Shred!" },
            { "Из его вещей будет ваш дом", "Build your house from his things" }, { "Отвлеки его и укради", "Lure him away, then steal" }, { "Осталось мало! Не дай доделать!", "Almost over! Don't let him finish!" }, { "Это он уже знает. Придумай другое!", "He knows that one. Try another!" }, { "Ляг на его обои: растает", "Lie on his wallpaper: he'll melt" }, { "     {0}: с подсказками", "     {0}: with hints" },
            { "Его вещи неси на чердак!", "Take his things to the attic!" }, { "Всё умеешь. Теперь всерьёз!", "You know it all. Now for real!" }, { "Есть!", "Got it!" }, { "Отлично!", "Nice!" }, { "Ждём друга", "Waiting for your friend" },

            // ---- shouts over the world
            { "СВОБОДА!", "FREEDOM!" }, { "ШЛЁП!", "SPLAT!" }, { "УШЁЛ!", "GOT AWAY!" }, { "ВЫРВАЛСЯ!", "BROKE FREE!" }, { "МОЁ!", "MINE!" }, { "ТЬФУ!", "PTOOEY!" }, { "ПЕРЕХВАТ!", "INTERCEPTED!" }, { "БАХ!", "SLAM!" }, { "ТЕМНОТА!", "LIGHTS OUT!" },
            { "ДЗЫНЬ!", "CRASH!" }, { "ДЗЫНЬ! ×{0}", "CRASH! ×{0}" }, { "Упс…", "Oops…" }, { "ПОЛУ КОНЕЦ!", "FLOOR: GONE!" }, { "ОБОЯМ КОНЕЦ!", "WALLPAPER: GONE!" }, { "ПОЛОСА!", "WHOLE SHEET!" }, { "ПОЛОСА ×{0}!", "SHEETS ×{0}!" }, { "ЭТО НЕ Я!", "IT WASN'T ME!" },

            // ---- stage 1: the angry painter
            { "Клей! Громи!", "Glue! Go wild!" }, { "Скользко! Громи!", "Slippery! Go wild!" }, { "Ведро! Громи!", "Bucket! Go wild!" }, { "Бдыщ! Громи!", "Bonk! Go wild!" }, { "Растаял! Громи!", "He melted! Go wild!" }, { "Звонок! Громи!", "Ding-dong! Go wild!" }, { "Розовый! Громи!", "Pink! Go wild!" }, { "Он сорвался! Громи!", "He snapped! Go wild!" },
            { "Кыш… ну ладно.", "Shoo… oh, fine." }, { "Эй, я же на работе!", "Hey, I'm on the clock!" }, { "Кто там?", "Who is it?" }, { "Больше не открою!", "Not falling for it!" }, { "РОЗОВЫЙ?!", "PINK?!" }, { "Вы одни меня понимаете", "Only you understand me" }, { "Я спокоен", "I am calm" }, { "Знаю я этот фокус!", "I know this trick!" },
            { "Гладит кота", "Petting a cat" }, { "Открывает дверь", "Getting the door" }, { "Красит… розовым", "Painting… pink" }, { "Оттирает розовое", "Scrubbing off pink" }, { "Сорвался!", "Snapped!" },
            { "Позвонить в дверь", "Ring the bell" }, { "Подсунуть розовую", "Slip him the pink" }, { "Растопить маляра", "Melt the painter's heart" }, { "Позвонить и спрятаться", "Ring the bell and hide" }, { "Подсунуть розовую краску", "Slip him pink paint" },

            // ---- stage 5: the story
            { "Рви плёнку когтями!", "Shred the film!" },
            { "Держи: пропустить", "Hold to skip" }, { "Два дня, и готово!", "Two days, tops!" }, { "Пф-ф!", "Pfft!" }, { "О! Подстилка.", "Ooh! Drop cloth." }, { "Мой рулон.", "My wallpaper." }, { "Моя шапка.", "My hat." }, { "Это… я?", "Is that… me?" }, { "Коты… прилагаются.", "Cats… included." },
            { "Продолжение следует", "To be continued" }, { "Бригада № 8", "Crew No. 8" }, { "Ещё раз", "Play again" }, { "Посмотреть сцены", "Watch scenes" }, { "В меню", "Main menu" }, { "Украли сами: {0} из 5", "Stolen by paw: {0} of 5" }, { "Пакостей за последнюю смену: {0}", "Pranks in the last shift: {0}" },
            { "Ровненько!", "Smooth as butter." }, { "Красота. И тишина.", "Lovely. And quiet." }, { "Тут был угол. Целый угол!", "There was a corner here. A whole corner!" }, { "Показалось. Точно показалось.", "I imagined that. Definitely." }, { "Я вас ВИЖУ!", "I can SEE you!" }, { "Это был последний рулон!", "That was my LAST roll!" },
            { "Мама говорила: иди в пекари.", "Mom said: be a baker." }, { "Стена, скажи хоть ты…", "Wall, back me up here…" }, { "Погоди. Коты?", "Wait. Cats?" }, { "Два кота. Всего два.", "Two cats. It's only two cats." }, { "Скотч! Гениально!", "Tape! Genius!" }, { "Да, мама. Квартира хорошая. На колёсах.", "Yes, Mom. Nice place. It has wheels." }, { "Одна стена. Всего одна!", "One wall. Just one!" },

            // ---- the painter
            { "КТО ВЫКЛЮЧИЛ СВЕТ?!", "WHO TURNED OFF THE LIGHTS?!" }, { "Ля-ля-ля…", "La-la-la…" }, { "ТЫ!", "YOU!" }, { "Хм… милашка.", "Hm… what a cutie." }, { "Ну погоди…", "Just you wait…" }, { "Далеко не уйдёшь…", "You won't get far…" }, { "ТАПОК!", "SLIPPER!" },
            { "И-И-ЭХ!", "HEAVE-HO!" }, { "ПЛЮХ!", "FLOP!" }, { "МОИ ОБОИ!", "MY WALLPAPER!" }, { "НУ ВСЁ, ХВОСТАТЫЕ!", "THAT'S IT, FURBALLS!" }, { "ПШ-Ш-Ш!", "PSSSHT!" }, { "Брысь!", "Shoo!" },
            { "СТИРКА!", "LAUNDRY DAY!" }, { "ОСТЫНЬ!", "CHILL OUT!" }, { "ТАЙМ-АУТ!", "TIME-OUT!" }, { "ЗА ДВЕРЬ!", "OUT YOU GO!" }, { "В КОРЗИНУ!", "BASKET CASE!" }, { "МОЙ ВАЛИК!", "MY ROLLER!" }, { "Вот ты где!", "There you are!" },
            { "ПРИЛИП!", "STUCK!" }, { "ВЖУХ!", "WHOOSH!" }, { "БДЫЩ!", "BONK!" }, { "КТО ЗДЕСЬ?!", "WHO'S THERE?!" },
            { "МОИ ОБО-О-ОИ!!!", "MY WALLPAPE-E-ER!!!" }, { "ПОПАЛСЯ, ШЕРСТЯНОЙ!", "GOTCHA, FURBALL!" }, { "КТО?! ЭТО?! СДЕЛАЛ?!", "WHO?! DID?! THIS?!" }, { "ЭТО ФИАСКО, КОТАН!!!", "EMOTIONAL DAMAGE!!!" }, { "Я ТОЛЬКО ПОКЛЕИЛ!!!", "I JUST HUNG THAT!!!" },
            { "БЕЗ УЖИНА!!!", "NO DINNER!!!" }, { "МИНУС 1000 АУРЫ!!!", "MINUS 1000 AURA!!!" }, { "ТЫ НЕ СИГМА! ТЫ КОТ!", "NOT A SIGMA! JUST A CAT!" }, { "ШЕСТЬ-СЕ-Е-ЕМЬ!!!", "SIX SE-E-EVEN!!!" },
            { "мяу?", "meow?" }, { "это не я", "wasn't me" }, { "оно само", "it did that itself" }, { "я тут сплю", "I was asleep" }, { "мур?..", "purr?.." }, { "я мебель", "I'm furniture" },

            // ---- stage 8: the small ways to drive him mad
            { "Ага, щас.", "Yeah, right." }, { "ДУЭТ!", "DUET!" }, { "Их ДВОЕ!", "There's TWO of them!" }, { "Хватит плясать!", "Stop dancing!" },
            { "Прыгай, пока не снял!", "Jump before he grabs you!" }, { "Рули! Прыжок: слезть", "Steer him! Jump to get off" }, { "Он смотрит? Замри! Вылезти", "Is he looking? Freeze! Get out" }, { "Отбить тапок!", "Bat it back!" },
            { "Огрызнуться!", "Talk back!" }, { "Злорадно сплясать", "Dance on his misery" }, { "Одну царапину. Одну!", "One scratch. Just one!" }, { "Развязать шнурки", "Untie his laces" },
            { "Хе-хе.", "Heh heh." }, { "Под ноги!", "Under his feet!" }, { "Хвостом под нос", "Tail under his nose" }, { "Лапу в его чай", "Paw in his tea" },
            { "Буль.", "Plip." }, { "Поставить кошачий ремикс", "Play the cat remix" }, { "Залезть в коробку", "Get in the box" }, { "Я коробка.", "I am a box." },
            { "КОРОБКА?!", "THE BOX?!" }, { "ПОДАЧА!", "RETURN TO SENDER!" }, { "ВПЕРЁД!", "GIDDY UP!" }, { "ВСЁ!!! ХВАТИТ!!!", "THAT'S IT!!! ENOUGH!!!" },
            { "Что ты сказал?!", "What did you say?!" }, { "Не перебивай!", "Don't interrupt me!" }, { "Я ТУТ ГЛАВНЫЙ!", "I'M IN CHARGE HERE!" }, { "А ну повтори!", "Say that again!" },
            { "Я тебе не «мяу»!", "Don't you “meow” me!" }, { "Это МОЯ стена!", "This is MY wall!" }, { "Ты мне ещё поговори!", "Oh, you've got opinions?!" }, { "Тридцать лет стажа!", "Thirty years on the job!" },
            { "Кто из нас маляр?!", "Which one of us is the painter?!" }, { "То-то же.", "That's what I thought." }, { "Вот и поговорили.", "Good talk." }, { "Оп! Оп-оп-оп!", "Whoop! Whoop-whoop!" },
            { "Куда под ноги?!", "Watch my feet!" }, { "Ай! Ой! Уй!", "Ack! Eek! Ook!" }, { "ОДНА.", "ONE." }, { "ЦАРАПИНА.", "SCRATCH." },
            { "ШНУ-У-У!..", "MY LAAAA!.." }, { "…шнурки.", "…laces." }, { "МОЙ ЖЕ ТАПОК!", "MY OWN SLIPPER!" }, { "Чайку бы…", "Tea time…" },
            { "Перерыв. Чай.", "Break. Tea." }, { "Заслужил.", "I've earned this." }, { "ШЕРСТЬ?!", "IS THAT FUR?!" }, { "ТАМ БЫЛА ЛАПА?!", "WAS THERE A PAW IN IT?!" },
            { "А… а…", "Ah… ah…" }, { "А-А-А…", "AH-AH-AH…" }, { "АПЧХИ!!!", "ACHOO!!!" }, { "Что за мяуканье?!", "What is this meowing?!" },
            { "ОПЯТЬ?!", "AGAIN?!" }, { "НУ ВСЁ. БАТАРЕЙКИ!", "RIGHT. THE BATTERIES!" }, { "Тишина. Наконец-то.", "Silence. At last." }, { "Она же там стояла?", "Wasn't it over there?" },
            { "…да нет. Показалось.", "…nah. Seeing things." }, { "ТАК.", "RIGHT." }, { "А-ГА!!!", "A-HA!!!" }, { "Кто там ЛОПАЕТ?!", "Who's POPPING in there?!" },
            { "Прекратить хлопки!", "Stop that popping!" }, { "…ещё один.", "…one more." }, { "Что я делаю со своей жизнью?!", "What am I doing with my life?!" }, { "ТРИДЦАТЬ ЛЕТ СТАЖА!", "THIRTY YEARS ON THE JOB!" },
            { "Шапка потяжелела…", "This hat got heavy…" }, { "Кто выключил свет?!", "Who turned off the lights?!" }, { "УЕХАЛ!", "THANKS FOR THE RIDE!" }, { "Кто здесь был?!", "Who was that?!" },
            { "Это не шапка… это КОТ!", "That's no hat… that's a CAT!" }, { "СЛЕЗЬ!!!", "GET OFF!!!" }, { "БУМ!", "BONK!" }, { "БУМ-БУМ!", "BONK-BONK!" },
            { "ДА ЧТО ЖЕ ЭТО!", "OH, COME ON!" }, { "Фото для начальства!", "One for the boss!" }, { "Красота!", "Beautiful!" }, { "Ну… хорошо вышел.", "Well… you do look good." },
            { "ОПЯТЬ ТЫ?!", "YOU AGAIN?!" }, { "Это же ОТЧЁТ!", "This is a REPORT!" }, { "3…", "3…" }, { "2…", "2…" },
            { "1…", "1…" }, { "Отчёт. Стена.", "Report. A wall." }, { "Работник месяца", "Employee of the month" }, { "Звезда ремонта", "Star of the renovation" },
            { "Кто пустил кота?!", "Who let the cat in?!" }, { "На память", "To remember" }, { "Ещё одно", "Another one" }, { "И ещё", "And one more" },
            { "Последнее слово!", "The last word!" }, { "Под ногами!", "Underfoot!" }, { "Одна царапина!", "One scratch!" }, { "Шнурки!", "Shoelaces!" },
            { "Возврат тапка!", "Slipper returned!" }, { "Злорадный танец!", "Victory dance!" }, { "Чай с лапой!", "Paw tea!" }, { "Апчхи!", "Achoo!" },
            { "Кошачий ремикс!", "Cat remix!" }, { "Просто коробка!", "Just a box!" }, { "Ещё один пузырь!", "One more bubble!" }, { "Рататуй!", "Cat driver!" },
            { "Испорченный отчёт!", "Photobomb!" }, { "Это его нервы. Дразни по-разному и порви все!", "These are his nerves. Tease him in different ways and snap them all!" }, { "Нервы лопнули! Громи!", "He snapped! Shred!" }, { "Спорит с котом", "Arguing with a cat" },
            { "Нет слов", "Speechless" }, { "Танцует через кота", "Dancing over a cat" }, { "Видит царапину", "Sees the scratch" }, { "Получил тапком", "Slippered" },
            { "Пьёт чай", "Having tea" }, { "Чай с шерстью!", "Fur in the tea!" }, { "Идёт к радио", "Off to the radio" }, { "Подозревает коробку", "Suspects the box" },
            { "Лопает пузырьки", "Popping bubbles" }, { "Идёт на хлопки", "Heard popping" }, { "Им рулит кот", "A cat is driving" }, { "Фотографирует", "Taking a photo" },
            { "Порвать маляру нервы", "Snap the painter's nerves" }, { "Отбить тапок в лоб", "Bat a slipper back at him" }, { "Уронить на шнурках", "Trip him on his laces" }, { "Порулить маляром", "Drive the painter" },
            { "Влезть в фотоотчёт", "Photobomb his report" },
        };
    }
}
