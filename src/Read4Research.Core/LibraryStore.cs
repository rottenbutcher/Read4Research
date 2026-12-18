using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Read4Research.Core;

public static class J
{
    public static string S(this JsonNode? n, string key, string fallback = "") => n?[key]?.ToString() ?? fallback;
    public static double N(this JsonNode? n, string key, double fallback = 0) => double.TryParse(n?[key]?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    public static bool B(this JsonNode? n, string key) => n?[key]?.ToString().Equals("true", StringComparison.OrdinalIgnoreCase) == true;
    public static JsonObject Copy(this JsonObject n) => (JsonObject)n.DeepClone();
    public static JsonArray A(this JsonNode n, string key) => n[key] as JsonArray ?? [];
    public static string Importance(JsonObject p) => p.S("importance") is "core" or "normal" or "reference" ? p.S("importance") : p.B("favorite") || p.S("role") == "핵심" ? "core" : p.S("role") is "주변문헌" or "참고" ? "reference" : "normal";
    public static string ImportanceLabel(string v) => v == "core" ? "핵심" : v == "reference" ? "참고" : "일반";
    public static int ImportanceRank(JsonObject p) => Importance(p) == "core" ? 0 : Importance(p) == "normal" ? 1 : 2;
    public static bool Done(JsonObject p) => p.S("status") is "read" or "verified";
    public static string StatusLabel(string s) => s switch { "reading" => "읽는 중", "read" => "읽음", "verified" => "원문 대조 완료", _ => "미독" };
    public static readonly string[] SortKeys = ["recommended", "year-asc", "year-desc", "importance"];
    public static readonly string[] SortLabels = ["직접 정한 순서", "오래된 논문부터", "최신 논문부터", "중요도순 · 핵심 → 일반 → 참고"];
}
public sealed class Library
{
    public JsonObject Catalog { get; }
    public Dictionary<string, JsonObject> Papers { get; } = [];
    // Legacy storage names: chapters = Section, sections = Subsection.
    public Dictionary<string, JsonObject> Chapters { get; } = [];
    public Dictionary<string, JsonObject> Sections { get; } = [];
    public Dictionary<string, JsonObject> Memberships { get; } = [];
    public IReadOnlyList<JsonObject> Events { get; }
    public List<string> Warnings { get; } = [];
    public string Revision { get; }
    public long Clock => Events.Count == 0 ? 0 : (long)Events.Max(e => e.N("clock"));
    public IEnumerable<JsonObject> VisiblePapers => Papers.Values.Where(p => !p.B("archived"));
    public Library(JsonObject catalog, List<JsonObject> events, List<string> warnings)
    {
        Catalog = catalog; Events = events; Warnings = warnings;
        int chapterRank = 0;
        foreach (var c in catalog.A("chapters").OfType<JsonObject>()) { var copy=c.Copy(); if(!copy.ContainsKey("rank"))copy["rank"]=chapterRank; Chapters[c.S("id")]=copy; chapterRank++; }
        foreach (var p in catalog.A("papers").OfType<JsonObject>()) Papers[p.S("id")] = p.Copy();
        foreach (var s in catalog.A("sections").OfType<JsonObject>()) Sections[s.S("id")] = s.Copy();
        foreach (var m in catalog.A("memberships").OfType<JsonObject>()) Memberships[m.S("paperId") + "|" + m.S("sectionId")] = m.Copy();
        foreach (var e in events) Apply(e);
        Revision = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("|", events.Select(e => e.S("id"))))));
    }
    void Apply(JsonObject e)
    {
        var d = e["data"] as JsonObject; if (d == null) return;
        switch (e.S("action"))
        {
            case "chapter.add": if(d["chapter"] is JsonObject c)Chapters.TryAdd(c.S("id"),c.Copy()); break;
            case "chapter.patch": if(Chapters.TryGetValue(d.S("id"),out var cc)&&d["patch"] is JsonObject cp)Merge(cc,cp); break;
            case "paper.add": if (d["paper"] is JsonObject p) Papers.TryAdd(p.S("id"), p.Copy()); break;
            case "paper.patch": if (Papers.TryGetValue(d.S("id"), out var pp) && d["patch"] is JsonObject patch) { Merge(pp, patch); pp["updatedAt"] = e.S("at"); if (patch.ContainsKey("status")) pp["statusAt"] = e.S("at"); } break;
            case "section.add": if (d["section"] is JsonObject s) Sections.TryAdd(s.S("id"), s.Copy()); break;
            case "section.patch": if (Sections.TryGetValue(d.S("id"), out var ss) && d["patch"] is JsonObject sp) Merge(ss, sp); break;
            case "placement": foreach (var m in d.A("changes").OfType<JsonObject>()) { var key = m.S("paperId") + "|" + m.S("sectionId"); if (!Memberships.TryGetValue(key, out var mm)) Memberships[key] = mm = new(); Merge(mm, m); } break;
        }
    }
    static void Merge(JsonObject to, JsonObject from) { foreach (var kv in from) to[kv.Key] = kv.Value?.DeepClone(); }
    public IEnumerable<JsonObject> OrderedChapters => Chapters.Values.OrderBy(c=>c.N("rank")).ThenBy(c=>c.S("id"),StringComparer.Ordinal);
    public IEnumerable<JsonObject> OrderedSections => OrderedChapters.SelectMany(c=>Sections.Values.Where(s=>s.S("chapter")==c.S("id")).OrderBy(s=>s.N("rank")).ThenBy(s=>s.S("id"),StringComparer.Ordinal));
    public string SectionPath(JsonObject s)=>(Chapters.TryGetValue(s.S("chapter"),out var c)?c.S("title")+" / ":"")+s.S("title");
    public List<JsonObject> Members(string sectionId, string? mode = null)
    {
        var items = Memberships.Values.Where(m => m.S("sectionId") == sectionId && m.B("active") && Papers.TryGetValue(m.S("paperId"), out var p) && !p.B("archived"));
        mode ??= Sections.TryGetValue(sectionId, out var s) ? s.S("sortMode", "recommended") : "recommended";
        var ordered = items.OrderBy(m => m.N("rank")).ThenBy(m => m.S("paperId"), StringComparer.Ordinal);
        return mode switch
        {
            "year-asc" => items.OrderBy(m => Papers[m.S("paperId")].N("year") <= 0 ? double.MaxValue : Papers[m.S("paperId")].N("year")).ThenBy(m => m.N("rank")).ThenBy(m => m.S("paperId")).ToList(),
            "year-desc" => items.OrderBy(m => Papers[m.S("paperId")].N("year") <= 0 ? double.MaxValue : -Papers[m.S("paperId")].N("year")).ThenBy(m => m.N("rank")).ThenBy(m => m.S("paperId")).ToList(),
            "importance" => items.OrderBy(m => J.ImportanceRank(Papers[m.S("paperId")])).ThenBy(m => m.N("rank")).ThenBy(m => m.S("paperId")).ToList(),
            _ => ordered.ToList()
        };
    }
}
public sealed class LibraryStore
{
    public string Root { get; }
    public string EventsPath => Path.Combine(Root, "data", "events");
    public JsonObject BaseCatalog { get; }
    readonly object gate = new();
    readonly Dictionary<string, (long ticks, long length, JsonObject value)> cache = [];
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    static readonly HashSet<string> Fields = ["title", "author", "year", "doi", "type", "role", "contribution", "notes", "takeaway", "citationRole", "imageNotes", "favorite", "status", "versions", "archived", "importance"];
    public LibraryStore(string root)
    {
        Root = Path.GetFullPath(root); Directory.CreateDirectory(EventsPath); Directory.CreateDirectory(Path.Combine(Root, "paper_all"));
        var file = Path.Combine(Root, "data", "catalog.json");
        if (!File.Exists(file))
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Read4Research.Seed.json") ?? throw new InvalidOperationException("기본 서재를 찾을 수 없습니다.");
            using var reader = new StreamReader(stream); AtomicText(file, reader.ReadToEnd());
        }
        BaseCatalog = JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8).TrimStart('\uFEFF')) as JsonObject ?? throw new InvalidDataException("서재 정보를 읽을 수 없습니다.");
    }
    public Library Read()
    {
        lock (gate)
        {
            var events = new Dictionary<string, JsonObject>(StringComparer.Ordinal); var warnings = new List<string>();
            foreach (var file in Directory.EnumerateFiles(EventsPath, "*.json").Order(StringComparer.Ordinal))
            {
                try
                {
                    var info = new FileInfo(file);
                    if (!cache.TryGetValue(file, out var c) || c.ticks != info.LastWriteTimeUtc.Ticks || c.length != info.Length)
                    {
                        var e = JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8).TrimStart('\uFEFF')) as JsonObject ?? throw new InvalidDataException();
                        if (!Guid.TryParse(e.S("id"), out _) || e.N("clock") < 1 || e["data"] is not JsonObject) throw new InvalidDataException();
                        c = (info.LastWriteTimeUtc.Ticks, info.Length, e); cache[file] = c;
                    }
                    events.TryAdd(c.value.S("id"), c.value);
                }
                catch { warnings.Add(Path.GetFileName(file)); }
            }
            return new(BaseCatalog, events.Values.OrderBy(e => e.N("clock")).ThenBy(e => e.S("id"), StringComparer.Ordinal).ToList(), warnings);
        }
    }
    public JsonObject Append(string action, JsonObject data)
    {
        lock (gate)
        {
            var library = Read(); Validate(action, data, library);
            var e = new JsonObject { ["id"] = Guid.NewGuid().ToString(), ["clock"] = library.Clock + 1, ["at"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"), ["device"] = Environment.MachineName, ["action"] = action, ["data"] = data.DeepClone() };
            WriteEvent(e); return e;
        }
    }
    void WriteEvent(JsonObject e)
    {
        var name = ((long)e.N("clock")).ToString("D12") + "-" + e.S("id") + ".json";
        AtomicText(Path.Combine(EventsPath, name), e.ToJsonString(JsonOptions), false);
    }
    public static void AtomicText(string file, string content, bool replace = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var tmp = file + "." + Guid.NewGuid().ToString("N") + ".pending";
        using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var bytes = new UTF8Encoding(false).GetBytes(content); stream.Write(bytes); stream.Flush(true);
        }
        try { File.Move(tmp, file, replace); } catch { if (File.Exists(tmp)) File.Delete(tmp); throw; }
    }
    void Validate(string action, JsonObject d, Library lib)
    {
        void Patch(JsonObject patch)
        {
            foreach (var kv in patch)
            {
                if (!Fields.Contains(kv.Key)) throw new InvalidDataException("지원하지 않는 항목입니다.");
                if (kv.Key == "imageNotes")
                {
                    if (kv.Value is not JsonArray images) throw new InvalidDataException("이미지 메모 목록을 확인하세요.");
                    var ids = new HashSet<string>();
                    foreach (var item in images)
                    {
                        if (item is not JsonObject image || !Guid.TryParseExact(image.S("id"), "N", out _) || !ids.Add(image.S("id")) ||
                            image.S("path") != "paper_all/_note_images/" + image.S("id") + ".png" ||
                            image["caption"] is not JsonValue caption || !caption.TryGetValue<string>(out _))
                            throw new InvalidDataException("이미지 메모의 파일과 설명을 확인하세요.");
                        ResolveFile(image.S("path"));
                    }
                }
                if (kv.Key == "importance" && kv.Value?.ToString() is not ("core" or "normal" or "reference")) throw new InvalidDataException("중요도를 확인하세요.");
                if (kv.Key == "status" && kv.Value?.ToString() is not ("unread" or "reading" or "read" or "verified")) throw new InvalidDataException("읽기 상태를 확인하세요.");
                if (kv.Key == "title" && string.IsNullOrWhiteSpace(kv.Value?.ToString())) throw new InvalidDataException("논문 제목이 필요합니다.");
                if (kv.Key == "year" && (patch.N("year") < 0 || patch.N("year") > 2200)) throw new InvalidDataException("출판연도를 확인하세요.");
                if (kv.Key == "versions")
                {
                    if (kv.Value is not JsonArray arr) throw new InvalidDataException("첨부 목록을 확인하세요.");
                    foreach (var v in arr.OfType<JsonObject>()) foreach (var k in new[] { "pdf", "md" }) if (v.S(k) != "") ResolveFile(v.S(k));
                }
            }
        }
        switch (action)
        {
            case "chapter.add":
                if(d["chapter"] is not JsonObject c||string.IsNullOrWhiteSpace(c.S("id"))||string.IsNullOrWhiteSpace(c.S("title"))||lib.Chapters.ContainsKey(c.S("id")))throw new InvalidDataException("Section 이름을 확인하세요."); break;
            case "chapter.patch":
                if(!lib.Chapters.ContainsKey(d.S("id"))||d["patch"] is not JsonObject cp||cp.Any(k=>k.Key!="title")||string.IsNullOrWhiteSpace(cp.S("title")))throw new InvalidDataException("Section 이름을 확인하세요."); break;
            case "paper.add":
                if (d["paper"] is not JsonObject p || !p.S("id").StartsWith("U-") || lib.Papers.ContainsKey(p.S("id")) || string.IsNullOrWhiteSpace(p.S("title"))) throw new InvalidDataException("새 논문 정보를 확인하세요.");
                Patch(new JsonObject(p.Where(k => Fields.Contains(k.Key)).Select(k => KeyValuePair.Create(k.Key, k.Value?.DeepClone())))); break;
            case "paper.patch":
                if (!lib.Papers.ContainsKey(d.S("id")) || d["patch"] is not JsonObject pp) throw new InvalidDataException("문헌을 찾지 못했습니다."); Patch(pp); break;
            case "section.add":
                if (d["section"] is not JsonObject s || string.IsNullOrWhiteSpace(s.S("id")) || string.IsNullOrWhiteSpace(s.S("title")) || lib.Sections.ContainsKey(s.S("id")) || !lib.Chapters.ContainsKey(s.S("chapter"))) throw new InvalidDataException("Subsection 이름과 상위 Section을 확인하세요."); break;
            case "section.patch":
                if (!lib.Sections.ContainsKey(d.S("id")) || d["patch"] is not JsonObject sp || sp.Count==0 || sp.Any(k => k.Key is not ("sortMode" or "title" or "chapter")) || (sp.ContainsKey("sortMode")&&!J.SortKeys.Contains(sp.S("sortMode"))) || (sp.ContainsKey("title")&&string.IsNullOrWhiteSpace(sp.S("title"))) || (sp.ContainsKey("chapter")&&!lib.Chapters.ContainsKey(sp.S("chapter")))) throw new InvalidDataException("Subsection 정보를 확인하세요."); break;
            case "placement":
                if (d["changes"] is not JsonArray changes) throw new InvalidDataException("배치를 확인하세요.");
                foreach (var m in changes.OfType<JsonObject>()) if (!lib.Papers.ContainsKey(m.S("paperId")) || !lib.Sections.ContainsKey(m.S("sectionId")) || !double.IsFinite(m.N("rank"))) throw new InvalidDataException("문헌과 섹션을 확인하세요."); break;
            default: throw new InvalidDataException("지원하지 않는 변경 기록입니다.");
        }
    }
    public void PatchPaper(string id, JsonObject patch) => Append("paper.patch", new() { ["id"] = id, ["patch"] = patch });
    // Assets are immutable and retained when a note is removed, so history stays readable.
    public JsonObject SaveNoteImage(byte[] png)
    {
        if (png.Length > 20 * 1024 * 1024 || png.Length < 8 || !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            throw new InvalidDataException("20MB 이하의 PNG 이미지를 사용하세요.");
        var id = Guid.NewGuid().ToString("N");
        var relative = "paper_all/_note_images/" + id + ".png";
        var destination = ResolveFile(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var pending = destination + ".pending";
        try
        {
            using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(png); stream.Flush(true); }
            File.Move(pending, destination);
        }
        finally { if (File.Exists(pending)) File.Delete(pending); }
        return new JsonObject { ["id"] = id, ["path"] = relative, ["caption"] = "" };
    }
    public string AddChapter(string title)
    {
        var id="C-"+Guid.NewGuid().ToString("N");
        Append("chapter.add",new(){["chapter"]=new JsonObject{["id"]=id,["title"]=title.Trim(),["rank"]=Read().Chapters.Values.Select(c=>c.N("rank")).DefaultIfEmpty(-1).Max()+1}});return id;
    }
    public string AddSection(string parent,string title)
    {
        var id="S-"+Guid.NewGuid().ToString("N");
        Append("section.add",new(){["section"]=new JsonObject{["id"]=id,["chapter"]=parent,["title"]=title.Trim(),["rank"]=Read().Sections.Values.Select(s=>s.N("rank")).DefaultIfEmpty(-1).Max()+1}});return id;
    }
    public void SortSection(string id, string mode) => Append("section.patch", new() { ["id"] = id, ["patch"] = new JsonObject { ["sortMode"] = mode } });
    public void Place(string id, string target, string? from = null, string? before = null, bool copy = false)
    {
        var lib = Read(); var list = lib.Members(target, "recommended").Where(m => m.S("paperId") != id).ToList();
        // An automatic sort changes only the view; dropping a card preserves that sort.
        var automatic = lib.Sections[target].S("sortMode", "recommended") != "recommended";
        var index = automatic ? -1 : list.FindIndex(m => m.S("paperId") == before);
        double rank = index >= 0 ? ((index == 0 ? 0 : list[index - 1].N("rank")) + list[index].N("rank")) / 2 : (list.LastOrDefault()?.N("rank") ?? 0) + 1024;
        var changes = new JsonArray(new JsonObject { ["paperId"] = id, ["sectionId"] = target, ["rank"] = rank, ["active"] = true });
        if (!copy && !string.IsNullOrEmpty(from) && from != target) changes.Add(new JsonObject { ["paperId"] = id, ["sectionId"] = from, ["rank"] = 0, ["active"] = false });
        Append("placement", new() { ["changes"] = changes });
    }
    public void RemovePlacement(string id, string section) => Append("placement", new() { ["changes"] = new JsonArray(new JsonObject { ["paperId"] = id, ["sectionId"] = section, ["rank"] = 0, ["active"] = false }) });
    public void MoveRank(string id, string section, int offset)
    {
        var list = Read().Members(section, "recommended"); int i = list.FindIndex(m => m.S("paperId") == id), j = i + offset; if (i < 0 || j < 0 || j >= list.Count) return;
        var a = list[i].Copy(); var b = list[j].Copy(); (a["rank"], b["rank"]) = (b["rank"]?.DeepClone(), a["rank"]?.DeepClone());
        Append("placement", new() { ["changes"] = new JsonArray(a, b) }); SortSection(section, "recommended");
    }
    public string ResolveFile(string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains('\\') || relative.Split('/').Contains("..") || !relative.StartsWith("paper_all/")) throw new InvalidDataException("원문 폴더 안의 상대 경로만 사용할 수 있습니다.");
        var file = Path.GetFullPath(Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));
        if (!file.StartsWith(Path.Combine(Root, "paper_all") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("잘못된 원문 경로입니다."); return file;
    }
    public JsonObject ImportFiles(string? pdf, string? md)
    {
        string name = Path.GetFileName(pdf ?? md ?? "paper"); var stem = Path.GetFileNameWithoutExtension(name);
        foreach (var c in Path.GetInvalidFileNameChars()) stem = stem.Replace(c, '_');
        stem = stem.Trim().TrimEnd('.'); if (stem.Length > 155) stem = stem[..155]; if (stem.Length == 0) stem = "paper";
        var root = Path.Combine(Root, "paper_all"); var unique = stem; int n = 2;
        while (File.Exists(Path.Combine(root, unique + ".pdf")) || File.Exists(Path.Combine(root, unique + ".md"))) unique = stem + " [added " + n++ + "]";
        var result = new JsonObject { ["id"] = "첨부", ["name"] = name };
        foreach (var item in new[] { ("pdf", pdf), ("md", md) }) if (item.Item2 != null)
        {
            var ext = "." + item.Item1; var dest = Path.Combine(root, unique + ext);
            if (item.Item1 == "md") ImportMarkdown(item.Item2, dest, unique); else File.Copy(item.Item2, dest, false);
            result[item.Item1] = "paper_all/" + unique + ext;
        }
        return result;
    }
    void ImportMarkdown(string source, string destination, string stem)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(source))!;
        var assetRelative = "_md_assets/import-" + Guid.NewGuid().ToString("N"); int number = 0;
        var content = File.ReadAllText(source);
        content = Regex.Replace(content, @"(!\[[^\]\r\n]*\]\()([^\)\r\n]+)(\))", match =>
        {
            var link = match.Groups[2].Value.Trim().Trim('<', '>');
            if (Uri.TryCreate(link, UriKind.Absolute, out _) || Path.IsPathRooted(link)) return match.Value;
            string original; try { original = Path.GetFullPath(Path.Combine(folder, Uri.UnescapeDataString(link).Replace('/', Path.DirectorySeparatorChar))); } catch { return match.Value; }
            if (!original.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(original)) return match.Value;
            if (!new[] { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".svg" }.Contains(Path.GetExtension(original).ToLowerInvariant())) return match.Value;
            var relative = assetRelative + "/" + (++number).ToString("D4") + Path.GetExtension(original);
            var target = Path.Combine(Root, "paper_all", relative.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(target)!); File.Copy(original, target, false);
            return match.Groups[1].Value + relative + match.Groups[3].Value;
        });
        var oldPdf = Path.GetFileNameWithoutExtension(source) + ".pdf";
        content = content.Replace("](" + Uri.EscapeDataString(oldPdf) + ")", "](" + Uri.EscapeDataString(stem + ".pdf") + ")");
        AtomicText(destination, content);
    }
    public JsonObject Backup() => new() { ["format"] = "margin-backup-v2", ["projectId"] = BaseCatalog.S("projectId"), ["exportedAt"] = DateTimeOffset.UtcNow.ToString("O"), ["catalog"] = BaseCatalog.DeepClone(), ["events"] = new JsonArray(Read().Events.Select(e => (JsonNode)e.DeepClone()).ToArray()) };
    public int Restore(JsonObject backup)
    {
        if (backup.S("format") is not ("margin-backup-v1" or "margin-backup-v2") || backup.S("projectId") != BaseCatalog.S("projectId") || backup["events"] is not JsonArray arr) throw new InvalidDataException("이 서재에서 만든 백업을 선택하세요.");
        var current = Read(); var ids = current.Events.Select(e => e.S("id")).ToHashSet(); var pending = arr.OfType<JsonObject>().Where(e => !ids.Contains(e.S("id"))).GroupBy(e => e.S("id")).Select(g => g.First().Copy()).ToList();
        foreach (var e in pending) if (!Guid.TryParse(e.S("id"), out _) || e.N("clock") < 1 || e["data"] is not JsonObject) throw new InvalidDataException("손상된 백업입니다.");
        var merged = new Library(BaseCatalog, current.Events.Concat(pending).OrderBy(e => e.N("clock")).ThenBy(e => e.S("id"), StringComparer.Ordinal).ToList(), []);
        foreach (var e in pending)
        {
            var d = (JsonObject)e["data"]!;
            if (e.S("action") == "paper.add") { var id = d["paper"]!.S("id"); var saved = merged.Papers[id]; merged.Papers.Remove(id); try { Validate(e.S("action"), d, merged); } finally { merged.Papers[id] = saved; } }
            else if(e.S("action")=="chapter.add"){var id=d["chapter"]!.S("id");var saved=merged.Chapters[id];merged.Chapters.Remove(id);try{Validate(e.S("action"),d,merged);}finally{merged.Chapters[id]=saved;}}
            else if (e.S("action") == "section.add") { var id = d["section"]!.S("id"); var saved = merged.Sections[id]; merged.Sections.Remove(id); try { Validate(e.S("action"), d, merged); } finally { merged.Sections[id] = saved; } }
            else Validate(e.S("action"), d, merged);
        }
        foreach (var e in pending) WriteEvent(e); return pending.Count;
    }
    public List<JsonObject> History(string id) => Read().Events.Where(e => e.S("action") == "paper.patch" && e["data"].S("id") == id && e["data"]?["patch"] is JsonObject p && (p.ContainsKey("notes") || p.ContainsKey("takeaway") || p.ContainsKey("contribution") || p.ContainsKey("citationRole") || p.ContainsKey("imageNotes"))).Reverse().ToList();
}
