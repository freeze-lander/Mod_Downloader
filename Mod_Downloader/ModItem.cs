using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mod_Downloader
{
    public class ModItem
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconUrl { get; set; } = string.Empty;
        public string GameVersion { get; set; } = string.Empty;
        public string Loader { get; set; } = string.Empty;
        public string? DownloadUrl { get; set; }
        public string? FileName { get; set; } // Added this
        public bool IsDependency { get; set; } = false; // Added this
    }

    public class ModrinthSearchResponse
    {
        [JsonPropertyName("hits")]
        public List<ModrinthSearchResult> Hits { get; set; } = new();
    }

    public class ModrinthSearchResult
    {
        [JsonPropertyName("project_id")]
        public string ProjectId { get; set; } = string.Empty;
        [JsonPropertyName("slug")]
        public string Slug { get; set; } = string.Empty;
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
        [JsonPropertyName("icon_url")]
        public string IconUrl { get; set; } = string.Empty;
    }

    public class ModrinthVersion
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        [JsonPropertyName("project_id")]
        public string ProjectId { get; set; } = string.Empty;
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("game_versions")] // Crucial for filtering
        public List<string> GameVersions { get; set; } = new();

        [JsonPropertyName("loaders")] // Crucial for filtering
        public List<string> Loaders { get; set; } = new();

        [JsonPropertyName("files")]
        public List<ModrinthFile> Files { get; set; } = new();

        [JsonPropertyName("dependencies")]
        public List<ModrinthDependency> Dependencies { get; set; } = new();
    }

    public class ModrinthFile
    {
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;
        [JsonPropertyName("filename")]
        public string Filename { get; set; } = string.Empty;
        [JsonPropertyName("primary")]
        public bool Primary { get; set; }
    }

    public class ModrinthDependency
    {
        [JsonPropertyName("version_id")]
        public string? VersionId { get; set; }
        [JsonPropertyName("project_id")]
        public string? ProjectId { get; set; }
        [JsonPropertyName("dependency_type")]
        public string DependencyType { get; set; } = string.Empty;
    }

    public class ModrinthProject
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;
    }
}