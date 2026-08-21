using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mod_Downloader
{
    public class ModrinthApiService
    {
        private readonly HttpClient _httpClient;

        public ModrinthApiService()
        {
            _httpClient = new HttpClient { BaseAddress = new Uri("https://api.modrinth.com/v2/") };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "BasketDownloader/1.0 (contact@example.com)");
        }

        public async Task<List<ModItem>> SearchModsAsync(string query, string version, string loader)
        {
            try
            {
                var facets = new List<string>();
                if (!string.IsNullOrWhiteSpace(version) && version != "1.20.1")
                    facets.Add($"[\"versions:{version}\"]");

                if (!string.IsNullOrWhiteSpace(loader) && loader != "Any Loader")
                    facets.Add($"[\"categories:{loader.ToLower()}\"]");

                string facetString = facets.Count > 0 ? $"&facets=[{string.Join(",", facets)}]" : "";
                string url = $"search?query={Uri.EscapeDataString(query)}{facetString}&limit=15";

                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return new List<ModItem>();

                var data = JsonSerializer.Deserialize<ModrinthSearchResponse>(await response.Content.ReadAsStringAsync());
                return data?.Hits.Select(h => new ModItem
                {
                    Id = h.ProjectId,
                    Title = h.Title,
                    Description = h.Description,
                    IconUrl = h.IconUrl,
                    GameVersion = version,
                    Loader = loader
                }).ToList() ?? new List<ModItem>();
            }
            catch { return new List<ModItem>(); }
        }

        public async Task<ModrinthVersion?> GetVersionAsync(string projectId, string version, string loader)
        {
            var response = await _httpClient.GetAsync($"project/{projectId}/version");
            if (!response.IsSuccessStatusCode) return null;

            var versions = JsonSerializer.Deserialize<List<ModrinthVersion>>(await response.Content.ReadAsStringAsync());
            // Filter for exact version and loader compatibility
            return versions?.FirstOrDefault(v =>
                v.GameVersions.Contains(version) &&
                v.Loaders.Contains(loader.ToLower()));
        }
        public async Task<ModrinthProject?> GetProjectAsync(string projectId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"project/{projectId}");
                if (!response.IsSuccessStatusCode) return null;
                return JsonSerializer.Deserialize<ModrinthProject>(await response.Content.ReadAsStringAsync());
            }
            catch { return null; }
        }

        public async Task<byte[]> DownloadFileAsync(string url) => await _httpClient.GetByteArrayAsync(url);
    }
}