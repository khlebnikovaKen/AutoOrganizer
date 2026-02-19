using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AutoOrganizer.Utils;

namespace AutoOrganizer.Core
{
    public class FileOrganizer : IDisposable
    {
        private readonly string _downloadsPath;
        private readonly List<Rule> _rules;
        private readonly string _defaultFolder;
        private FileSystemWatcher _watcher;
        private bool _isWatching = false;

        public event Action<string, string> OnFileOrganized;
        public event Action<string> OnError;
        public bool IsWatching => _isWatching;

        public FileOrganizer(string downloadsPath, List<Rule> rules, string defaultFolder)
        {
            _downloadsPath = downloadsPath;
            _rules = rules;
            _defaultFolder = defaultFolder;
        }

        public void StartWatching()
        {
            if (_isWatching) return;

            _watcher = new FileSystemWatcher(_downloadsPath)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime,
                Filter = "*.*",
                IncludeSubdirectories = false
            };

            _watcher.Created += OnFileCreated;
            _watcher.Renamed += OnFileRenamed;
            _watcher.EnableRaisingEvents = true;

            _isWatching = true;
            Logger.Info("Наблюдение за папкой запущено");
        }

        public void StopWatching()
        {
            if (!_isWatching) return;

            _watcher?.Dispose();
            _isWatching = false;
            Logger.Info("Наблюдение остановлено");
        }

        public void OrganizeAll()
        {
            Logger.Info("Ручная организация всех файлов...");

            var files = Directory.GetFiles(_downloadsPath)
                .Where(f => !IsSystemFile(f))
                .ToList();

            foreach (var file in files)
            {
                OrganizeSingleFile(file);
            }

            Logger.Info($"Организовано файлов: {files.Count}");
        }

        private void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            System.Threading.Thread.Sleep(1000);
            OrganizeSingleFile(e.FullPath);
        }
        private void OnFileRenamed(object sender, RenamedEventArgs e)
        {
            System.Threading.Thread.Sleep(500);
            OrganizeSingleFile(e.FullPath);
        }
        private void OrganizeSingleFile(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return;
                if (IsSystemFile(filePath)) return;

                var fileName = Path.GetFileName(filePath);
                var extension = Path.GetExtension(filePath).ToLower();

                var targetFolder = DetermineFolder(extension);
                var targetPath = Path.Combine(_downloadsPath, targetFolder);

                Directory.CreateDirectory(targetPath);

                var destPath = Path.Combine(targetPath, fileName);
                destPath = GetUniquePath(destPath);

                File.Move(filePath, destPath);

                OnFileOrganized?.Invoke(fileName, targetFolder);
                Logger.Info($"{fileName} -> {targetFolder}/");
            }
            catch (Exception ex)
            {
                OnError?.Invoke(ex.Message);
                Logger.Error($"Ошибка организации {filePath}", ex);
            }
        }

        private string DetermineFolder(string extension)
        {
            foreach (var rule in _rules)
            {
                if (rule.Extensions.Contains(extension))
                    return rule.Folder;
            }
            return _defaultFolder;
        }

        private string GetUniquePath(string path)
        {
            if (!File.Exists(path)) return path;

            var dir = Path.GetDirectoryName(path);
            var name = Path.GetFileNameWithoutExtension(path);
            var ext = Path.GetExtension(path);

            int counter = 1;
            string newPath;
            do
            {
                newPath = Path.Combine(dir, $"{name} ({counter}){ext}");
                counter++;
            } while (File.Exists(newPath));

            return newPath;
        }

        private bool IsSystemFile(string filePath)
        {
            var name = Path.GetFileName(filePath);
            return name.StartsWith(".") ||
                   name == "desktop.ini" ||
                   name == "Thumbs.db" ||
                   name.EndsWith(".tmp") ||
                   name.EndsWith(".crdownload");
        }

        public void Dispose()
        {
            StopWatching();
        }
    }
    public class Rule
    {
        public List<string> Extensions { get; set; }
        public string Folder { get; set; }
        public string Description { get; set; }
    }
}