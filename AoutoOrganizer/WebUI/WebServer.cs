using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AutoOrganizer.Core;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

namespace AutoOrganizer.WebUI
{
    public class WebServer
    {
        private readonly int _port;
        private readonly string _downloadsPath;
        private readonly FileOrganizer _organizer;
        private readonly DuplicateDetector _duplicateDetector;
        private readonly PreviewGenerator _previewGenerator;
        private readonly AutoArchiver _archiver;

        private IWebHost _host;

        public WebServer(
            WebUISettings settings,
            string downloadsPath,
            FileOrganizer organizer,
            DuplicateDetector duplicateDetector,
            PreviewGenerator previewGenerator,
            AutoArchiver archiver)
        {
            _port = settings.Port;
            _downloadsPath = downloadsPath;
            _organizer = organizer;
            _duplicateDetector = duplicateDetector;
            _previewGenerator = previewGenerator;
            _archiver = archiver;
        }

        public void Start()
        {
            var builder = new WebHostBuilder()
                .UseKestrel()
                .UseUrls($"http://localhost:{_port}")
                .Configure(app =>
                {
                    // API маршруты
                    app.Map("/api/files", GetFilesHandler);
                    app.Map("/api/stats", GetStatsHandler);
                    app.Map("/api/duplicates", GetDuplicatesHandler);
                    app.Map("/api/organize", OrganizeHandler);
                    app.Map("/api/archive", ArchiveHandler);
                    app.Map("/api/preview", PreviewHandler);

                    // Главная страница
                    app.Run(async context =>
                    {
                        context.Response.ContentType = "text/html";
                        await context.Response.WriteAsync(GetHtmlPage());
                    });
                });

            _host = builder.Build();
            _host.Start();

            Logger.Info($"Веб-интерфейс: http://localhost:{_port}");
        }

        public void Stop()
        {
            _host?.Dispose();
            Logger.Info("Веб-интерфейс остановлен");
        }

