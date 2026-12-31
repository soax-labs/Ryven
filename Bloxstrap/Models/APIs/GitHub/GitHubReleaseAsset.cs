public class GithubReleaseAsset
{
    [JsonPropertyName("browser_download_url")]
    public string BrowserDownloadUrl { get; set; } = null!;

    [JsonPropertyName("digest")]
    public string? Digest { get; set; }

    public bool Matches(string path)
    {
        if (Digest?.Length != 71 || !Digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            return false;
        using var file = File.OpenRead(path);
        return Digest[7..].Equals(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file)), StringComparison.OrdinalIgnoreCase);
    }

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;
}