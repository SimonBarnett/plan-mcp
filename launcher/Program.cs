// Plan Agent launcher - starts a Plan seat from the vendored plan-agent tree
// (AGENTS.md + .grok/skills). Mirrors PriorityAgent.exe shape (versioning,
// self-contained single-file, --version / --smoke / --dry-run / --help) without
// Priority ERP/WCF/customer complexity. No code dependency on priority-mcp.
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PlanAgent;

static class Program
{
    static bool DryRun, Smoke;
    static string? RootOverride = Environment.GetEnvironmentVariable(PlanRoot.EnvName);
    static string Model = "";
    static string Context = "";
    static string Effort = "";

    // Same banner rule as PriorityAgent FR #267: InformationalVersion X.Y.Z(+sha).
    internal static string LauncherBannerVersion()
    {
        var info = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            var core = info.Split('+')[0].Trim();
            if (Regex.IsMatch(core, @"^\d+\.\d+\.\d+"))
                return core;
        }
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    internal static string LauncherInformationalVersion()
    {
        var info = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info)) return info.Trim();
        return LauncherBannerVersion();
    }

    static void Log(string line)
    {
        try
        {
            string path = @"C:\ai\bob\run\plan-agent.log";
            Directory.CreateDirectory(@"C:\ai\bob\run");
            File.AppendAllText(path, DateTime.UtcNow.ToString("o") + " " + line + Environment.NewLine);
        }
        catch { }
    }

    static int Main(string[] args)
    {
        Log("exe=" + Environment.ProcessPath);
        Log("start args=" + string.Join(" ", args));
        Log("grok_config=" + (Environment.GetEnvironmentVariable("GROK_CONFIG") ?? ""));
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log("unhandled " + e.ExceptionObject);
        };
        try
        {
            int code = Run(args);
            Log("exit code=" + code);
            return code;
        }
        catch (Exception ex)
        {
            Log("fatal " + ex);
            Console.Error.WriteLine("FATAL: " + ex);
            return 1;
        }
    }

    static int Run(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{a} needs a value");
            switch (a)
            {
                case "--version":
                case "-V":
                    Console.WriteLine(LauncherInformationalVersion());
                    return 0;
                case "--dry-run": DryRun = true; break;
                case "--smoke": Smoke = true; break;
                case "--root": RootOverride = Next(); break;
                case "--model": Model = Next().Trim(); break;
                case "--context": Context = Next().Trim(); break;
                case "--effort": Effort = Next().Trim(); break;
                case "-h":
                case "--help":
                case "/?":
                    Help();
                    return 0;
                default:
                    Console.Error.WriteLine($"Unknown argument: {a}");
                    Help();
                    return 2;
            }
        }

        // Single-file publish: Assembly.Location is empty; prefer ProcessPath then BaseDirectory.
        string exePath = Environment.ProcessPath ?? AppContext.BaseDirectory;
        string exeDir = Path.GetDirectoryName(Path.GetFullPath(exePath)) ?? AppContext.BaseDirectory;
        string cwd = Directory.GetCurrentDirectory();

        Console.WriteLine(
            $"Plan Agent launcher {LauncherBannerVersion()}"
            + (DryRun ? "  [DRY RUN]" : "")
            + (Smoke ? "  [SMOKE]" : ""));

        var resolved = PlanRoot.Resolve(RootOverride, exeDir, cwd);
        if (resolved.Root is null)
        {
            Console.Error.WriteLine("FATAL: " + resolved.Detail);
            return 64; // same family as bob-worker plan folder missing
        }

        string root = resolved.Root;
        string agents = PlanRoot.AgentsPath(root);
        string skills = PlanRoot.SkillsPath(root);
        Console.WriteLine($"plan-agent root: {root}");
        Console.WriteLine($"AGENTS.md: {agents}");
        Console.WriteLine($"skills: {skills}");

        if (!File.Exists(agents) || !Directory.Exists(skills))
        {
            Console.Error.WriteLine(
                "FATAL: plan-agent tree incomplete (AGENTS.md or .grok/skills missing) at " + root);
            return 64;
        }

        int skillCount = Directory.GetDirectories(skills).Length;
        Console.WriteLine($"skills folders: {skillCount}");
        if (skillCount < 1)
        {
            Console.Error.WriteLine("FATAL: .grok/skills has no skill folders.");
            return 64;
        }

        if (Smoke)
        {
            Console.WriteLine("SMOKE OK: found AGENTS.md and .grok/skills.");
            return 0;
        }

        try
        {
            using var stop = new CancellationTokenSource();
            var spin = new Thread(() =>
            {
                int i = 0;
                char[] frames = ['|', '/', '-', '\\'];
                while (!stop.IsCancellationRequested)
                {
                    WriteSpinFrame("models", frames[i++ % frames.Length]);
                    Thread.Sleep(80);
                }
            }) { IsBackground = true };
            spin.Start();
            try { ModelsWebhook.TryFillMissing(ref Model, ref Context, ref Effort, "Plan"); }
            finally
            {
                stop.Cancel();
                if (spin.IsAlive) spin.Join(TimeSpan.FromSeconds(1));
                try { Console.Write("\r          \r"); } catch { }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("models webhook: " + ex.Message);
        }
        PrintMcps(ModelsWebhook.Last);
        Console.WriteLine($"settings model={Model} context={Context} effort={Effort} source=models-webhook");
        if (Model.Length == 0)
        {
            Console.Error.WriteLine("FATAL: Weights has no Plan model (GET /bob/v1/models).");
            return 3;
        }
        string effort = Effort.ToLowerInvariant();
        if (effort != "low" && effort != "medium" && effort != "high") effort = "";
        int contextTokens = ContextTokens(Context);
        if (contextTokens > 0)
            Console.WriteLine("context-passed: context_window=" + contextTokens + " via=GROK_CONFIG");

        string? grok = FindGrok();
        if (grok is null)
        {
            string msg = "No grok CLI found (looked under %USERPROFILE%\\.grok\\bin and PATH). "
                + "Install Grok Build, or use bob-worker.exe --mode plan.";
            if (DryRun)
            {
                Console.WriteLine("Dry run: would start grok with --cwd " + root);
                Console.WriteLine("Dry run: " + msg);
                return 0;
            }
            Console.Error.WriteLine("FATAL: " + msg);
            return 4;
        }

        EnsureMcps(grok, ModelsWebhook.Last);

        var sessionId = Guid.NewGuid().ToString("D");
        string grokArgs = BuildGrokArguments(root, sessionId, Model, effort, ModelsWebhook.Brief(OpeningBrief));

        Console.WriteLine($"cli: {grok}");
        Console.WriteLine($"session: {sessionId}");
        if (DryRun)
        {
            Console.WriteLine("Dry run: agent not started.");
            Console.WriteLine("Would run: " + grok + " " + grokArgs);
            return 0;
        }

        // The version on this line is the plan-v tag stamped at publish (not the csproj 1.0.0 placeholder).
        // The tray keeps the LocalSystem environment (USERNAME=MACHINE$, USERPROFILE=systemprofile)
        // even when the token is the interactive user. Grok then cannot read the policy lock there.
        UseInteractiveProfile();
        // Grok creates this directory itself and fails with os error 183 if it already exists.
        string runtime = Path.Combine(@"C:\ai\bob\run\grok-host", sessionId);
        Directory.CreateDirectory(Path.GetDirectoryName(runtime)!);
        Environment.SetEnvironmentVariable("GROK_AGENT_HOST_RUNTIME_DIR", runtime);
        Log("runtime=" + runtime);
        return StartGrokSameConsole(grok, root, sessionId, Model, effort, ModelsWebhook.Brief(OpeningBrief));
    }

    static void EnsureMcps(string grok, Bobiverse.AgentBase.BaseAgent? row)
    {
        var ids = row?.EnabledMcps;
        if (ids == null) return;
        foreach (string id in ids)
        {
            if (!Bobiverse.AgentBase.BaseAgent.TryEndpoint(id, row?.McpInfoUrls, out string name, out string? url))
                continue;
            if (DryRun)
            {
                Console.WriteLine("would run: grok mcp add --transport http " + name + " " + url);
                continue;
            }
            var (rc, output, _) = Spin("mcp " + name, () => RunCaptured(grok, "mcp", "list"));
            if (rc == 0 && output.Contains(url, StringComparison.OrdinalIgnoreCase))
                continue;
            Spin("mcp " + name, () => RunCaptured(grok, "mcp", "add", "--transport", "http", name, url));
        }
    }

    static (int rc, string stdout, string stderr) RunCaptured(string exe, params string[] args)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        foreach (string a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi);
        if (p == null) return (1, "", "did not start");
        var so = p.StandardOutput.ReadToEndAsync();
        var se = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(120_000))
        {
            try { p.Kill(entireProcessTree: true); } catch { }
            return (-1, "", "timeout");
        }
        string stdout = "";
        string stderr = "";
        try { stdout = so.Result; } catch { }
        try { stderr = se.Result; } catch { }
        return (p.ExitCode, stdout, stderr);
    }

    static readonly char[] SpinFrames = ['|', '/', '-', '\\'];

    static void WriteSpinFrame(string label, char frame)
    {
        string text = label + " " + frame;
        try
        {
            if (Console.IsOutputRedirected)
                Console.WriteLine(text);
            else
                Console.Write("\r" + text);
        }
        catch { }
        try { Console.Title = "Plan Agent " + text; } catch { }
    }

    static T Spin<T>(string label, Func<T> work)
    {
        using var stop = new CancellationTokenSource();
        var spin = new Thread(() =>
        {
            int i = 0;
            while (!stop.IsCancellationRequested)
            {
                WriteSpinFrame(label, SpinFrames[i++ % SpinFrames.Length]);
                Thread.Sleep(80);
            }
        }) { IsBackground = true };
        spin.Start();
        try { return work(); }
        finally
        {
            stop.Cancel();
            if (spin.IsAlive) spin.Join(TimeSpan.FromSeconds(1));
            try { Console.Write("\r" + new string(' ', label.Length + 4) + "\r"); } catch { }
        }
    }

    static void PrintMcps(Bobiverse.AgentBase.BaseAgent? row)
    {
        var ids = row?.EnabledMcps;
        if (ids == null || ids.Count == 0)
        {
            Console.WriteLine("MCP none");
            return;
        }
        foreach (string id in ids)
        {
            string url = Bobiverse.AgentBase.BaseAgent.TryEndpoint(id, row?.McpInfoUrls, out _, out string? host) ? host : "";
            Console.WriteLine("MCP " + id + (url.Length == 0 ? "" : " " + url));
        }
    }

    // Grok stays on the console that started PlanAgent. No second window.
    static int StartGrokSameConsole(string grok, string workDir, string sessionId, string model, string effort, string brief)
    {
        var psi = new ProcessStartInfo(grok)
        {
            UseShellExecute = false,
            CreateNoWindow = false,
            WorkingDirectory = workDir,
        };
        foreach (string arg in new[] { "--no-auto-update", "--no-alt-screen", "--cwd", workDir, "--permission-mode", "plan", "--session-id", sessionId, "--model", model })
            psi.ArgumentList.Add(arg);
        if (effort.Length > 0)
        {
            psi.ArgumentList.Add("--reasoning-effort");
            psi.ArgumentList.Add(effort);
        }
        psi.ArgumentList.Add(brief);
        ApplyGrokContext(psi, model, Context, effort);
        string label = "Starting Plan agent " + LauncherInformationalVersion();
        int cursor = -1;
        try { if (!Console.IsOutputRedirected) cursor = Console.CursorTop; } catch { }
        using var stop = new CancellationTokenSource();
        var spin = new Thread(() =>
        {
            int i = 0;
            while (!stop.IsCancellationRequested)
            {
                WriteSpinFrame(label, SpinFrames[i++ % SpinFrames.Length]);
                if (cursor >= 0)
                {
                    try { if (Console.CursorTop != cursor) break; } catch { }
                }
                Thread.Sleep(80);
            }
        }) { IsBackground = true };
        spin.Start();
        using var p = Process.Start(psi);
        if (p == null)
        {
            stop.Cancel();
            Console.Error.WriteLine("FATAL: grok did not start");
            return 6;
        }
        Log("grok pid=" + p.Id + " session=" + sessionId + " via=same-console");
        while (!p.WaitForExit(80))
        {
            if (cursor >= 0)
            {
                try { if (Console.CursorTop != cursor) break; } catch { }
            }
        }
        stop.Cancel();
        if (spin.IsAlive) spin.Join(TimeSpan.FromSeconds(1));
        if (!p.HasExited) p.WaitForExit();
        Log("grok exit=" + p.ExitCode + " session=" + sessionId);
        return p.ExitCode;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr hObject);

    static void UseInteractiveProfile()
    {
        string profile = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
        string user = Environment.GetEnvironmentVariable("USERNAME") ?? "";
        bool systemEnv = profile.IndexOf("systemprofile", StringComparison.OrdinalIgnoreCase) >= 0
            || user.EndsWith("$", StringComparison.Ordinal);
        if (!systemEnv) return;
        string? interactive = FindInteractiveProfile();
        if (string.IsNullOrEmpty(interactive))
        {
            Log("user-profile=system-env-no-interactive");
            return;
        }
        string root = Path.GetPathRoot(interactive) ?? "C:\\";
        string homePath = interactive.Substring(root.TrimEnd('\\').Length);
        if (!homePath.StartsWith("\\")) homePath = "\\" + homePath;
        Environment.SetEnvironmentVariable("USERPROFILE", interactive);
        Environment.SetEnvironmentVariable("HOME", interactive);
        Environment.SetEnvironmentVariable("HOMEDRIVE", root.TrimEnd('\\'));
        Environment.SetEnvironmentVariable("HOMEPATH", homePath);
        Environment.SetEnvironmentVariable("USERNAME", Path.GetFileName(interactive));
        Log("user-profile=" + interactive);
    }

    static string? FindInteractiveProfile()
    {
        try
        {
            var explorer = Process.GetProcessesByName("explorer").FirstOrDefault(p => p.SessionId == Process.GetCurrentProcess().SessionId);
            if (explorer == null) return null;
            if (!OpenProcessToken(explorer.Handle, 0x0008, out IntPtr token)) return null;
            try
            {
                GetTokenInformation(token, 1, IntPtr.Zero, 0, out uint needed);
                IntPtr buf = Marshal.AllocHGlobal((int)needed);
                try
                {
                    if (!GetTokenInformation(token, 1, buf, needed, out _)) return null;
                    IntPtr sid = Marshal.ReadIntPtr(buf);
                    var account = new System.Security.Principal.SecurityIdentifier(sid);
                    string key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\" + account.Value;
                    using var rk = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(key);
                    return rk?.GetValue("ProfileImagePath") as string;
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
            finally { CloseHandle(token); }
        }
        catch (Exception ex)
        {
            Log("user-profile-error " + ex.Message);
            return null;
        }
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool GetTokenInformation(IntPtr tokenHandle, int tokenInformationClass, IntPtr tokenInformation, uint tokenInformationLength, out uint returnLength);

    // Weights stores 256 and 512 for 256k and 512k. grok has no context argv;
    // model.<id>.context_window in GROK_CONFIG is the per-process window.
    static int ContextTokens(string label)
    {
        if (!int.TryParse((label ?? "").Trim(), out int n) || n <= 0) return 0;
        return n < 1000 ? n * 1000 : n;
    }

    static void ApplyGrokContext(ProcessStartInfo psi, string model, string context, string effort)
    {
        int tokens = ContextTokens(context);
        string mid = (model ?? "").Trim().Replace("\\", "").Replace("\"", "");
        string eff = (effort ?? "").Trim().ToLowerInvariant();
        var servers = new StringBuilder();
        var row = ModelsWebhook.Last;
        if (row?.EnabledMcps != null)
        {
            foreach (string id in row.EnabledMcps)
            {
                if (!Bobiverse.AgentBase.BaseAgent.TryEndpoint(id, row.McpInfoUrls, out string name, out string url))
                    continue;
                if (servers.Length > 0) servers.Append(',');
                servers.Append('"').Append(name.Replace("\"", "")).Append("\":{\"url\":\"")
                    .Append(url.Replace("\"", "")).Append("\"}");
            }
        }
        if ((mid.Length == 0 || tokens <= 0) && servers.Length == 0) return;
        var json = new StringBuilder();
        json.Append('{');
        bool wrote = false;
        if (mid.Length > 0 && tokens > 0)
        {
            json.Append("\"model\":{\"");
            json.Append(mid);
            json.Append("\":{\"context_window\":");
            json.Append(tokens);
            json.Append("}},\"models\":{\"default\":\"");
            json.Append(mid);
            json.Append('"');
            if (eff is "low" or "medium" or "high")
            {
                json.Append(",\"default_reasoning_effort\":\"");
                json.Append(eff);
                json.Append('"');
            }
            json.Append('}');
            wrote = true;
        }
        if (servers.Length > 0)
        {
            if (wrote) json.Append(',');
            json.Append("\"mcp_servers\":{").Append(servers).Append('}');
        }
        json.Append('}');
        psi.Environment["GROK_CONFIG"] = json.ToString();
    }

    static string BuildGrokArguments(string root, string sessionId, string model, string effort, string brief)
    {
        var parts = new List<string>
        {
            "--no-auto-update", "--no-alt-screen",
            "--cwd", QuoteArg(root),
            "--permission-mode", "plan",
            "--session-id", sessionId,
            "--model", QuoteArg(model),
        };
        if (effort.Length > 0)
        {
            parts.Add("--reasoning-effort");
            parts.Add(effort);
        }
        parts.Add(QuoteArg(brief));
        return string.Join(' ', parts);
    }

    static string QuoteArg(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";

    static string? FindGrok()
    {
        string? env = Environment.GetEnvironmentVariable("PLAN_AGENT_GROK");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return Path.GetFullPath(env);

        var candidates = new List<string>();
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(home))
        {
            candidates.Add(Path.Combine(home, ".grok", "bin", "grok.exe"));
            candidates.Add(Path.Combine(home, ".grok", "bin", "agent.exe"));
        }
        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                candidates.Add(Path.Combine(dir, "grok.exe"));
                candidates.Add(Path.Combine(dir, "grok.cmd"));
            }
        }
        foreach (string c in candidates)
        {
            try
            {
                if (File.Exists(c)) return Path.GetFullPath(c);
            }
            catch { /* ignore bad PATH entries */ }
        }
        return null;
    }

    static void Help()
    {
        Console.WriteLine("""
            PlanAgent.exe - Plan agent launcher (plan-mcp FR #153)

            Usage:
              PlanAgent.exe [--root <dir>] [--smoke] [--dry-run]
              PlanAgent.exe --version
              PlanAgent.exe --help

            Options:
              --root <dir>   plan-agent tree (AGENTS.md + .grok/skills). Env: PLAN_AGENT_ROOT
              --smoke        resolve the tree, print paths, exit 0; fail clearly when missing
              --dry-run      resolve + print the grok command; do not start the agent
              --version, -V  print InformationalVersion (X.Y.Z or X.Y.Z+sha)
              --help, -h     this help

            Default (no flags): resolve plan-agent, then start grok in that folder
            with --permission-mode plan, a new session id, and the opening-brief
            prompt (MCP only, one card: new product or FR digest, then type).
            """);
    }

    // Interactive start prompt. The seat must see this before it can open a file.
    internal const string OpeningBrief =
        "You are the Plan agent. Load skills only from connected MCPs, "
        + "https://plan-mcp.ntsa.uk/mcp list_catalog then get_skill visionary. "
        + "Do not read a local git clone, ~/.grok/skills, or any SKILL.md on disk. "
        + "If the catalog is down, stop. Do not fall back to a clone. "
        + "Then ask ONE multiple-choice card and wait: building something new, "
        + "or creating an FR digest. Suggest owner/repo choices only if they chose "
        + "an FR digest. Then let the operator type the brief. "
        + "No further cards until that brief is in. "
        + "After the brief, shape, success, stack, architecture, and HTML mocks "
        + "when there is a UI. "
        + "No vision pack, park, or repo create before the brief. "
        + "Follow the visionary skill from the MCP.";
}
