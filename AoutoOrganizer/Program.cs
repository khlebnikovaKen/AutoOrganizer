using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Configuration;
using AutoOrganizer.Core;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;
using AutoOrganizer.WebUI;

namespace AutoOrganizer
{
    class Program
    {
        static void Main(string[] args)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            var settings = new AppSettings
            {
                DownloadsPath = config["DownloadsPath"],
                Hotkeys = new HotkeySettings
                {
                    SortNow = config["Hotkeys:SortNow"],
                    OpenWebUI = config["Hotkeys:OpenWebUI"],
                    ToggleWatcher = config["Hotkeys:ToggleWatcher"]
                },
                Archiver = new ArchiverSettings
                {
                    Enabled = bool.Parse(config["Archiver:Enabled"]),
                    DaysOld = int.Parse(config["Archiver:DaysOld"]),
                    TargetFolders = config.GetSection("Archiver:TargetFolders").Get<string[]>(),
                    ArchivePath = config["Archiver:ArchivePath"]
                },
                Duplicates = new DuplicateSettings
                {
                    CheckContent = bool.Parse(config["Duplicates:CheckContent"]),
                    DeleteAutomatically = bool.Parse(config["Duplicates:DeleteAutomatically"]),
                    MoveToFolder = config["Duplicates:MoveToFolder"]
                },
                Preview = new PreviewSettings
                {
                    MaxImageSize = int.Parse(config["Preview:MaxImageSize"]),
                    GenerateForImages = bool.Parse(config["Preview:GenerateForImages"]),
                    GenerateForPDF = bool.Parse(config["Preview:GenerateForPDF"])
                },
                WebUI = new WebUISettings
                {
                    Enabled = bool.Parse(config["WebUI:Enabled"]),
                    Port = int.Parse(config["WebUI:Port"])
                },
                Logging = new LoggingSettings
                {
                    LogPath = config["Logging:LogPath"],
                    LogLevel = config["Logging:LogLevel"]
                }
            };

            Logger.Initialize(settings.Logging.LogPath);

            if (!Directory.Exists(settings.DownloadsPath))
            {
                Logger.Error($"Папка не найдена: {settings.DownloadsPath}");
                Console.ReadKey();
                return;
            }

            var rules = new List<Rule>
            {
                new Rule { Extensions = new List<string> { ".pdf", ".doc", ".docx", ".txt", ".xlsx" }, Folder = "Documents" },
                new Rule { Extensions = new List<string> { ".jpg", ".jpeg", ".png", ".gif" }, Folder = "Images" },
                new Rule { Extensions = new List<string> { ".zip", ".rar", ".7z" }, Folder = "Archives" },
                new Rule { Extensions = new List<string> { ".exe", ".msi" }, Folder = "Installers" },
                new Rule { Extensions = new List<string> { ".mp3", ".wav" }, Folder = "Music" },
                new Rule { Extensions = new List<string> { ".mp4", ".avi" }, Folder = "Videos" }
            };

            var organizer = new FileOrganizer(settings.DownloadsPath, rules, "Other");
            var duplicateDetector = new DuplicateDetector(settings.Duplicates, settings.DownloadsPath);
            var previewGenerator = new PreviewGenerator(settings.Preview, settings.DownloadsPath);
            var archiver = new AutoArchiver(settings.Archiver, settings.DownloadsPath);
            var hotkeyManager = new HotkeyManager(settings.Hotkeys);
            WebServer webServer = null;

            hotkeyManager.OnSortNow += () => organizer.OrganizeAll();
            hotkeyManager.OnToggleWatcher += () =>
            {
                if (organizer.IsWatching) organizer.StopWatching();
                else organizer.StartWatching();
            };

            Logger.Info("=====================================");
            Logger.Info("    AutoOrganizer Pro v2.0");
            Logger.Info("=====================================");
            Logger.Info($"Папка: {settings.DownloadsPath}");
            Logger.Info("");

            hotkeyManager.Start();

            if (settings.WebUI.Enabled)
            {
                webServer = new WebServer(
                    settings.WebUI,
                    settings.DownloadsPath,
                    organizer,
                    duplicateDetector,
                    previewGenerator,
                    archiver);
                webServer.Start();

                hotkeyManager.OnOpenWebUI += () =>
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = $"http://localhost:{settings.WebUI.Port}",
                        UseShellExecute = true
                    });
                };
            }

            organizer.StartWatching();

            Logger.Info("Команды:");
            Logger.Info("  [O] - Организовать сейчас");
            Logger.Info("  [D] - Найти дубликаты");
            Logger.Info("  [A] - Архивировать старые");
            Logger.Info("  [W] - Открыть веб-интерфейс");
            Logger.Info("  [T] - Вкл/выкл наблюдение");
            Logger.Info("  [Q] - Выход");
            Logger.Info("");

            bool running = true;
            while (running)
            {
                var key = Console.ReadKey(true).Key;

                switch (key)
                {
                    case ConsoleKey.O:
                        organizer.OrganizeAll();
                        break;
                    case ConsoleKey.D:
                        var dups = duplicateDetector.FindDuplicates();
                        duplicateDetector.ProcessDuplicates(dups);
                        break;
                    case ConsoleKey.A:
                        archiver.ArchiveOldFiles();
                        break;
                    case ConsoleKey.W:
                        if (webServer != null)
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = $"http://localhost:{settings.WebUI.Port}",
                                UseShellExecute = true
                            });
                        }
                        break;
                    case ConsoleKey.T:
                        if (organizer.IsWatching) organizer.StopWatching();
                        else organizer.StartWatching();
                        break;
                    case ConsoleKey.Q:
                        running = false;
                        break;
                }
            }

            organizer.Dispose();
            hotkeyManager.Dispose();
            webServer?.Stop();

            Logger.Info("До свидания!");
        }
    }
}