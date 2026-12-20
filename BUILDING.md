# Збірка Demo та Full

У Unity доступні команди `Build > Build Demo` та `Build > Build Full`.

## Як зібрати гру

1. Дочекайтеся імпорту скриптів у Unity та вийдіть із Play Mode.
2. У `File > Build Profiles` виберіть свій профіль для Windows, macOS або Linux та натисніть `Switch Profile`, щоб зробити його активним. Дочекайтеся імпорту/компіляції. Самого виділення профілю у списку недостатньо. Стандартні профілі платформ також підтримуються.
3. Перевірте список увімкнених сцен і параметри активного профілю. Якщо ввімкнено Override Global Scene List, використовуються сцени профілю; інакше — глобальний список. Development Build, Script Debugging та інші параметри збірки читає Unity із профілю.
4. Якщо потрібна нова локалізація, виконайте `Update Localization` у контекстному меню LocalizationConfig, дочекайтеся повідомлень про успіх обох завантажень і збережіть asset. Нові команди збирають уже збережену локалізацію та пропускають старе асинхронне оновлення в PreBuildManager.
5. Виберіть `Build > Build Demo` або `Build > Build Full`. Збережіть сцени, якщо Unity запропонує. Після перекомпіляції процес продовжиться автоматично.
6. Після успішної збірки відкриється папка результату. У разі помилки дивіться Console: збірка Player не починається, якщо Addressables завершилися помилкою.

## Що перемикається

| Налаштування | Demo | Full |
| --- | --- | --- |
| `GAME_DEMO` | Додається | Видаляється |
| `MainStory / Include in Build` | Вимкнено під час збірки | Увімкнено під час збірки |
| `Prologue`, `Default Local Group` | Увімкнено під час збірки | Увімкнено під час збірки |
| Папка результату | `Builds/Demo/<платформа>/` | `Builds/Full/<платформа>/` |

Для власного профілю до папки результату додається `<назва-профілю>-<8-символів-GUID>/`, щоб різні профілі не перезаписували збірки один одного.

Для власного профілю `GAME_DEMO` додається/видаляється в його Scripting Defines. Цей символ також прибирається з ефективних Player Settings, якщо був там, оскільки defines профілю додаються до них і не можуть скасувати глобальний символ. Якщо профіль успадковує глобальні Player Settings, це прибирає GAME_DEMO саме з глобальних налаштувань. Інші символи не змінюються. Для стандартного профілю платформи GAME_DEMO перемикається безпосередньо в Player Settings, як раніше.

