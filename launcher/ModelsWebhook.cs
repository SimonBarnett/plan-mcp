namespace PlanAgent;

static class ModelsWebhook
{
    internal static Bobiverse.AgentBase.BaseAgent? Last { get; private set; }

    internal static bool TryFillMissing(ref string model, ref string context, ref string effort, string agentName)
    {
        Last = Bobiverse.AgentBase.BaseAgent.Load(agentName);
        if (Last == null) return false;
        if (model.Length == 0) model = Last.Model;
        if (context.Length == 0) context = Last.Context;
        if (effort.Length == 0) effort = Last.Effort;
        return model.Length > 0;
    }

    internal static string Brief(string fallback)
    {
        if (Last?.EnabledMcps == null) return fallback;
        string hosts = Last.HostsSentence();
        if (hosts.Length == 0) hosts = "none";
        return fallback.Replace("https://plan.ntsa.uk/mcp", hosts);
    }
}
