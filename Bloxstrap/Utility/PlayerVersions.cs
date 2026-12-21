namespace Bloxstrap.Utility;

internal static class PlayerVersions
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 65536 };

    public static bool Valid(string? id) => id != null && Regex.IsMatch(id, @"\Aversion-[a-f0-9]{16}\z");

    public static async Task<string?> Fetch(bool previous)
    {
        try
        {
            var route = previous ? "past" : "current";
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://weao.xyz/api/versions/{route}");
            request.Headers.UserAgent.ParseAdd("WEAO-3PService");
            using var response = await Client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            foreach (var field in json.RootElement.EnumerateObject())
                if (field.Name.Equals("Windows", StringComparison.OrdinalIgnoreCase) && Valid(field.Value.GetString()))
                    return field.Value.GetString();
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            App.Logger.WriteLine("PlayerVersions", e.Message);
        }
        return null;
    }
}