`GAME_FINAL` та інші scripting defines зберігаються. Якщо потрібна релізна поведінка існуючих скриптів (зокрема видалення об'єктів FinalExclude та вибір релізних ключів аналітики), заздалегідь додайте `GAME_FINAL` у Scripting Defines свого профілю або його Player Settings. Full означає повний контент, а не автоматичне ввімкнення `GAME_FINAL`.

Власний профіль збирається через `BuildPlayerWithProfileOptions`; його параметри не замінюються фіксованими налаштуваннями команди. Для стандартного профілю платформи зберігається `BuildOptions.None`. Назва виконуваного файла — ReflectionOfAmberDemo або ReflectionOfAmber із розширенням платформи.

Наприклад, активуйте свій профіль Windows Demo та натисніть `Build > Build Demo`. Для повної версії активуйте Windows Full і натисніть `Build > Build Full`. Назви профілів довільні: варіант визначає команда, а не назва. Звичайна кнопка Build у вікні Build Profiles не запускає цю автоматизацію Addressables; використовуйте команди меню Build.

## Після збірки

- Вибраний `GAME_DEMO` залишається активним/неактивним відповідно до останньої команди. Це також впливає на наступний Play Mode.
- Власний профіль залишається активним, а зміна його defines зберігається в asset. Якщо під час очікування змінити активний профіль чи платформу, запит збірки скасовується.
- Початкові прапорці включення груп, Addressables build script та налаштування автоматичної збірки Addressables відновлюються навіть після помилки.
- Згенерований контент Addressables відповідає останній збірці. Для іншого варіанта знову запускайте відповідну команду — не копіюйте старий контент вручну.
- Повторна збірка того самого варіанта використовує ту саму папку. Для архіву скопіюйте попередній результат перед запуском.
- `Build > Cancel Pending Build` скасовує очікування перекомпіляції, але не зупиняє вже запущену збірку та не повертає defines. Очікування не зберігається після закриття Unity.
- Активний Addressables Profile зберігається. Якщо використовуєте віддалений контент, його завантаження на сервер і окремі адреси для Demo/Full потрібно налаштувати додатково.

## Перевірка змін

Editor-скрипти перевірені компілятором із Unity 6000.0.45f1 та локальними збірками проєкту, окремо з GAME_DEMO і без нього. Повні збірки Player та перевірка їх запуску потребують виконання в Unity.

## Локальний SteamPipe

Запускайте з кореня проєкту у Windows. На цьому ПК SteamCMD встановлено локально. На іншому ПК розпакуйте [SteamCMD від Valve](https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip) у `SteamPipe/local/steamcmd/` і запустіть `steamcmd.exe +quit` для оновлення. Перший запуск скрипта створить `SteamPipe/local/settings.json` з шаблону. Уся папка `local` виключена з Git, включно із сесією SteamCMD, VDF та кешем.

1. Зберіть гру через меню Build з активним профілем зі `STEAM_GAME`. Для Full використовуються `win_final` і `mac_final`, для Demo — `win_demo_final` і `mac_demo_final`. Для інших профілів змініть шлях Build у локальному JSON або передайте `-Build "шлях до папки білду"` для однієї платформи. Для macOS вкажіть папку, що містить .app. Перевірте підпис і запуск на Mac.
2. Для Full (3562420) уже налаштовано Windows (3562421) та MacOS (3562422). Для Demo (3580180) заповніть відповідний DepotId з Demo → Steamworks Settings → SteamPipe → Depots. Username можна залишити порожнім. Пароль та Steam Guard вводьте лише в SteamCMD.
3. Запустіть Check і перегляньте вміст папки. Для Windows до депо потрапляють усі файли та папки білду, крім службових папок Unity на будь-якій глибині з BackUpThisFolder, DontShip, DoNotShip або BurstDebugInformation у назві, PDB і steam_appid.txt. Для MacOS береться лише пакет гри. Скрипт блокує Preview та Upload для шляхів з not_steam, але не перевіряє defines усередині білду.

```powershell
.\SteamPipe\run.cmd Full Check -Platform Windows
.\SteamPipe\run.cmd Full Preview -Platform Windows
.\SteamPipe\run.cmd Full Upload -Platform Windows
```

Check працює офлайн і є режимом за замовчуванням. Preview запускає SteamCMD без завантаження контенту. Перегляньте результат у `SteamPipe/local/output/<AppID>/`. Upload відправляє білд у Steamworks без автоматичного призначення гілки. Перевірте Build ID на сторінці [Full](https://partner.steamgames.com/apps/builds/3562420) або [Demo](https://partner.steamgames.com/apps/builds/3580180) та виберіть потрібну гілку вручну.

Для macOS замініть Windows на MacOS. Для обох депо в одному білді використайте Both після збірки обох платформ. Для демоверсії замініть Full на Demo.

### Windows Full із Builds/Win

Для готових папок `final/Reflections in Amber` і `profile/Reflections in Amber` доступні скорочення. Обидва використовують депо 3562421. В описі Steam-білду буде final або profile. Гілку обирайте окремо в Steamworks.

```powershell
.\SteamPipe\run.cmd FullFinal Upload
.\SteamPipe\run.cmd FullProfile Upload
```

Еквівалент FullFinal з прямим шляхом (також підтримується абсолютний шлях у лапках) —

```powershell
.\SteamPipe\run.cmd "Builds\Win\final\Reflections in Amber" Upload -Platform Windows
```

Для перевірки замініть Upload на Check або Preview. Обидві редакції мають файл `Reflections in Amber.exe`, тому при передачі шляху першим аргументом скрипт визначає Full за назвою папки `Reflections in Amber`, а Demo за `Reflections in Amber Demo`. Для інших назв вказуйте варіант явно через `Full Check -Build "шлях"` або `Demo Check -Build "шлях"`.
