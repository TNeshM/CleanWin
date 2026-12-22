using System.Collections.Generic;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.Core;

public static class TweakCatalog
{
    public static IReadOnlyList<TweakDefinition> GetAll() =>
    [
        // ==================== 1. РЕКЛАМА И ПОДСКАЗКИ (8) ====================
        new()
        {
            Id = "ads.advertising_id",
            Title = "Рекламный идентификатор Windows",
            Description = "Отключает персональный рекламный ID, который приложения используют для таргетированной рекламы.",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.start_menu",
            Title = "Реклама и рекомендации в меню «Пуск»",
            Description = "Убирает рекламные плитки, предложения приложений и промо-рекомендации из меню «Пуск».",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353698Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.lockscreen_spotlight",
            Title = "Реклама и факты на экране блокировки",
            Description = "Отключает рекламные советы, викторины и промо-карточки Windows Spotlight на экране блокировки.",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.explorer_sync",
            Title = "Реклама OneDrive и баннеры в Проводнике",
            Description = "Убирает встроенные рекламные уведомления поставщиков синхронизации (OneDrive/Microsoft 365) в окне Проводника.",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.settings_suggestions",
            Title = "Рекомендации и советы в «Параметрах»",
            Description = "Отключает отображение предлагаемого контента и промо-баннеров внутри приложения «Параметры».",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.welcome_experience",
            Title = "Назойливые экраны настройки после обновлений",
            Description = "Отключает полноэкранные предложения донастроить OneDrive, Edge и подписки после обновлений Windows.",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-310093Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement", "ScoobeSystemSettingEnabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "ads.search_bing_highlights",
            Title = "Веб-поиск Bing и «Главное в поиске»",
            Description = "Отключает отправку поисковых запросов из панели задач в Bing и скрывает рекламные подборки Search Highlights.",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", RegValueKind.DWord, 1, null),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "EnableDynamicContentInWSB", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Search", "DisableWebSearch", RegValueKind.DWord, 1, null)
            ]
        },
        new()
        {
            Id = "ads.widgets_msn",
            Title = "Виджеты и новости MSN на панели задач",
            Description = "Отключает панель виджетов Windows 11 и новостную ленту MSN («Новости и интересы»).",
            Category = TweakCategory.Ads,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", RegValueKind.DWord, 0, null),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", RegValueKind.DWord, 0, 1)
            ]
        },

        // ==================== 2. ТЕЛЕМЕТРИЯ И ПРИВАТНОСТЬ (8) ====================
        new()
        {
            Id = "telemetry.allow_telemetry",
            Title = "Сбор диагностических данных (AllowTelemetry)",
            Description = "Ограничивает отправку диагностической телеметрии Microsoft до минимально возможного уровня через групповые политики.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection", "AllowTelemetry", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", RegValueKind.DWord, 1, null)
            ]
        },
        new()
        {
            Id = "telemetry.tailored_experiences",
            Title = "Персонализированные возможности на основе данных",
            Description = "Запрещает Microsoft использовать ваши диагностические данные для подбора советов и рекламы.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "telemetry.activity_history",
            Title = "Журнал действий и синхронизация активности",
            Description = "Отключает запись истории открытых файлов/приложений и её отправку в облако Microsoft.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", RegValueKind.DWord, 0, null)
            ]
        },
        new()
        {
            Id = "telemetry.typing_inking",
            Title = "Сбор данных рукописного ввода и клавиатуры",
            Description = "Отключает обучение персонализации ввода и отправку статистики набора текста.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", RegValueKind.DWord, 1, 0),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", RegValueKind.DWord, 1, 0),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Personalization\Settings", "AcceptedPrivacyPolicy", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "telemetry.app_launch_tracking",
            Title = "Отслеживание запусков приложений",
            Description = "Запрещает Windows собирать статистику частоты запуска программ для «Пуска» и рекомендаций.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "telemetry.feedback_siuf",
            Title = "Опросы и запросы отзывов Windows (SIUF)",
            Description = "Отключает всплывающие окна «Оцените работу Windows» с предложением отправить отзыв.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = false,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", RegValueKind.DWord, 0, null),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Siuf\Rules", "PeriodInDays", RegValueKind.DWord, 0, null)
            ]
        },
        new()
        {
            Id = "telemetry.wer_disable",
            Title = "Отчёты об ошибках Windows (WER)",
            Description = "Отключает автоматическую отправку дампов сбоев и отчётов об ошибках программ на серверы Microsoft.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", RegValueKind.DWord, 1, null)
            ]
        },
        new()
        {
            Id = "telemetry.cloud_consumer_features",
            Title = "Облачные потребительские функции (Cloud Content)",
            Description = "Запрещает Windows автоматически доустанавливать промо-приложения из Microsoft Store и подгружать рекламный контент.",
            Category = TweakCategory.Telemetry,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableSoftLanding", RegValueKind.DWord, 1, null)
            ]
        },

        // ==================== 3. ФОНОВЫЕ СЛУЖБЫ (8) ====================
        new()
        {
            Id = "svc.diagtrack",
            Title = "Служба телеметрии DiagTrack",
            Description = "Главная скрытая служба сбора и отправки телеметрии («Функциональные возможности для подключённых пользователей и телеметрия»).",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("DiagTrack", 4, true)]
        },
        new()
        {
            Id = "svc.dmwappush",
            Title = "Служба маршрутизации WAP-сообщений (dmwappushservice)",
            Description = "Скрытая служба телеметрии и push-уведомлений управления устройством.",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("dmwappushservice", 4, true)]
        },
        new()
        {
            Id = "svc.wersvc",
            Title = "Служба регистрации ошибок Windows (WerSvc)",
            Description = "Фоновая служба формирования и отправки отчётов о сбоях.",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("WerSvc", 4, true)]
        },
        new()
        {
            Id = "svc.mapsbroker",
            Title = "Диспетчер загруженных карт (MapsBroker)",
            Description = "Фоновая служба обновления офлайн-карт Windows (не нужна, если вы не пользуетесь приложением «Карты»).",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("MapsBroker", 4, true)]
        },
        new()
        {
            Id = "svc.retaildemo",
            Title = "Служба демонстрации магазина (RetailDemo)",
            Description = "Фоновая служба для витринных ПК в магазинах, на обычном компьютере не нужна.",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("RetailDemo", 4, true)]
        },
        new()
        {
            Id = "svc.remoteregistry",
            Title = "Удалённый реестр (RemoteRegistry)",
            Description = "Отключает возможность удалённого подключения к реестру по сети (повышает безопасность).",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            ServiceActions = [new("RemoteRegistry", 4, true)]
        },
        new()
        {
            Id = "svc.sysmain",
            Title = "Служба SysMain (Superfetch)",
            Description = "Предзагружает часто используемые программы в ОЗУ. На быстрых SSD обычно лишняя и нагружает диск, но может слегка ускорять запуск на HDD.",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Caution,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = false, InMaximumPreset = true,
            ServiceActions = [new("SysMain", 4, true)]
        },
        new()
        {
            Id = "svc.wsearch",
            Title = "Индексирование поиска Windows (WSearch)",
            Description = "Постоянно индексирует файлы на диске в фоне. Отключение снижает нагрузку на диск/CPU, но поиск файлов в Проводнике станет медленнее.",
            Category = TweakCategory.Services,
            Risk = RiskLevel.Caution,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = false, InMaximumPreset = true,
            ServiceActions = [new("WSearch", 4, true)]
        },

        // ==================== 4. СКРЫТЫЕ ЗАДАЧИ ПЛАНИРОВЩИКА (4) ====================
        new()
        {
            Id = "task.ceip",
            Title = "Задачи программы улучшения качества (CEIP)",
            Description = "Отключает скрытые фоновые задачи Consolidator и UsbCeip, регулярно собирающие статистику оборудования и использования ОС.",
            Category = TweakCategory.Tasks,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            TaskActions =
            [
                new(@"\Microsoft\Windows\Customer Experience Improvement Program", "Consolidator"),
                new(@"\Microsoft\Windows\Customer Experience Improvement Program", "UsbCeip")
            ]
        },
        new()
        {
            Id = "task.app_experience",
            Title = "Задачи телеметрии совместимости (Application Experience)",
            Description = "Отключает Microsoft Compatibility Appraiser и сопутствующие задачи фонового сканирования установленных программ.",
            Category = TweakCategory.Tasks,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            TaskActions =
            [
                new(@"\Microsoft\Windows\Application Experience", "Microsoft Compatibility Appraiser"),
                new(@"\Microsoft\Windows\Application Experience", "ProgramDataUpdater"),
                new(@"\Microsoft\Windows\Application Experience", "StartupAppTask"),
                new(@"\Microsoft\Windows\Application Experience", "PcaPatchDbTask")
            ]
        },
        new()
        {
            Id = "task.diag_feedback",
            Title = "Задачи диагностики дисков и отправки отзывов",
            Description = "Отключает фоновые задачи Autochk\\Proxy, DiskDiagnosticDataCollector и Feedback\\Siuf\\DmClient.",
            Category = TweakCategory.Tasks,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            TaskActions =
            [
                new(@"\Microsoft\Windows\Autochk", "Proxy"),
                new(@"\Microsoft\Windows\DiskDiagnostic", "Microsoft-Windows-DiskDiagnosticDataCollector"),
                new(@"\Microsoft\Windows\Feedback\Siuf", "DmClient"),
                new(@"\Microsoft\Windows\Feedback\Siuf", "DmClientOnScenarioDownload")
            ]
        },
        new()
        {
            Id = "task.maps",
            Title = "Фоновые задачи обновления карт",
            Description = "Отключает периодический запуск задач MapsToastTask и MapsUpdateTask.",
            Category = TweakCategory.Tasks,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            TaskActions =
            [
                new(@"\Microsoft\Windows\Maps", "MapsToastTask"),
                new(@"\Microsoft\Windows\Maps", "MapsUpdateTask")
            ]
        },

        // ==================== 5. ПРИЛОЖЕНИЯ, EDGE И ИИ (5) ====================
        new()
        {
            Id = "apps.copilot",
            Title = "Отключить Windows Copilot",
            Description = "Убирает ИИ-помощника Copilot с панели задач и отключает его через системную политику.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", RegValueKind.DWord, 1, null),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "apps.recall",
            Title = "Отключить Windows Recall (анализ снимков экрана ИИ)",
            Description = "Блокирует функцию Windows Recall и анализ истории действий ИИ через групповую политику.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = true, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "AllowRecallEnablement", RegValueKind.DWord, 0, null)
            ]
        },
        new()
        {
            Id = "apps.edge_bloat",
            Title = "Реклама, телеметрия и автозапуск Microsoft Edge",
            Description = "Отключает боковую панель Edge, кэш-бек/шопинг-подсказки, фоновый режим (Startup Boost) и сбор метрик в Edge.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "StartupBoostEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "BackgroundModeEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "HubsSidebarEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "EdgeShoppingAssistantEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "PersonalizationReportingEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "MetricsReportingEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Edge", "ShowRecommendationsEnabled", RegValueKind.DWord, 0, null)
            ]
        },
        new()
        {
            Id = "apps.background_uwp",
            Title = "Фоновая работа UWP-приложений из Store",
            Description = "Запрещает приложениям Microsoft Store работать в фоне по умолчанию (экономит ОЗУ и трафик; может задержать push-уведомления Store-приложений).",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Moderate,
            RequiresAdmin = false,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", RegValueKind.DWord, 1, 0),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "BackgroundAppGlobalToggle", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "apps.xbox_gamedvr",
            Title = "Фоновая запись игр (Xbox Game DVR)",
            Description = "Отключает фоновый захват экрана и Game DVR, снижая накладные расходы в играх.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Moderate,
            RequiresAdmin = false,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", RegValueKind.DWord, 0, 1),
                new(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", RegValueKind.DWord, 0, 1)
            ]
        },
        new()
        {
            Id = "apps.chrome_privacy",
            Title = "Телеметрия, реклама Topics и фоновый режим Google Chrome",
            Description = "Запрещает Chrome висеть в фоне после закрытия окна, отключает рекламные API (Topics / Privacy Sandbox), опросы и отправку метрик.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "BackgroundModeEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "MetricsReportingEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "PrivacySandboxPromptEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "PrivacySandboxAdTopicsEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "PrivacySandboxAdMeasurementEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "PrivacySandboxSiteEnabledAdsEnabled", RegValueKind.DWord, 0, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Google\Chrome", "FeedbackSurveysEnabled", RegValueKind.DWord, 0, null)
            ]
        },
        new()
        {
            Id = "apps.firefox_privacy",
            Title = "Телеметрия, исследования и Pocket в Mozilla Firefox",
            Description = "Отключает отправку телеметрии, фоновые исследования (Studies), рекламу Pocket и запросы отзывов в Firefox.",
            Category = TweakCategory.AppsAndAI,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            RegistryActions =
            [
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableTelemetry", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableFirefoxStudies", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisablePocket", RegValueKind.DWord, 1, null),
                new(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Mozilla\Firefox", "DisableFeedbackCommands", RegValueKind.DWord, 1, null)
            ]
        },

        // ==================== 6. СЕТЬ И БЛОКИРОВКА ДОМЕНОВ (3) ====================
        new()
        {
            Id = "net.hosts_ms_telemetry",
            Title = "Блокировка доменов телеметрии Microsoft и рекламы MSN (hosts)",
            Description = "Добавляет в файл hosts проверенные домены телеметрии и рекламы Microsoft/MSN (без блокировки Windows Update, Store и входа в аккаунт).",
            Category = TweakCategory.Network,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            HostsActions =
            [
                new(
                    "ms_telemetry",
                    "Телеметрия Microsoft и реклама MSN",
                    [
                        "vortex.data.microsoft.com",
                        "vortex-win.data.microsoft.com",
                        "telecommand.telemetry.microsoft.com",
                        "oca.telemetry.microsoft.com",
                        "sqm.telemetry.microsoft.com",
                        "watson.telemetry.microsoft.com",
                        "redir.metaservices.microsoft.com",
                        "choice.microsoft.com",
                        "df.telemetry.microsoft.com",
                        "reports.wes.df.telemetry.microsoft.com",
                        "services.wes.df.telemetry.microsoft.com",
                        "sqm.df.telemetry.microsoft.com",
                        "telemetry.microsoft.com",
                        "telemetry.appex.bing.net",
                        "telemetry.urs.microsoft.com",
                        "settings-sandbox.data.microsoft.com",
                        "vortex-sandbox.data.microsoft.com",
                        "survey.watson.microsoft.com",
                        "watson.live.com",
                        "watson.microsoft.com",
                        "statsfe2.ws.microsoft.com",
                        "corpext.msitadfs.glbdns2.microsoft.com",
                        "compatexchange.cloudapp.net",
                        "a-0001.a-msedge.net",
                        "statsfe2.update.microsoft.com.akadns.net",
                        "diagnostics.support.microsoft.com",
                        "corp.sts.microsoft.com",
                        "statsfe1.ws.microsoft.com",
                        "feedback.windows.com",
                        "feedback.microsoft-hohm.com",
                        "feedback.search.microsoft.com",
                        "rad.msn.com",
                        "ads.msn.com",
                        "ads1.msn.com",
                        "a.ads1.msn.com",
                        "a.ads2.msn.com",
                        "adnexus.net",
                        "adnxs.com",
                        "c.msn.com",
                        "arc.msn.com",
                        "ris.api.iris.microsoft.com"
                    ])
            ]
        },
        new()
        {
            Id = "net.hosts_ad_networks",
            Title = "Системный блокировщик рекламных сетей и трекеров (hosts)",
            Description = "Блокирует популярные рекламные сети и трекеры (DoubleClick, Google Ads/Analytics, Yandex Metrica/Ads, AppLovin, Criteo, Taboola и др.) для всех браузеров и программ.",
            Category = TweakCategory.Network,
            Risk = RiskLevel.Safe,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = true, InMaximumPreset = true,
            HostsActions =
            [
                new(
                    "ad_networks",
                    "Рекламные сети и трекеры",
                    [
                        "doubleclick.net",
                        "ad.doubleclick.net",
                        "stats.g.doubleclick.net",
                        "cm.g.doubleclick.net",
                        "googleadservices.com",
                        "www.googleadservices.com",
                        "pagead2.googlesyndication.com",
                        "tpc.googlesyndication.com",
                        "partner.googleadservices.com",
                        "adservice.google.com",
                        "www.google-analytics.com",
                        "ssl.google-analytics.com",
                        "app-measurement.com",
                        "analytics.google.com",
                        "an.yandex.ru",
                        "ads.adfox.ru",
                        "mc.yandex.ru",
                        "metrica.yandex.com",
                        "awaps.yandex.ru",
                        "bs.yandex.ru",
                        "banners.adfox.ru",
                        "ads.facebook.com",
                        "an.facebook.com",
                        "pixel.facebook.com",
                        "ads.tiktok.com",
                        "analytics.tiktok.com",
                        "ads-api.tiktok.com",
                        "ads.twitter.com",
                        "analytics.twitter.com",
                        "static.ads-twitter.com",
                        "criteo.com",
                        "static.criteo.net",
                        "bidder.criteo.com",
                        "taboola.com",
                        "trc.taboola.com",
                        "outbrain.com",
                        "widgets.outbrain.com",
                        "scorecardresearch.com",
                        "sb.scorecardresearch.com",
                        "quantserve.com",
                        "pixel.quantserve.com",
                        "moatads.com",
                        "z.moatads.com",
                        "applovin.com",
                        "d.applovin.com",
                        "rt.applovin.com",
                        "unityads.unity3d.com",
                        "config.unityads.unity3d.com",
                        "ads.mopub.com",
                        "sentry.io",
                        "browser.sentry-cdn.com",
                        "mixpanel.com",
                        "api.mixpanel.com",
                        "amplitude.com",
                        "api.amplitude.com",
                        "hotjar.com",
                        "static.hotjar.com"
                    ],
                    OnlineSourceUrl: "https://raw.githubusercontent.com/StevenBlack/hosts/master/hosts")
            ]
        },
        new()
        {
            Id = "net.hosts_3rdparty_telemetry",
            Title = "Блокировка телеметрии стороннего ПО (NVIDIA, Adobe, Intel)",
            Description = "Блокирует в hosts известные домены телеметрии видеодрайверов и популярных программ (NVIDIA Telemetry, Adobe CC, Intel, AppCenter).",
            Category = TweakCategory.Network,
            Risk = RiskLevel.Moderate,
            RequiresAdmin = true,
            InSafePreset = false, InOptimalPreset = false, InMaximumPreset = true,
            HostsActions =
            [
                new(
                    "third_party_telemetry",
                    "Телеметрия стороннего ПО",
                    [
                        "gfwsl.geforce.com",
                        "telemetry.nvidia.com",
                        "gfe.nvidia.com",
                        "events.gfe.nvidia.com",
                        "services.gfe.nvidia.com",
                        "telemetry.gfe.nvidia.com",
                        "ota-downloads.nvidia.com",
                        "cc-api-data.adobe.io",
                        "practivate.adobe.com",
                        "lm.licenses.adobe.com",
                        "telemetry.intel.com",
                        "uip.intel.com",
                        "in.appcenter.ms",
                        "mobile.events.data.microsoft.com"
                    ])
            ]
        }
    ];
}
