using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;

namespace AutoOrganizer.Core
{
    public class DuplicateDetector
    {
        private readonly DuplicateSettings _settings;
        private readonly string _downloadsPath;

        public DuplicateDetector(DuplicateSettings settings, string downloadsPath)
        {
            _settings = settings;
            _downloadsPath = downloadsPath;
        }

        public List<DuplicateGroup> FindDuplicates()
        {
            Logger.Info("Начинаю поиск дубликатов...");
            var files = GetAllFiles();
            var groups = new Dictionary<string, List<string>>();

            foreach (var file in files)
            {
                try
                {
                    string hash = _settings.CheckContent
                        ? GetFileHash(file)
                        : GetQuickHash(file);

                    if (!groups.ContainsKey(hash))
                        groups[hash] = new List<string>();

                    groups[hash].Add(file);
                }
                catch (Exception ex)
                {
                    Logger.Error($"Ошибка хеширования {file}", ex);
                }
            }

            var duplicates = groups
                .Where(g => g.Value.Count > 1)
                .Select(g => new DuplicateGroup
                {
                    Hash = g.Key,
                    Files = g.Value,
                    Size = new FileInfo(g.Value[0]).Length
                })
                .ToList();

            Logger.Info($"Найдено групп дубликатов: {duplicates.Count}");
            return duplicates;
        }

        public void ProcessDuplicates(List<DuplicateGroup> groups)
        {
            foreach (var group in groups)
            {
                var original = group.Files[0];
                var duplicates = group.Files.Skip(1).ToList();

                Logger.Info($"Группа дубликатов ({FormatBytes(group.Size)}):");
                Logger.Info($"  Оригинал: {Path.GetFileName(original)}");

                foreach (var dup in duplicates)
                {
                    if (_settings.DeleteAutomatically)
                    {
                        File.Delete(dup);
                        Logger.Info($"  Удален: {Path.GetFileName(dup)}");
                    }
                    else
                    {
                        MoveToDuplicatesFolder(dup);
                        Logger.Info($"  Перемещен: {Path.GetFileName(dup)}");
                    }
                }
            }
        }

        private string GetFileHash(string filePath)
        {
            using var md5 = MD5.Create();
            using var stream = File.OpenRead(filePath);
            var hash = md5.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        private string GetQuickHash(string filePath)
        {
            var info = new FileInfo(filePath);
            var content = $"{info.Length}_{info.LastWriteTimeUtc.Ticks}_{info.Name}";
            using var md5 = MD5.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            var hash = md5.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }
        private List<string> GetAllFiles()
        {
            var result = new List<string>();
            var folders = Directory.GetDirectories(_downloadsPath);

            foreach (var folder in folders)
            {
                try
                {
                    var files = Directory.GetFiles(folder);
                    result.AddRange(files);
                }
                catch { }
            }
            result.AddRange(Directory.GetFiles(_downloadsPath));

            return result;
        }
        private void MoveToDuplicatesFolder(string filePath)
        {
            var targetFolder = Path.Combine(_downloadsPath, _settings.MoveToFolder);
            Directory.CreateDirectory(targetFolder);

            var fileName = Path.GetFileName(filePath);
            var dest = Path.Combine(targetFolder, fileName);

            int counter = 1;
            while (File.Exists(dest))
            {
                var name = Path.GetFileNameWithoutExtension(fileName);
                var ext = Path.GetExtension(fileName);
                dest = Path.Combine(targetFolder, $"{name} ({counter}){ext}");
                counter++;
            }

            File.Move(filePath, dest);
        }

        private string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            int order = 0;
            double size = bytes;
            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }
            return $"{size:0.##} {sizes[order]}";
        }
    }

    public class DuplicateGroup
    {
        public string Hash { get; set; }
        public List<string> Files { get; set; }
        public long Size { get; set; }
    }
}
