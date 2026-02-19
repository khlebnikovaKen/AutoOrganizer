using System;
using AutoOrganizer.Models;
using AutoOrganizer.Utils;

namespace AutoOrganizer.Core
{
    public class HotkeyManager : IDisposable
    {
        private readonly HotkeySettings _settings;
        private bool _isRunning = false;

        public event Action OnSortNow;
        public event Action OnOpenWebUI;
        public event Action OnToggleWatcher;

        public HotkeyManager(HotkeySettings settings)
        {
            _settings = settings;
        }

        public void Start()
        {
            _isRunning = true;
            Logger.Info($"Горячие клавиши настроены: {_settings.SortNow}, {_settings.OpenWebUI}, {_settings.ToggleWatcher}");
            Logger.Info("(Работают через консоль: O, W, T)");
        }

        public void Stop()
        {
            _isRunning = false;
        }

        public void Dispose()
        {
            Stop();
        }
    }
}