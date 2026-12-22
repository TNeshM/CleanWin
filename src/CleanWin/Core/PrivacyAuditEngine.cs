using System.Collections.Generic;
using System.Linq;
using CleanWin.Models;

namespace CleanWin.Core;

public static class PrivacyAuditEngine
{
    public static List<PrivacyChannelItem> Evaluate(IReadOnlyDictionary<string, TweakScanResult> scan)
    {
        var channels = new List<PrivacyChannelItem>
        {
            new()
            {
                Id = "audit.telemetry",
                Title = "Диагностика ПК, сбои и системная телеметрия",
                WhatIsCollected = "Сведения об оборудовании, драйверах, установленных программах, дампах сбоев и ошибках приложений (DiagTrack, dmwappushservice, WER).",
                TweakIds = ["telemetry.allow_telemetry", "svc.diagtrack", "svc.dmwappush", "telemetry.wer_disable", "svc.wersvc"]
            },
            new()
            {
                Id = "audit.ads_profile",
                Title = "Рекламный профиль и промо-блоки в интерфейсе",
                WhatIsCollected = "Ваш рекламный ID, клики по рекомендациям, показы баннеров в «Пуске», Проводнике, «Параметрах» и на экране блокировки.",
                TweakIds = ["ads.advertising_id", "ads.start_menu", "ads.lockscreen_spotlight", "ads.explorer_sync", "ads.settings_suggestions", "ads.welcome_experience", "telemetry.tailored_experiences", "telemetry.cloud_consumer_features"]
            },
            new()
            {
                Id = "audit.activity",
                Title = "История действий и статистика запусков программ",
                WhatIsCollected = "Какие программы, документы и сайты вы открываете, как часто и в какое время (Activity Feed и Start_TrackProgs).",
                TweakIds = ["telemetry.activity_history", "telemetry.app_launch_tracking"]
            },
            new()
            {
                Id = "audit.search_msn",
                Title = "Поисковые запросы в «Пуске» и лента MSN",
                WhatIsCollected = "Всё, что вы вводите в поиск панели задач (отправляется в Bing), а также интересы для виджетов и новостей MSN.",
                TweakIds = ["ads.search_bing_highlights", "ads.widgets_msn"]
            },
            new()
            {
                Id = "audit.typing_feedback",
                Title = "Данные набора текста, рукописного ввода и опросы",
                WhatIsCollected = "Статистика и образцы ввода текста/рукописи для персонализации словаря, а также всплывающие запросы отзывов SIUF.",
                TweakIds = ["telemetry.typing_inking", "telemetry.feedback_siuf"]
            },
            new()
            {
                Id = "audit.ai_edge",
                Title = "ИИ-анализ экрана (Copilot / Recall) и телеметрия браузеров",
                WhatIsCollected = "Снимки/анализ действий для ИИ-помощников, фоновый запуск и рекламная/диагностическая телеметрия Edge, Chrome и Firefox.",
                TweakIds = ["apps.recall", "apps.copilot", "apps.edge_bloat", "apps.chrome_privacy", "apps.firefox_privacy"]
            },
            new()
            {
                Id = "audit.scheduled_tasks",
                Title = "Скрытые задачи планировщика (CEIP и совместимость)",
                WhatIsCollected = "Регулярный фоновый аудит железа, USB-устройств, списка установленных программ и состояния дисков по расписанию.",
                TweakIds = ["task.ceip", "task.app_experience", "task.diag_feedback", "task.maps"]
            },
            new()
            {
                Id = "audit.network_hosts",
                Title = "Сетевые каналы телеметрии и рекламных трекеров",
                WhatIsCollected = "Обращения ОС, браузеров и стороннего ПО (NVIDIA, Adobe, Intel) к серверам аналитики, трекинга и рекламных сетей.",
                TweakIds = ["net.hosts_ms_telemetry", "net.hosts_ad_networks", "net.hosts_3rdparty_telemetry"]
            }
        };

        foreach (var ch in channels)
        {
            int applicable = 0;
            int protectedCount = 0;

            foreach (var id in ch.TweakIds)
            {
                if (!scan.TryGetValue(id, out var res))
                    continue;

                if (res.Status == TweakStatus.NotPresent)
                    continue;

                applicable++;
                if (res.Status == TweakStatus.Disabled)
                    protectedCount++;
            }

            ch.TotalCount = applicable > 0 ? applicable : ch.TweakIds.Count;
            ch.ProtectedCount = applicable > 0 ? protectedCount : ch.TweakIds.Count;

            if (ch.ProtectedCount >= ch.TotalCount)
                ch.Status = PrivacyChannelStatus.Protected;
            else if (ch.ProtectedCount == 0)
                ch.Status = PrivacyChannelStatus.Collecting;
            else
                ch.Status = PrivacyChannelStatus.Partial;
        }

        return channels;
    }
}
