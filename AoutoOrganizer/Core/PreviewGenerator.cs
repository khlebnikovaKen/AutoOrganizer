using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;

namespace AutoOrganizer.Core
{
    public class PreviewGenerator
    {
        private readonly PreviewSettings _settings;
        private readonly string _previewFolder;

        public PreviewGenerator(PreviewSettings settings, string downloadsPath)
        {
            _settings = settings;
            _previewFolder = Path.Combine(downloadsPath, ".previews");
            Directory.CreateDirectory(_previewFolder);
        }
        public string GeneratePreview(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLower();

            try
            {
                if (_settings.GenerateForImages && IsImage(extension))
                {
                    return GenerateImagePreview(filePath);
                }

                // Для других типов — иконка нет
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error($"Ошибка генерации превью для {filePath}", ex);
                return null;
            }
        }
        private string GenerateImagePreview(string imagePath)
        {
            var fileName = Path.GetFileNameWithoutExtension(imagePath) + "_preview.jpg";
            var previewPath = Path.Combine(_previewFolder, fileName);

            if (File.Exists(previewPath))
                return previewPath;

            using var original = Image.FromFile(imagePath);

            var (newWidth, newHeight) = CalculateSize(original.Width, original.Height);

            using var resized = new Bitmap(newWidth, newHeight);
            using var graphics = Graphics.FromImage(resized);

            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(original, 0, 0, newWidth, newHeight);

            resized.Save(previewPath, ImageFormat.Jpeg);

            Logger.Info($"Создано превью: {fileName} ({newWidth}x{newHeight})");
            return previewPath;
        }

        private (int width, int height) CalculateSize(int originalWidth, int originalHeight)
        {
            int maxSize = _settings.MaxImageSize;

            if (originalWidth <= maxSize && originalHeight <= maxSize)
                return (originalWidth, originalHeight);

            double ratio = Math.Min(
                (double)maxSize / originalWidth,
                (double)maxSize / originalHeight
            );

            return (
                (int)(originalWidth * ratio),
                (int)(originalHeight * ratio)
            );
        }

        private bool IsImage(string extension)
        {
            return extension == ".jpg" || extension == ".jpeg" ||
                   extension == ".png" || extension == ".gif" ||
                   extension == ".bmp" || extension == ".webp";
        }

        public void CleanupOldPreviews(int daysOld = 7)
        {
            var files = Directory.GetFiles(_previewFolder);
            var cutoff = DateTime.Now.AddDays(-daysOld);

            foreach (var file in files)
            {
                if (File.GetLastAccessTime(file) < cutoff)
                {
                    File.Delete(file);
                    Logger.Info($"Удалено старое превью: {Path.GetFileName(file)}");
                }
            }
        }
    }
}