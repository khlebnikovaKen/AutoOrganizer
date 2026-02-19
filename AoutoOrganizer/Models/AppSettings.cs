using System;
using System.Collections.Generic;
using System.Text;

namespace AutoOrganizer.Models
{
    public class AppSettings
    {
        public string DownloadsPath { get; set; }
        public HotkeySettings Hotkeys { get; set; }
        public ArchiverSettings Archiver { get; set; }
        public DuplicateSettings Duplicates { get; set; }
        public PreviewSettings Preview { get; set; }
        public WebUISettings WebUI { get; set; }
        public LoggingSettings Logging { get; set; }
    }

    public class HotkeySettings
    {
        public string SortNow { get; set; }
        public string OpenWebUI { get; set; }
        public string ToggleWatcher { get; set; }
    }

    public class ArchiverSettings
    {
        public bool Enabled { get; set; }
        public int DaysOld { get; set; }
        public string[] TargetFolders { get; set; }
        public string ArchivePath { get; set; }
    }

    public class DuplicateSettings
    {
        public bool CheckContent { get; set; }
        public bool DeleteAutomatically { get; set; }
        public string MoveToFolder { get; set; }
    }

    public class PreviewSettings
    {
        public int MaxImageSize { get; set; }
        public bool GenerateForImages { get; set; }
        public bool GenerateForPDF { get; set; }
    }

    public class WebUISettings
    {
        public bool Enabled { get; set; }
        public int Port { get; set; }
    }

    public class LoggingSettings
    {
        public string LogPath { get; set; }
        public string LogLevel { get; set; }
    }
}