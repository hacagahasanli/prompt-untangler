using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PromptUntangler;

/// Everything without a window: the rules, what is kept away from the model, and the Claude process.
/// Mirrors Sources/Shield.swift and Sources/Engine.swift.
public sealed class Failure(string message) : Exception(message);

/// The prompt lives in one place, Sources/Rules.swift. It is embedded at build time and read from there.
public static class Rules
{
    public static string For(string language) => From(Source(), language);
    public static string Source()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Rules.swift")!;
        return new StreamReader(s, Encoding.UTF8).ReadToEnd().Replace("\r\n", "\n");
    }

    public static string From(string swift, string language)
    {
        var prompt = Regex.Match(swift, "\"\"\"\n([\\s\\S]*?)\n\"\"\"");
        var rule = Regex.Match(swift, language == "en" ? "^\\s*\\? \"(.*)\"$" : "^\\s*: \"(.*)\"$", RegexOptions.Multiline);
        if (!prompt.Success || !rule.Success || !prompt.Groups[1].Value.Contains("LANGUAGE_RULE")) throw new Failure("Rules.swift has changed shape.");
        return prompt.Groups[1].Value.Replace("LANGUAGE_RULE", rule.Groups[1].Value);
    }
}

/// The user's line of work, read from the same file as the rules.
public sealed record Category(string Id, string Name, string Key, string Guide, string Ideas)
{
    private static readonly string Swift = Rules.Source(), Limits = Part("fieldRule"), StrongLimits = Part("strongFieldRule");
    public static readonly IReadOnlyList<Category> All = Regex.Matches(Swift, "Category\\(id: \"(\\w+)\", name: \"(\\w+)\", key: \"(\\w?)\", guide: \"\"\"\n([\\s\\S]*?)\n\"\"\", ideas: \"\"\"\n([\\s\\S]*?)\n\"\"\"")
        .Select(m => new Category(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value.Trim(), m.Groups[5].Value)).ToList();
    public static Category Named(string? id) => All.FirstOrDefault(c => c.Id == id) ?? All[0];
    internal static string Part(string name) => Regex.Match(Swift, $"let {name} = \"\"\"\n([\\s\\S]*?)\n\"\"\"") is { Success: true } m ? m.Groups[1].Value : throw new Failure("Rules.swift has changed shape.");

    public bool IsAuto => Id == "auto";
    /// The one-word answer to sortQuestion. Anything unexpected is General: no field is better than a wrong one.
    public static Category Sorted(string answer)
    {
        var word = new string(answer.ToLowerInvariant().TakeWhile(c => !char.IsWhiteSpace(c)).Where(char.IsLetter).ToArray());
        return All.FirstOrDefault(c => c.Id == word && !c.IsAuto) ?? Named("general");
    }
    /// The toolbox this category brings along above Fix, by the table in Rules.swift.
    public string? Craft => Regex.Match(Swift, $"\"{Id}\": (\\w+Craft)\\b") is { Success: true } m ? Part(m.Groups[1].Value) : null;

    /// What goes in front of the draft.
    public string Field(Strength s) => Guide.Length == 0 ? "" : $"<field name=\"{Name}\">\n{Guide}\n\n{(s.Guide.Length == 0 ? Limits : StrongLimits)}\n</field>\n\n";
}

/// How far the result goes beyond the draft: the slider. The first one, the default, sends nothing.
public sealed record Strength(string Id, string Name, string Hint, string Guide)
{
    public static readonly IReadOnlyList<Strength> All = Regex.Matches(Rules.Source(), "Strength\\(id: \"(\\w+)\", name: \"(\\w+)\", hint: \"([^\"]+)\", guide: \"\"\"\n([\\s\\S]*?)\n\"\"\"")
        .Select(m => new Strength(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value.Trim())).ToList();
    public static Strength Named(string? id) => All.FirstOrDefault(s => s.Id == id) ?? All[0];
    private static readonly string Always = Category.Part("strengthRule");

    public string Block(Category c) => Guide.Length == 0 ? "" : $"<strength name=\"{Name}\">\n{Guide}{(Id == "invent" ? "\n\nWhat an idea is worth here\n" + c.Ideas : "")}{(c.Craft is { } craft ? "\n\nThe craft\n" + craft : "")}\n\n{Always}\n</strength>\n\n";
}

