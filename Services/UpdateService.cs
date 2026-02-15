using System.Text.Json;

namespace VincoMobileApp.Services
{
    public class UpdateResult
    {
        public string Version { get; set; } = string.Empty;
        public string DownloadUrl { get; set; } = string.Empty;
        public string ReleaseNotes { get; set; } = string.Empty;
        public bool MandatoryUpdate { get; set; }
    }

    public class UpdateService
    {
        private readonly HttpClient _httpClient;
        // The URL where you will upload your version.json (inside the apk folder)
        private const string VersionUrl = "https://richmondaddo-001-site1.smarterasp.net/vincoconstruction/apk/version.json";

        public UpdateService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        }

        public async Task<(bool hasUpdate, UpdateResult? result)> CheckForUpdatesAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(VersionUrl);
                if (!response.IsSuccessStatusCode) return (false, null);

                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<UpdateResult>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (result == null) return (false, null);

                var currentVersionStr = AppInfo.Current.VersionString;
                
                // Compare versions numerically
                Version currentVersion = Version.Parse(currentVersionStr);
                Version serverVersion = Version.Parse(result.Version);

                bool hasUpdate = serverVersion > currentVersion;

                return (hasUpdate, result);
            }
            catch (Exception)
            {
                return (false, null);
            }
        }

        public async Task OpenDownloadPageAsync(string url)
        {
            await Browser.Default.OpenAsync(url, BrowserLaunchMode.External);
        }
    }
}
