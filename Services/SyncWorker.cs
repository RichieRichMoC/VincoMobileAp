using System.Timers;
using Microsoft.Maui.Networking;
using Timer = System.Timers.Timer;

namespace VincoMobileApp.Services
{
    public class SyncWorker : IDisposable
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly Timer _timer;
        private DateTime _lastSyncDate = DateTime.MinValue;

        public SyncWorker(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            
            // Initialized but not started
            _timer = new Timer(3600000); 
            _timer.Elapsed += async (s, e) => await CheckAndSyncAsync();
            _timer.AutoReset = true;
        }

        public void Start()
        {
            if (!_timer.Enabled)
            {
                _timer.Start();
                // Initial check on start
                Task.Run(async () => await CheckAndSyncAsync());
            }
        }

        private async Task CheckAndSyncAsync()
        {
            var now = DateTime.Now;

            // Check if it's broad midnight (between 12 AM and 1 AM) 
            // and we haven't synced today yet
            if (now.Hour == 0 && _lastSyncDate.Date != now.Date)
            {
                if (Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
                {
                    try
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var syncService = scope.ServiceProvider.GetRequiredService<ISyncService>();
                        await syncService.SyncAsync();
                        _lastSyncDate = now.Date;
                    }
                    catch (Exception)
                    {
                        // Log or handle sync error in background
                    }
                }
            }
        }

        public void Dispose()
        {
            _timer?.Stop();
            _timer?.Dispose();
        }
    }
}