/// Keeps secrets out of what is sent, and keeps blocks the model must not touch intact.
public static class Shield
{
    private const RegexOptions I = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly (Regex Rx, int Group)[] Secrets =
    [
        (new(@"-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?(?:-----END [A-Z ]*PRIVATE KEY-----|$)"), 0),
        (new(@"\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}(?:\.[A-Za-z0-9_-]*)?"), 0),
        (new(@"\b(?:sk|pk|rk)[-_][A-Za-z0-9_-]{16,}|\bgh[pousr]_[A-Za-z0-9]{20,}|\bgithub_pat_[A-Za-z0-9_]{20,}|\bglpat-[A-Za-z0-9_-]{16,}|\b(?:AKIA|ASIA)[A-Z0-9]{16}\b|\bxox[a-z]-[A-Za-z0-9-]{10,}|\bAIza[A-Za-z0-9_-]{30,}|\bGOCSPX-[A-Za-z0-9_-]{10,}"), 0),
        (new(@"://[^\s/:@]+:([^\s/@]+)@"), 1),
        (new(@"\bBearer\s+([A-Za-z0-9._~+/=-]{12,})", I), 1),
        // PASSWORD=..., "smtp_password": "...", api key: ...
        (new("""[\w-]*(?:passwo?r?d|passwd|parol|şifrə|sifre|secret|token|api[_-]?key|access[_-]?key|private[_-]?key|credential)[\w-]*["'`]?\s*(?:[:=]|=>)\s*("[^"\n]{4,}"|'[^'\n]{4,}'|[^\s"',;]{4,})""", I), 1),
        // Long mixed random-looking strings.
        (new(@"(?<![\w/.-])(?=[A-Za-z0-9+_-]*[0-9])(?=[A-Za-z0-9+_-]*[a-z])(?=[A-Za-z0-9+_-]*[A-Z])[A-Za-z0-9+_-]{32,}={0,2}(?![\w/.-])"), 0),
    ];
    private static readonly Regex[] Blocks = [new(@"<pasted_content[^>]*>[\s\S]*?</pasted_content[^>]*>"), new(@"```[\s\S]*?```")];

    public sealed record Sealed(string Text, List<string> Parts, List<string> Notes);

    private static string Redact(string s)
    {
        foreach (var (rx, g) in Secrets)
            foreach (var m in rx.Matches(s).Reverse()) s = s.Remove(m.Groups[g].Index, m.Groups[g].Length).Insert(m.Groups[g].Index, "[hidden]");
        return s;
    }

    /// Swaps long blocks and secrets for ⟦n⟧ so the model can place them but not see or change them.
    public static Sealed Seal(string s)
    {
        List<string> parts = [], notes = [];
        bool Swap(Group g, Func<string, string> note)
        {
            if (g.Value.Contains('⟦')) return false;
            parts.Add(g.Value);
            notes.Add($"⟦{parts.Count}⟧ = {note(g.Value)}");
            s = s.Remove(g.Index, g.Length).Insert(g.Index, $"⟦{parts.Count}⟧");
            return true;
        }
        foreach (var rx in Blocks)
            while (rx.Match(s) is { Success: true } m && Swap(m.Groups[0], x => "pasted block, starts with: " + Redact(x[..Math.Min(400, x.Length)]))) { }
        foreach (var (rx, g) in Secrets)
            foreach (var m in rx.Matches(s).Reverse()) Swap(m.Groups[g], _ => "a secret value");
        return new(s, parts, notes);
    }

    /// Puts the hidden parts back. Returns null if the model lost, repeated or invented one.
    public static string? Unseal(string s, Sealed hidden)
    {
        for (var i = 1; i <= hidden.Parts.Count; i++) if (s.Split($"⟦{i}⟧").Length != 2) return null;
        for (var i = hidden.Parts.Count; i >= 1; i--) s = s.Replace($"⟦{i}⟧", hidden.Parts[i - 1]);
        return s;
    }

