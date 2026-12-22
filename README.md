# CleanWin

**CleanWin** — лёгкое десктопное приложение для Windows 10/11 (.NET 9 WPF, без сторонних NuGet-зависимостей), которое отключает встроенную рекламу, телеметрию, скрытые фоновые службы, лишние задачи планировщика и рекламные/трекинговые домены, а также помогает находить и контролировать фоновые программы и автозапуск.

## Скачать готовый `.exe`

- **[Скачать CleanWin.exe (последний релиз)](https://github.com/TNeshM/CleanWin/releases/latest/download/CleanWin.exe)** — автономная версия, ничего устанавливать не нужно: просто скачайте и запустите.
- **[Все релизы и лёгкая версия (~350 КБ)](https://github.com/TNeshM/CleanWin/releases/latest)**

## Основные возможности

- **38 твиков в 6 категориях** с пресетами (**Безопасный**, **Оптимальный**, **Максимум**), поиском и раскрываемыми техническими деталями:
  - *Реклама и подсказки* (8): рекламный ID, рекомендации в «Пуске», экран блокировки Spotlight, баннеры OneDrive в Проводнике, советы в «Параметрах», экраны после обновлений, Bing / Search Highlights, виджеты MSN.
  - *Телеметрия и приватность* (8): `AllowTelemetry`, персонализация, журнал активности, сбор ввода с клавиатуры, отслеживание запусков, опросы SIUF, WER, `CloudContent`.
  - *Фоновые службы* (8): `DiagTrack`, `dmwappushservice`, `WerSvc`, `MapsBroker`, `RetailDemo`, `RemoteRegistry`, опционально `SysMain` и `WSearch`.
  - *Задачи планировщика* (4): CEIP (`Consolidator`, `UsbCeip`), `Application Experience`, диагностика и отзывы, карты.
  - *Приложения, браузеры и ИИ* (7): Windows Copilot, Windows Recall, Microsoft Edge, политики приватности Google Chrome и Mozilla Firefox, фоновые UWP-приложения, Xbox Game DVR.
  - *Блокировка доменов `hosts`* (3): телеметрия Microsoft/MSN (без поломки Windows Update, Store и входа), рекламные сети и трекеры (с обновлением онлайн-списка StevenBlack), телеметрия стороннего ПО.
- **Аудит приватности («Что собирает Windows»)** — общий процент защиты по 8 каналам сбора данных + профиль **«Анти-откат после обновлений Windows»** для возврата сброшенных настроек в один клик.
- **Автозагрузка и скрытые задачи** — сканирует `HKCU\Run`, `HKLM\Run`, `WOW6432Node\Run`, папки «Автозагрузка» и сторонние задачи планировщика; обратимое отключение через нативный механизм `StartupApproved`.
- **Фоновые процессы и сеть** — группирует процессы по `.exe`, показывает общее потребление ОЗУ скрытыми программами, внешние TCP-соединения с обратным DNS-разрешением, проверку цифровой подписи (`WinVerifyTrust`), локальный расчёт SHA-256 для проверки на VirusTotal (без загрузки файла), белый список «Свои программы», завершение процессов и блокировку выхода в сеть через Windows Firewall.
- **Блокировки Firewall** — отдельный менеджер всех правил `CleanWin Block:` с возможностью заблокировать любой `.exe` с диска или разблокировать в один клик.
- **Удаление лишних UWP-приложений** — безопасный каталог (Microsoft Store, Калькулятор, Фотографии и системные компоненты защищены от удаления).
- **Резервные копии и откат** — автоматический JSON-снимок в `%LOCALAPPDATA%\CleanWin\backups\` перед каждым изменением + создание точки восстановления Windows.
- **Страж автозагрузки в трее и автозапуск (`--tray`)** — опциональный мониторинг новых записей автозапуска с уведомлениями.

## Приватность и безопасность

- **100% открытый исходный код** и ноль внешних NuGet-зависимостей (используются только стандартные библиотеки .NET 9 и Win32 API).
- Проверка цифровых подписей (`WinVerifyTrust`) выполняется локально и офлайн; для VirusTotal передаётся только SHA-256 хэш файла при открытии ссылки в браузере.
- **Окно Windows SmartScreen:** так как релизный `.exe` не подписан платным EV-сертификатом, Windows SmartScreen может показать предупреждение при первом запуске. Вы всегда можете проверить исходный код или собрать `.exe` самостоятельно командой ниже.

## Сборка и тестирование

Требуется [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0):

```powershell
# Сборка решения
dotnet build CleanWin.sln -c Release

# Автотесты (не изменяют реальные настройки Windows)
dotnet run --project tools\CleanWin.SelfTest\CleanWin.SelfTest.csproj -c Release --no-build

# Портативный .exe (~350 КБ, нужен .NET 9 Desktop Runtime)
dotnet publish src\CleanWin\CleanWin.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist\CleanWin-portable

# Полностью автономный .exe (работает на чистой Windows без установленного .NET)
dotnet publish src\CleanWin\CleanWin.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist\CleanWin-standalone
```

## Лицензия

[MIT](LICENSE)