        private void GetFilesHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                var files = GetAllFiles();
                var json = JsonSerializer.Serialize(files);
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(json);
            });
        }

        private void GetStatsHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                var stats = new
                {
                    TotalFiles = GetAllFiles().Count,
                    ByCategory = GetCategoryStats(),
                    Archives = _archiver.GetStats(),
                    DownloadsPath = _downloadsPath
                };

                var json = JsonSerializer.Serialize(stats);
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(json);
            });
        }

        private void GetDuplicatesHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                var duplicates = _duplicateDetector.FindDuplicates();
                var json = JsonSerializer.Serialize(duplicates);
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(json);
            });
        }

        private void OrganizeHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                await Task.Run(() => _organizer.OrganizeAll());
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"status\":\"ok\"}");
            });
        }

        private void ArchiveHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                await Task.Run(() => _archiver.ArchiveOldFiles());
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"status\":\"ok\"}");
            });
        }

        private void PreviewHandler(IApplicationBuilder app)
        {
            app.Run(async context =>
            {
                var filePath = context.Request.Query["file"].ToString();
                var fullPath = Path.Combine(_downloadsPath, filePath);

                if (File.Exists(fullPath))
                {
                    var previewPath = _previewGenerator.GeneratePreview(fullPath);

                    if (previewPath != null && File.Exists(previewPath))
                    {
                        context.Response.ContentType = "image/jpeg";
                        await context.Response.SendFileAsync(previewPath);
                    }
                    else
                    {
                        context.Response.StatusCode = 404;
                    }
                }
                else
                {
                    context.Response.StatusCode = 404;
                }
            });
        }

        private List<FileInfoDto> GetAllFiles()
        {
            var result = new List<FileInfoDto>();

            // Файлы в корне
            foreach (var file in Directory.GetFiles(_downloadsPath))
            {
                var info = new FileInfo(file);
                result.Add(new FileInfoDto
                {
                    Name = info.Name,
                    Path = info.Name,
                    Size = info.Length,
                    Modified = info.LastWriteTime,
                    Category = "Root"
                });
            }

            // Файлы в подпапках
            foreach (var dir in Directory.GetDirectories(_downloadsPath))
            {
                var category = Path.GetFileName(dir);
                if (category.StartsWith(".")) continue;

                foreach (var file in Directory.GetFiles(dir))
                {
                    var info = new FileInfo(file);
                    result.Add(new FileInfoDto
                    {
                        Name = info.Name,
                        Path = $"{category}/{info.Name}",
                        Size = info.Length,
                        Modified = info.LastWriteTime,
                        Category = category
                    });
                }
            }

            return result.OrderByDescending(f => f.Modified).ToList();
        }

        private object GetCategoryStats()
        {
            var categories = Directory.GetDirectories(_downloadsPath)
                .Where(d => !Path.GetFileName(d).StartsWith("."))
                .Select(d => new
                {
                    Name = Path.GetFileName(d),
                    Count = Directory.GetFiles(d).Length,
                    Size = Directory.GetFiles(d).Sum(f => new FileInfo(f).Length)
                });

            return categories;
        }

        private string GetHtmlPage()
        {
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>AutoOrganizer</title>
    <style>
        body { font-family: 'Segoe UI', sans-serif; margin: 20px; background: #f5f5f5; }
        .container { max-width: 1200px; margin: 0 auto; }
        .header { background: #2196F3; color: white; padding: 20px; border-radius: 8px; margin-bottom: 20px; }
        .card { background: white; padding: 20px; margin-bottom: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }
        .btn { background: #4CAF50; color: white; border: none; padding: 10px 20px; 
               border-radius: 4px; cursor: pointer; margin-right: 10px; }
        .btn:hover { background: #45a049; }
        .btn.blue { background: #2196F3; }
        .btn.orange { background: #FF9800; }
        table { width: 100%; border-collapse: collapse; }
        th, td { text-align: left; padding: 12px; border-bottom: 1px solid #ddd; }
        th { background: #f8f9fa; }
        .badge { padding: 4px 8px; border-radius: 4px; font-size: 12px; }
        .preview { width: 50px; height: 50px; object-fit: cover; border-radius: 4px; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>AutoOrganizer Web</h1>
        </div>
        
        <div class='card'>
            <h2>Действия</h2>
            <button class='btn' onclick='organize()'>Организовать</button>
            <button class='btn blue' onclick='loadFiles()'>Обновить</button>
            <button class='btn orange' onclick='archive()'>Архивировать</button>
            <button class='btn' onclick='findDuplicates()'>Дубликаты</button>
        </div>
        
        <div class='card'>
            <h2>Статистика</h2>
            <div id='stats'>Загрузка...</div>
        </div>
        
        <div class='card'>
            <h2>Файлы</h2>
            <table id='filesTable'>
                <thead>
                    <tr><th>Превью</th><th>Имя</th><th>Категория</th><th>Размер</th><th>Дата</th></tr>
                </thead>
                <tbody></tbody>
            </table>
        </div>
    </div>

    <script>
        async function loadFiles() {
            const res = await fetch('/api/files');
            const files = await res.json();
            const tbody = document.querySelector('#filesTable tbody');
            tbody.innerHTML = files.map(f => `
                <tr>
                    <td><img class='preview' src='/api/preview?file=${encodeURIComponent(f.path)}' 
                             onerror='this.style.display=""none""'></td>
                    <td>${f.name}</td>
                    <td><span class='badge'>${f.category}</span></td>
                    <td>${formatBytes(f.size)}</td>
                    <td>${new Date(f.modified).toLocaleString()}</td>
                </tr>
            `).join('');
        }
        
        async function loadStats() {
            const res = await fetch('/api/stats');
            const stats = await res.json();
            document.getElementById('stats').innerHTML = `
                <p>Всего файлов: <strong>${stats.totalFiles}</strong></p>
                <p>Архивов: ${stats.archives.archiveCount}</p>
            `;
        }
        
        async function organize() {
            await fetch('/api/organize', {method: 'POST'});
            alert('Организация запущена!');
            setTimeout(loadFiles, 2000);
        }
        
        async function archive() {
            await fetch('/api/archive', {method: 'POST'});
            alert('Архивация запущена!');
        }
        
        async function findDuplicates() {
            const res = await fetch('/api/duplicates');
            const dups = await res.json();
            alert('Найдено групп дубликатов: ' + dups.length);
        }
        
        function formatBytes(bytes) {
            if (bytes === 0) return '0 B';
            const k = 1024;
            const sizes = ['B', 'KB', 'MB', 'GB'];
            const i = Math.floor(Math.log(bytes) / Math.log(k));
            return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
        }
        
        loadFiles();
        loadStats();
    </script>
</body>
</html>";
        }
    }

    public class FileInfoDto
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public string Category { get; set; }
    }
}