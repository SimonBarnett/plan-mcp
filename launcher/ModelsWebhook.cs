using System.Text.Json;

namespace PlanAgent;

static class ModelsWebhook
{
    internal static bool TryFillMissing(ref string model, ref string context, ref string effort, string agentName)
    {
        if (model.Length > 0 && context.Length > 0 && effort.Length > 0) return true;
        string url = ResolveUrl();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        string body = http.GetStringAsync(url).GetAwaiter().GetResult();
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("agents", out JsonElement agents) || agents.ValueKind != JsonValueKind.Array)
            return false;
        foreach (JsonElement row in agents.EnumerateArray())
        {
            string name = Str(row, "agent");
            if (name.Length == 0) name = Str(row, "id");
            if (!string.Equals(name, agentName, StringComparison.OrdinalIgnoreCase)) continue;
            if (model.Length == 0) model = Str(row, "model");
            if (context.Length == 0) context = Str(row, "context");
            if (effort.Length == 0) effort = Str(row, "effort");
            return model.Length > 0;
        }
        return false;
    }

    static string ResolveUrl()
    {
        string env = (Environment.GetEnvironmentVariable("BOB_MODELS_URL") ?? "").Trim();
        if (env.Length > 0) return env;
        string digest = (Environment.GetEnvironmentVariable("BOB_DIGEST_URL") ?? "").Trim();
        if (digest.Length == 0)
            digest = (Environment.GetEnvironmentVariable("BOB_DIGEST_REPORT_URL") ?? "").Trim();
        if (digest.Length == 0) return "https://bob.ntsa.uk/bob/v1/models";
        try
        {
            var u = new Uri(digest);
            return u.GetLeftPart(UriPartial.Authority).TrimEnd('/') + "/bob/v1/models";
        }
        catch
        {
            return "https://bob.ntsa.uk/bob/v1/models";
        }
    }

    static string Str(JsonElement row, string name)
    {
        if (!row.TryGetProperty(name, out JsonElement v)) return "";
        return v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";
    }
}