    /// Links, @mentions and a leading /command that were in the draft but are gone from the result.
    public static List<string> Missing(string draft, string result)
    {
        var must = Regex.Matches(draft, "https?://[^\\s<>\"'⟦⟧]+").Concat(Regex.Matches(draft, @"(?<=^|\s)@[\w./-]+")).Select(m => m.Value).ToList();
        if (Regex.Match(draft, @"^\s*(/[\w:-]+)(?=\s|$)") is { Success: true } c) must.Add(c.Groups[1].Value);
        return must.Select(m => m.Trim(".,;:!?)".ToCharArray())).Where(m => !result.Contains(m, StringComparison.Ordinal)).ToList();
    }
}

/// One `claude` process, started ahead of time and used once. Uses the login Claude Code already has.
public sealed class Worker
{
    public const string Model = "claude-opus-5-6";
    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PromptUntangler");
    public readonly DateTime Born = DateTime.UtcNow;
    private readonly Process process;
    private volatile TaskCompletionSource<string> done = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly StringBuilder text = new();
    private volatile Action<string>? onText;

    public static string? Find()
    {
        if (Environment.GetEnvironmentVariable("UNTANGLER_CLAUDE") is { Length: > 0 } chosen) return chosen; // tests
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var npm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm");
        var folders = new[] { Path.Combine(home, ".local", "bin"), npm }.Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
        string[] names = OperatingSystem.IsWindows() ? ["claude.exe", "claude.cmd"] : ["claude"];
        foreach (var name in names) foreach (var f in folders) { var p = Path.Combine(f.Trim('"'), name); if (File.Exists(p)) return p; }
        return null;
    }

    public Worker(string language)
    {
        var bin = Find() ?? throw new Failure("Claude Code was not found (the claude command).");
        Directory.CreateDirectory(Folder);
        // A file, because a command line that goes through claude.cmd cannot carry line breaks.
        var rules = Path.Combine(Folder, $"rules-{language}.txt");
        var wanted = Rules.For(language);
        if (!File.Exists(rules) || File.ReadAllText(rules) != wanted) File.WriteAllText(rules, wanted);
        var utf8 = new UTF8Encoding(false);
        var info = new ProcessStartInfo(bin)
        {
            WorkingDirectory = Folder, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = utf8, StandardOutputEncoding = utf8, StandardErrorEncoding = utf8,
        };
        // No settings, no hooks, nothing saved. No tools: it can only turn text into text.
        foreach (var a in new[] { "-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--model", Model, "--effort", "low",
                     "--strict-mcp-config", "--setting-sources", "", "--no-session-persistence", "--disable-slash-commands",
                     "--include-partial-messages", "--system-prompt-file", rules, "--tools", "" }) info.ArgumentList.Add(a);
        foreach (var k in info.Environment.Keys.Where(k => Regex.IsMatch(k, "^(CLAUDE|ANTHROPIC)", RegexOptions.IgnoreCase) && k != "CLAUDE_CODE_GIT_BASH_PATH").ToList()) info.Environment.Remove(k);
        process = Process.Start(info) ?? throw new Failure("claude did not start.");
        process.ErrorDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        _ = Task.Run(Read);
    }

    public bool Ready => !process.HasExited && DateTime.UtcNow - Born < TimeSpan.FromMinutes(30);

    /// `more`: another message follows, so the process stays.
    public async Task<string> Ask(string message, Action<string> onText, bool more = false)
    {
        if (done.Task.IsCompletedSuccessfully) { text.Clear(); done = new(TaskCreationOptions.RunContinuationsAsynchronously); }
        this.onText = onText;
        try
        {
            await process.StandardInput.WriteAsync(JsonSerializer.Serialize(new { type = "user", message = new { role = "user", content = message } }) + "\n");
            await process.StandardInput.FlushAsync();
        }
        catch (IOException) { done.TrySetException(new Failure("The Claude process has closed, try again.")); }
        try { return await done.Task.WaitAsync(TimeSpan.FromSeconds(60)); }
        catch (TimeoutException) { throw new Failure("Claude did not answer in time. Check your connection."); }
        finally { this.onText = null; if (!more) Stop(); }
    }

