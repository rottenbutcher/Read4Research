using System.ComponentModel;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Read4Research.Core;

namespace Read4Research.Desktop;

public sealed class PaperWindow : Window
{
    readonly MainWindow main; readonly string id; JsonObject paper; readonly TextBox notes, takeaway, contribution, citationRole; readonly TextBlock saved = Ui.Text("", 12, "#86868B");
    readonly DispatcherTimer debounce = new() { Interval = TimeSpan.FromMilliseconds(900) }; CancellationTokenSource? conversion; bool dirty = false;
    readonly ImageNotesEditor imageNotes;
    public PaperWindow(MainWindow parent, string paperId)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window)); main = parent; id = paperId; paper = main.Store.Read().Papers[id]; Owner = main; Title = "논문 상세 · Read4Research"; Width = 920; Height = 880; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var body = new StackPanel { Margin = new Thickness(30) }; Content = Ui.Scroll(body);
        body.Children.Add(Ui.Text(paper.S("title"), 24, bold: true)); body.Children.Add(Ui.Text(paper.S("author") + " · " + (paper.N("year") > 0 ? paper.S("year") : "연도 미상"), 14, "#86868B"));
        var state = Ui.Row(); var statuses = new[] { "unread", "reading", "read", "verified" }; var status = Ui.Choice(statuses.Select(J.StatusLabel), Array.IndexOf(statuses, paper.S("status"))); status.Width = 170; status.SelectionChanged += (_, _) => Ui.Guard(() => main.Store.PatchPaper(id, new() { ["status"] = statuses[status.SelectedIndex] })); state.Children.Add(status);
        var importance = Ui.Choice(["핵심", "일반", "참고"], J.ImportanceRank(paper)); importance.Width = 110; importance.SelectionChanged += (_, _) => Ui.Guard(() => main.Store.PatchPaper(id, new() { ["importance"] = new[] { "core", "normal", "reference" }[importance.SelectedIndex] })); state.Children.Add(importance); state.Children.Add(Ui.Button("서지 수정", Metadata)); body.Children.Add(state);
        var versions = paper.A("versions").OfType<JsonObject>().ToList(); var choice = Ui.Choice(versions.Select(v => v.S("name", v.S("id")))); body.Children.Add(choice);
        JsonObject? CurrentVersion() => choice.SelectedIndex >= 0 && choice.SelectedIndex < versions.Count ? versions[choice.SelectedIndex] : null;
        var files = Ui.Row(); files.Children.Add(Ui.Button("PDF 열기", () => { var v = CurrentVersion(); if (v == null || v.S("pdf") == "") throw new FileNotFoundException("연결된 PDF가 없습니다."); Ui.Open(main.Store.ResolveFile(v.S("pdf"))); }));
        files.Children.Add(Ui.Button("Markdown 읽기", () => { var v = CurrentVersion(); if (v == null || v.S("md") == "") throw new FileNotFoundException("Markdown 생성 버튼으로 MD를 먼저 만들어 주세요."); ReadMarkdown(main.Store.ResolveFile(v.S("md"))); }));
        var generate = Ui.Button("Markdown 생성", () => { }); files.Children.Add(generate); var cancel = Ui.Button("변환 취소", () => conversion?.Cancel()); cancel.Visibility = Visibility.Collapsed; files.Children.Add(cancel); body.Children.Add(files);
        var progress = Ui.Text("MD가 있으면 그대로 사용하고, 없으면 PDF와 같은 이름으로 생성합니다.", 12, "#86868B"); body.Children.Add(progress);
        generate.Click += async (_, _) =>
        {
            var v = CurrentVersion(); if (v == null || v.S("pdf") == "") { MessageBox.Show(this, "연결된 PDF가 없습니다.", "Read4Research"); return; }
            conversion = new(); generate.IsEnabled = false; choice.IsEnabled = false; cancel.Visibility = Visibility.Visible;
            try
            {
                var pdf = main.Store.ResolveFile(v.S("pdf")); var result = await PdfConverter.ConvertAsync(pdf, new Progress<string>(s => progress.Text = s), conversion.Token);
                var fresh = main.Store.Read().Papers[id]; var latest = (JsonArray)fresh.A("versions").DeepClone(); var target = latest.OfType<JsonObject>().FirstOrDefault(x => x.S("pdf") == v.S("pdf"));
                if (target != null) { target["md"] = Path.ChangeExtension(v.S("pdf"), ".md").Replace('\\', '/'); if (!result.AlreadyExists) target["ocr"] = result.OcrPages > 0; main.Store.PatchPaper(id, new() { ["versions"] = latest }); v["md"] = target["md"]?.DeepClone(); }
                progress.Text = result.AlreadyExists ? "기존 Markdown을 연결했습니다. 파일 내용은 변경하지 않았습니다." : $"{result.Pages}쪽 변환 완료 · OCR {result.OcrPages}쪽" + (result.ImageOnlyPages > 0 ? $" · 이미지로 남긴 페이지 {result.ImageOnlyPages}쪽" : "") + " · 수식과 표는 PDF와 대조하세요.";
            }
            catch (OperationCanceledException) { progress.Text = "변환을 취소했습니다. 완성되지 않은 MD는 저장하지 않았습니다."; }
            catch (Exception ex) { progress.Text = "변환하지 못했습니다: " + ex.Message; }
            finally { conversion.Dispose(); conversion = null; generate.IsEnabled = true; choice.IsEnabled = true; cancel.Visibility = Visibility.Collapsed; }
        };
        contribution = Ui.Field(body, "논문의 핵심 contribution", paper.S("contribution"), true);
        var caution = paper.S("sourceNote") + " " + paper.S("caution"); if (!string.IsNullOrWhiteSpace(caution)) body.Children.Add(Ui.Text(caution.Trim(), 12, "#8A7355"));
        takeaway = Ui.Field(body, "내가 이해한 핵심 · 한두 문장으로", paper.S("takeaway"), true);
        citationRole = Ui.Field(body, "내 논문에서의 역할 · 어디에, 어떤 근거로 인용할지", paper.S("citationRole"), true);
        citationRole.MinHeight = 120;
        citationRole.Tag = "인용할 Section / Subsection\n뒷받침할 주장과 인용 목적 · 배경 / 방법 / 비교 / 한계\n근거가 되는 쪽수·그림·표 또는 인용 문장 초안";
        System.Windows.Automation.AutomationProperties.SetName(citationRole, "내 논문에서의 역할");
        notes = Ui.Field(body, "읽기 메모 · 근거가 되는 쪽수 / 그림 / 표를 함께 기록하세요", paper.S("notes"), true); notes.MinHeight = 160;
        imageNotes = new ImageNotesEditor(main.Store, paper.A("imageNotes"), MarkDirty); body.Children.Add(imageNotes);
        foreach (var box in new[] { notes, takeaway, contribution, citationRole }) box.TextChanged += (_, _) => MarkDirty();
        debounce.Tick += (_, _) => { debounce.Stop(); try { Save(); } catch (Exception ex) { saved.Text = "저장 실패 · 지금 저장으로 다시 시도하세요."; MessageBox.Show(this, ex.Message, "Read4Research"); } };
        body.Children.Add(saved); var noteactions = Ui.Row(); noteactions.Children.Add(Ui.Button("지금 저장", Save)); noteactions.Children.Add(Ui.Button("이전 메모 기록", History)); body.Children.Add(noteactions);
        if (paper["core"] is JsonObject core) { body.Children.Add(Ui.Text("연구 비교 메모", 18, bold: true)); foreach (var kv in core) body.Children.Add(Ui.Text(kv.Key + "  ·  " + kv.Value, 13, "#63636B")); }
        body.Children.Add(Ui.Text("Section / Subsection 배치", 18, bold: true)); var placements = new StackPanel(); body.Children.Add(placements);
        var library = main.Store.Read(); foreach (var s in library.OrderedSections) { var sid = s.S("id"); var cb = new CheckBox { Content = library.SectionPath(s), IsChecked = library.Memberships.TryGetValue(id + "|" + sid, out var m) && m.B("active"), Margin = new Thickness(0, 3, 0, 7) }; cb.Click += (_, _) => Ui.Guard(() => { if (cb.IsChecked == true) main.Store.Place(id, sid); else main.Store.RemovePlacement(id, sid); }); placements.Children.Add(cb); }
        Closing += OnClosing; Closed += (_, _) => debounce.Stop();
    }
    void MarkDirty() { dirty = true; saved.Text = "저장 중…"; debounce.Stop(); debounce.Start(); }
    void Save()
    {
        if (!dirty) return;
        var patch = new JsonObject();
        foreach (var field in new[] { ("notes", notes.Text), ("takeaway", takeaway.Text), ("contribution", contribution.Text), ("citationRole", citationRole.Text) })
            if (paper.S(field.Item1) != field.Item2) patch[field.Item1] = field.Item2;
        var images = imageNotes.Snapshot();
        if (!JsonNode.DeepEquals(paper.A("imageNotes"), images)) patch["imageNotes"] = images;
        if (patch.Count > 0) { main.Store.PatchPaper(id, patch); foreach (var kv in patch) paper[kv.Key] = kv.Value?.DeepClone(); }
        dirty = false; saved.Text = "이 폴더에 저장됨 · " + DateTime.Now.ToString("HH:mm:ss");
    }
    void OnClosing(object? sender, CancelEventArgs e) { if (conversion != null) { conversion.Cancel(); e.Cancel = true; MessageBox.Show(this, "변환을 중단하고 있습니다. 잠시 후 창을 닫아 주세요.", "Read4Research"); return; } try { Save(); } catch (Exception ex) { e.Cancel = true; MessageBox.Show(this, "메모를 저장하지 못했습니다. " + ex.Message, "Read4Research"); } }
    void ReadMarkdown(string path) { if (!File.Exists(path)) throw new FileNotFoundException("MD가 아직 이 PC에 동기화되지 않았거나 경로에 없습니다."); var win = new Window { Title = Path.GetFileName(path) + " · Read4Research", Owner = this, Width = 1050, Height = 850, WindowStartupLocation = WindowStartupLocation.CenterOwner }; var body = new DockPanel { Margin = new Thickness(20) }; var top = Ui.Row(); top.Children.Add(Ui.Button("기본 편집기로 열기", () => Ui.Open(path))); top.Children.Add(Ui.Text("텍스트 보기 · 그림과 수식은 PDF 원문에서 확인하세요.", 12, "#86868B")); DockPanel.SetDock(top, Dock.Top); body.Children.Add(top); body.Children.Add(new TextBox { Text = File.ReadAllText(path), IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }); win.Content = body; win.ShowDialog(); }
    void History()
    {
        var win = new Window { Owner = this, Title = "이전 메모 기록 · Read4Research", Width = 760, Height = 650, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var panel = new StackPanel { Margin = new Thickness(24) }; win.Content = Ui.Scroll(panel);
        var events = main.Store.History(id);
        if (events.Count == 0) panel.Children.Add(Ui.Text("아직 저장된 수정 기록이 없습니다."));
        foreach (var e in events)
        {
            panel.Children.Add(Ui.Text(e.S("at") + " · " + e.S("device"), 12, "#86868B"));
            if (e["data"]?["patch"] is not JsonObject patch) continue;
            if (patch["imageNotes"] is JsonArray images)
            {
                panel.Children.Add(Ui.Text("이미지 메모", 16, bold: true));
                panel.Children.Add(new ImageNotesEditor(main.Store, images, () => { }, readOnly: true));
            }
            foreach (var field in new[] { ("contribution", "논문의 핵심 contribution"), ("takeaway", "내가 이해한 핵심"), ("citationRole", "내 논문에서의 역할"), ("notes", "읽기 메모") })
            {
                if (!patch.ContainsKey(field.Item1)) continue;
                panel.Children.Add(Ui.Text(field.Item2, 13, bold: true));
                panel.Children.Add(new TextBox { Text = patch.S(field.Item1), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 16) });
            }
        }
        win.ShowDialog();
    }
    void Metadata() { var win = new Window { Owner = this, Title = "서지 수정 · Read4Research", Width = 600, Height = 460, WindowStartupLocation = WindowStartupLocation.CenterOwner }; var panel = new StackPanel { Margin = new Thickness(24) }; win.Content = Ui.Scroll(panel); var current = main.Store.Read().Papers[id]; var title = Ui.Field(panel, "제목", current.S("title")); var author = Ui.Field(panel, "저자", current.S("author")); var year = Ui.Field(panel, "연도", current.S("year")); var doi = Ui.Field(panel, "DOI", current.S("doi")); panel.Children.Add(Ui.Button("저장", () => { if (!int.TryParse(year.Text, out var y)) throw new InvalidDataException("연도를 숫자로 입력하세요. 모르면 0을 입력하세요."); main.Store.PatchPaper(id, new() { ["title"] = title.Text.Trim(), ["author"] = author.Text.Trim(), ["year"] = y, ["doi"] = doi.Text.Trim() }); win.Close(); MessageBox.Show(this, "저장했습니다. 상세 창을 다시 열면 변경된 서지가 표시됩니다.", "Read4Research"); }, true)); win.ShowDialog(); }
}
