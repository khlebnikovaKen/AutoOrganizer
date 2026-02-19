using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;

namespace AutoOrganizer.Core
{
    public class AutoArchiver
    {
        private readonly ArchiverSettings _settings;
        private readonly string _downloadsPath;

        public AutoArchiver(ArchiverSettings settings, string downloadsPath)
        {
            _settings = settings;
            _downloadsPath = downloadsPath;
        }
        public void ArchiveOldFiles()
        {
            if (!_settings.Enabled)
            {
                Logger.Info("Архиватор отключен в настройках");
                return;
            }

            Logger.Info($"Начинаю архивацию файлов старше {_settings.DaysOld} дней...");

            Directory.CreateDirectory(_settings.ArchivePath);

            foreach (var folderName in _settings.TargetFolders)
            {
                var folderPath = Path.Combine(_downloadsPath, folderName);
                if (!Directory.Exists(folderPath))
                    continue;

                ArchiveFolder(folderPath);
            }

            Logger.Info("Архивация завершена");
        }

        private void ArchiveFolder(string folderPath)
        {
            var folderName = Path.GetFileName(folderPath);
            var cutoffDate = DateTime.Now.AddDays(-_settings.DaysOld);

            var oldFiles = Directory.GetFiles(folderPath)
                .Where(f => File.GetLastAccessTime(f) < cutoffDate)
                .ToList();

            if (oldFiles.Count == 0)
            {
                Logger.Info($"  {folderName}: нет старых файлов");
                return;
            }

            var grouped = oldFiles.GroupBy(f =>
                File.GetLastAccessTime(f).ToString("yyyy-MM"));

            foreach (var group in grouped)
            {
                var archiveName = $"{folderName}_{group.Key}.zip";
                var archivePath = Path.Combine(_settings.ArchivePath, archiveName);

                CreateArchive(group.ToList(), archivePath, folderName);
            }
        }

        private void CreateArchive(List<string> files, string archivePath, string sourceFolderName)
        {
            try
            {
                var mode = File.Exists(archivePath)
                    ? ZipArchiveMode.Update
                    : ZipArchiveMode.Create;

                using var archive = ZipFile.Open(archivePath, mode);

                foreach (var file in files)
                {
                    var entryName = Path.GetFileName(file);

                    if (archive.GetEntry(entryName) != null)
                    {
                        entryName = GetUniqueEntryName(archive, entryName);
                    }

                    archive.CreateEntryFromFile(file, entryName);
                    File.Delete(file);

                    Logger.Info($"  Архивирован: {entryName}");
                }

                Logger.Info($"Создан архив: {Path.GetFileName(archivePath)} ({files.Count} файлов)");
            }
            catch (Exception ex)
            {
                Logger.Error($"Ошибка создания архива {archivePath}", ex);
            }
        }

        private string GetUniqueEntryName(ZipArchive archive, string originalName)
        {
            var name = Path.GetFileNameWithoutExtension(originalName);
            var ext = Path.GetExtension(originalName);
            int counter = 1;

            string newName;
            do
            {
                newName = $"{name} ({counter}){ext}";
                counter++;
            } while (archive.GetEntry(newName) != null);

            return newName;
        }
        public ArchiveStats GetStats()
        {
            if (!Directory.Exists(_settings.ArchivePath))
                return new ArchiveStats();

            var archives = Directory.GetFiles(_settings.ArchivePath, "*.zip");
            long totalSize = archives.Sum(f => new FileInfo(f).Length);

            return new ArchiveStats
            {
                ArchiveCount = archives.Length,
                TotalSizeBytes = totalSize,
                Archives = archives.Select(Path.GetFileName).ToList()
            };
        }
    }

    public class ArchiveStats
    {
        public int ArchiveCount { get; set; }
        public long TotalSizeBytes { get; set; }
        public System.Collections.Generic.List<string> Archives { get; set; } = new System.Collections.Generic.List<string>();
    }
}