    public void Stop() { try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException) { } }

    private async Task Read()
    {
        try { while (await process.StandardOutput.ReadLineAsync() is { } line) Feed(line); } catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { }
        done.TrySetException(new Failure("Claude stopped without an answer. Run `claude` in a terminal and check that you are signed in."));
        _ = done.Task.Exception; // a spare that is never asked must not raise an unobserved error
    }

    private void Feed(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var j = doc.RootElement;
            var type = j.TryGetProperty("type", out var t) ? t.GetString() : null;
            if (type == "stream_event")
            {
                if (j.TryGetProperty("event", out var e) && e.TryGetProperty("delta", out var d) && d.TryGetProperty("text", out var x)) { text.Append(x.GetString()); onText?.Invoke(text.ToString()); }
            }
            else if (type == "result")
            {
                var r = j.TryGetProperty("result", out var v) ? v.GetString() ?? "" : "";
                if (r.Length == 0 || (j.TryGetProperty("is_error", out var bad) && bad.ValueKind == JsonValueKind.True))
                    done.TrySetException(new Failure("Claude error: " + (r.Length == 0 ? "empty answer" : r)));
                else done.TrySetResult(r);
            }
        }
        catch (JsonException) { }
    }
}

public sealed class Engine
{
    public string Language = "same";
    private readonly object gate = new();
    private Worker? spare, active;

    public void Warm()
    {
        lock (gate)
        {
            if (spare?.Ready == true) return;
            spare?.Stop();
            try { spare = new Worker(Language); } catch (Exception e) when (e is Failure or IOException or System.ComponentModel.Win32Exception) { spare = null; }
        }
    }
    public void Reset() { lock (gate) { spare?.Stop(); spare = null; } Warm(); }
    public void Cancel() { lock (gate) { active?.Stop(); active = null; } }
    public void Shutdown() { lock (gate) { spare?.Stop(); spare = null; } Cancel(); }

    public static string Message(Shield.Sealed hidden, string language, Category category, Strength strength) =>
        category.Field(strength) + (hidden.Notes.Count > 0 ? $"<hidden>\n{string.Join("\n", hidden.Notes)}\n</hidden>\n\n" : "")
        + strength.Block(category) + $"<draft>\n{hidden.Text}\n</draft>\n\nWrite the master prompt for this draft. Output only that message." + (language == "en" ? " Write it in English." : "");

    public static string Sorting(Shield.Sealed hidden) => Category.Part("sortQuestion") + $"\n\n<draft>\n{hidden.Text}\n</draft>";

    /// The draft becomes a master prompt. With Auto, `onSort` hears which category it turned out to be.
    public async Task<string> Write(string draft, Category category, Strength strength, Action<string> onText, Action<Category>? onSort = null, CancellationToken stop = default)
    {
        draft = draft.Replace("\r\n", "\n").Trim();
        if (draft.Length < 2) throw new Failure("There is no text.");
        var hidden = Shield.Seal(draft);
        if (hidden.Text.Length > 20_000) throw new Failure("The text is too long (over 20,000 characters).");
        var extra = "";
        for (var i = 0; i < 2; i++)
        {
            Worker worker;
            lock (gate)
            {
                stop.ThrowIfCancellationRequested();
                worker = spare?.Ready == true ? spare : new Worker(Language);
                spare = null; active = worker;
            }
            if (category.IsAuto)
            {
                try { category = Category.Sorted(await worker.Ask(Sorting(hidden), _ => { }, true)); }
                catch { worker.Stop(); throw; }
                onSort?.Invoke(category);
            }
            var body = (await worker.Ask(Message(hidden, Language, category, strength) + extra, onText)).Trim();
            var lost = Shield.Missing(hidden.Text, body);
            if (lost.Count == 0 && Shield.Unseal(body, hidden) is { } whole) return whole;
            extra = "\n\nImportant: keep each of these exactly once: " + string.Join(", ", lost.Concat(hidden.Parts.Select((_, n) => $"⟦{n + 1}⟧")));
        }
        throw new Failure("The rewrite lost a link or some code, so I left your text alone.");
    }
}
