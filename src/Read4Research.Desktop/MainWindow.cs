using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Read4Research.Core;
using Microsoft.Win32;

namespace Read4Research.Desktop;

public sealed class MainWindow : Window
{
    public LibraryStore Store { get; }
    Library lib;
    readonly StackPanel sidebar = new(); readonly Grid content = new(); readonly TextBox search = new() { Width = 270, Height = 44, Tag = "논문 검색", Margin = new Thickness(0, 0, 12, 0), ToolTip = "제목, 저자, 핵심 내용 검색" };
    readonly TextBlock summary = Ui.Text("", 12); readonly TextBlock footer = Ui.Text("", 12, "#86868B");
    string view = "board", chapter = "", section = ""; string query = ""; readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(5) };
    public MainWindow(LibraryStore store)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window)); Store = store; lib = store.Read(); Title = "Read4Research"; Width = 1440; Height = 920; MinWidth = 1050; MinHeight = 650; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var root = new Grid(); root.ColumnDefinitions.Add(new() { Width = new GridLength(238) }); root.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) }); Content = root;
        var left = new Grid { Background = Ui.Color("#F0F0F3") }; left.RowDefinitions.Add(new() { Height = GridLength.Auto }); left.RowDefinitions.Add(new()); left.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.Children.Add(left);
        var brand = new StackPanel { Margin = new Thickness(24, 26, 20, 20) }; brand.Children.Add(Ui.Text("Read4Research", 26, bold: true)); brand.Children.Add(Ui.Text("논문을 읽고, 생각을 연결하세요.", 12, "#86868B")); brand.Children.Add(summary); left.Children.Add(brand);
        var nav = Ui.Scroll(sidebar); nav.Margin = new Thickness(14, 0, 12, 0); Grid.SetRow(nav, 1); left.Children.Add(nav);
        var settings = Ui.Button("서재 관리", Manage); settings.Margin = new Thickness(20); Grid.SetRow(settings, 2); left.Children.Add(settings);
        var main = new Grid { Margin = new Thickness(28, 24, 24, 12) }; Grid.SetColumn(main, 1); root.Children.Add(main); main.RowDefinitions.Add(new() { Height = GridLength.Auto }); main.RowDefinitions.Add(new()); main.RowDefinitions.Add(new() { Height = GridLength.Auto });
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 20) }; var actions = Ui.Row(); actions.Children.Add(search); actions.Children.Add(Ui.Button("+ 논문 추가", () => new AddPaperWindow(this).ShowDialog(), true)); actions.Children.Add(Ui.Button("새로고침", () => Refresh(true))); DockPanel.SetDock(actions, Dock.Right); top.Children.Add(actions); top.Children.Add(Ui.Text("나의 연구 서재", 17, bold: true)); main.Children.Add(top);
        Grid.SetRow(content, 1); main.Children.Add(content); Grid.SetRow(footer, 2); main.Children.Add(footer);
        var debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) }; search.TextChanged += (_, _) => { debounce.Stop(); debounce.Start(); }; debounce.Tick += (_, _) => { debounce.Stop(); query = search.Text.Trim(); Render(); };
        timer.Tick += (_, _) => { if (!IsActive) return; Refresh(); }; timer.Start(); Closed += (_, _) => timer.Stop(); Render();
    }
    public void Refresh(bool force = false) { var next = Store.Read(); if (force || next.Revision != lib.Revision) { lib = next; Render(); } else lib = next; }
    bool Match(JsonObject p) => query.Length == 0 || (p.S("title") + " " + p.S("author") + " " + p.S("contribution") + " " + p.S("takeaway") + " " + p.S("citationRole") + " " + p.S("notes")).Contains(query, StringComparison.OrdinalIgnoreCase);
    void Nav(string label, Action action, bool selected = false) { var b = Ui.Button(label, action); b.HorizontalContentAlignment = HorizontalAlignment.Left; b.FontSize = 13; b.Padding = new Thickness(12, 8, 9, 8); b.Foreground = Ui.Color(selected ? "#007AFF" : "#424247"); b.Margin = new Thickness(0, 0, 0, 5); b.Background = Ui.Color(selected ? "#DCEBFF" : "#F0F0F3"); b.BorderThickness = new Thickness(0); sidebar.Children.Add(b); }
    void Render()
    {
        if(!lib.Chapters.ContainsKey(chapter))chapter=lib.OrderedChapters.FirstOrDefault()?.S("id")??"";
        var papers = lib.VisiblePapers.ToList(); summary.Text = $"{papers.Count(J.Done)} / {papers.Count}편 읽음";
        footer.Text = lib.Warnings.Count > 0 ? $"읽지 못한 기록 {lib.Warnings.Count}개 · 서재 관리에서 확인" : "변경 사항은 이 폴더에 저장됩니다 · 다른 PC에서는 OneDrive 동기화 후 열어주세요";
        sidebar.Children.Clear(); Nav("섹션 보드", () => { view = "board"; Render(); }, view == "board"); Nav("읽기 순서", () => { view = "reading"; Render(); }, view == "reading"); Nav("전체 문헌", () => { view = "all"; Render(); }, view == "all"); Nav("읽은 문헌", () => { view = "done"; Render(); }, view == "done");
        sidebar.Children.Add(new Border { Height = 20 }); sidebar.Children.Add(Ui.Text("SECTION / SUBSECTION", 11, "#86868B", true));
        foreach (var c in lib.OrderedChapters)
        {
            var id = c.S("id"); Nav(c.S("title"), () => { chapter = id; section = ""; view = "board"; Render(); }, view == "board" && chapter == id);
            if (chapter == id) foreach (var s in lib.Sections.Values.Where(s => s.S("chapter") == id).OrderBy(s => s.N("rank"))) { var sid = s.S("id"); Nav("  "+s.S("title"), () => { section = sid; view = "reading"; Render(); }, view == "reading" && section == sid); }
        }
        Nav("+ 분류 관리",()=>new StructureWindow(this).ShowDialog());
        content.Children.Clear(); if((view=="board"&&lib.Chapters.Count==0)||(view=="reading"&&lib.Sections.Count==0)){EmptyStructure();return;} if (view == "board") Board(); else List();
    }
    void EmptyStructure()
    {
        var body=new StackPanel{Margin=new Thickness(36,70,36,0),MaxWidth=650,HorizontalAlignment=HorizontalAlignment.Left};
        body.Children.Add(Ui.Text("나만의 연구 서재를 구성하세요",30,bold:true));
        body.Children.Add(Ui.Text("Section과 Subsection을 만들고 논문을 분류하세요. PDF는 먼저 추가해 두어도 됩니다.",16,"#86868B"));
        body.Children.Add(Ui.Button("+ Section 만들기",()=>new StructureWindow(this).ShowDialog(),true));content.Children.Add(body);
    }
    void Board()
    {
        var layout = new Grid(); layout.RowDefinitions.Add(new() { Height = GridLength.Auto }); layout.RowDefinitions.Add(new()); content.Children.Add(layout);
        var head = new StackPanel(); var title = lib.OrderedChapters.FirstOrDefault(c => c.S("id") == chapter)?.S("title") ?? "섹션 보드";
        head.Children.Add(Ui.Text(title, 26, bold: true));head.Children.Add(Ui.Button("Section / Subsection 관리",()=>new StructureWindow(this).ShowDialog()));
        if(!lib.Sections.Values.Any(s=>s.S("chapter")==chapter))head.Children.Add(Ui.Text("Subsection을 추가해 이 Section의 논문을 분류하세요.",14,"#86868B")); head.Children.Add(Ui.Text("카드를 끌어 섹션에 배치하세요. Shift를 누르고 놓으면 두 섹션에 함께 남습니다.", 13, "#86868B")); layout.Children.Add(head);
        var columns = new StackPanel { Orientation = Orientation.Horizontal }; var scroller = new ScrollViewer { Content = columns, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 16, 0, 0) }; Grid.SetRow(scroller, 1); layout.Children.Add(scroller);
        foreach (var s in lib.Sections.Values.Where(s => s.S("chapter") == chapter).OrderBy(s => s.N("rank"))) columns.Children.Add(Column(s));
        var pool = new Grid { Width = 300 }; pool.RowDefinitions.Add(new() { Height = GridLength.Auto }); pool.RowDefinitions.Add(new());
        var poolhead = new StackPanel { Margin = new Thickness(12) }; poolhead.Children.Add(Ui.Text("서재에서 가져오기", 17, bold: true)); poolhead.Children.Add(Ui.Text("검색한 문헌을 원하는 섹션으로 끌어오세요.", 12, "#86868B")); pool.Children.Add(poolhead);
        var poolitems = new StackPanel { Margin = new Thickness(10) }; foreach (var p in lib.VisiblePapers.Where(Match).OrderBy(J.ImportanceRank).ThenBy(p => p.S("title"))) poolitems.Children.Add(Card(p, null));
        var poolscroll = Ui.Scroll(poolitems); Grid.SetRow(poolscroll, 1); pool.Children.Add(poolscroll); columns.Children.Add(Ui.Panel(pool, "#EEEEF2", 0));
    }
    Border Column(JsonObject s)
    {
        string sid = s.S("id"); var grid = new Grid { Width = 308, AllowDrop = true, Background = Brushes.Transparent }; grid.RowDefinitions.Add(new() { Height = GridLength.Auto }); grid.RowDefinitions.Add(new());
        var header = new StackPanel { Margin = new Thickness(14, 15, 14, 8) }; var members = lib.Members(sid).Where(m => Match(lib.Papers[m.S("paperId")])).ToList();
        header.Children.Add(Ui.Text(s.S("title"), 17, bold: true)); header.Children.Add(Ui.Text($"{members.Count}편 · {members.Count(m => J.Done(lib.Papers[m.S("paperId")]))}편 읽음", 12, "#86868B"));
        var sort = Ui.Choice(J.SortLabels, Array.IndexOf(J.SortKeys, s.S("sortMode", "recommended"))); sort.SelectionChanged += (_, _) => Ui.Guard(() => { Store.SortSection(sid, J.SortKeys[sort.SelectedIndex]); Refresh(true); }); header.Children.Add(sort); grid.Children.Add(header);
        var cards = new StackPanel { Margin = new Thickness(10, 0, 0, 10) };
        foreach (var m in members) cards.Children.Add(Card(lib.Papers[m.S("paperId")], sid));
        if (members.Count == 0) cards.Children.Add(Ui.Text("여기에 논문을 놓아주세요.", 13, "#86868B"));
        var scroll = Ui.Scroll(cards); Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
        SetupDrop(grid, sid, null); return Ui.Panel(grid, "#EEEEF2", 0);
    }
    void List()
    {
        var grid = new Grid(); grid.RowDefinitions.Add(new() { Height = GridLength.Auto }); grid.RowDefinitions.Add(new()); content.Children.Add(grid);
        var head = new StackPanel(); string name = view == "done" ? "읽은 문헌" : view == "all" ? "전체 문헌" : "읽기 순서"; head.Children.Add(Ui.Text(name, 27, bold: true));
        IEnumerable<JsonObject> papers = lib.VisiblePapers;
        string? placement = null;
        if (view == "reading")
        {
            if (!lib.Sections.ContainsKey(section)) section = lib.Sections.Values.OrderBy(s => s.N("rank")).First().S("id");
            var sections = lib.OrderedSections.ToArray(); var combo = Ui.Choice(sections.Select(lib.SectionPath), Array.FindIndex(sections, s => s.S("id") == section)); combo.MaxWidth = 600; combo.HorizontalAlignment = HorizontalAlignment.Left;
            combo.SelectionChanged += (_, _) => { section = sections[combo.SelectedIndex].S("id"); Render(); }; head.Children.Add(combo);
            var current = lib.Sections[section]; head.Children.Add(Ui.Text(current.S("question"), 14, "#86868B"));
            var sort = Ui.Choice(J.SortLabels, Array.IndexOf(J.SortKeys, current.S("sortMode", "recommended"))); sort.MaxWidth = 340; sort.HorizontalAlignment = HorizontalAlignment.Left; sort.SelectionChanged += (_, _) => Ui.Guard(() => { Store.SortSection(section, J.SortKeys[sort.SelectedIndex]); Refresh(true); }); head.Children.Add(sort);
            papers = lib.Members(section).Select(m => lib.Papers[m.S("paperId")]); placement = section;
        }
        else if (view == "done") papers = papers.Where(J.Done).OrderByDescending(p => p.S("statusAt")); else papers = papers.OrderBy(J.ImportanceRank).ThenByDescending(p => p.N("year"));
        grid.Children.Add(head); var rows = new StackPanel { MaxWidth = 1050, HorizontalAlignment = HorizontalAlignment.Stretch }; int n = 1;
        foreach (var p in papers.Where(Match)) rows.Children.Add(Card(p, placement, n++)); if (n == 1) rows.Children.Add(Ui.Text("아직 표시할 논문이 없습니다. PDF를 추가해 서재를 시작하세요.", 16, "#86868B")); var scroll = Ui.Scroll(rows); Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
    }
    Border Card(JsonObject p, string? from, int? rank = null)
    {
        string id = p.S("id"); var body = new StackPanel(); var top = Ui.Row(); var read = new CheckBox { Content = J.Done(p) ? "읽음" : "읽기 완료", IsChecked = J.Done(p), Margin = new Thickness(0, 4, 12, 8) }; read.Click += (_, _) => Ui.Guard(() => { Store.PatchPaper(id, new() { ["status"] = read.IsChecked == true ? "read" : "unread" }); Refresh(true); }); top.Children.Add(read);
        var importance = Ui.Choice(["핵심", "일반", "참고"], J.ImportanceRank(p)); importance.Width = 78; importance.Background = Ui.Color(J.Importance(p) == "core" ? "#E8F2FF" : "#F2F2F7"); importance.Foreground = Ui.Color(J.Importance(p) == "core" ? "#007AFF" : "#63636B"); importance.SelectionChanged += (_, _) => Ui.Guard(() => { Store.PatchPaper(id, new() { ["importance"] = new[] { "core", "normal", "reference" }[importance.SelectedIndex] }); Refresh(true); }); top.Children.Add(importance); body.Children.Add(top);
        body.Children.Add(Ui.Text((rank.HasValue ? rank + ". " : "") + p.S("title"), 15, bold: true)); body.Children.Add(Ui.Text((p.N("year") > 0 ? p.S("year") : "연도 미상") + " · " + p.S("author"), 12, "#86868B"));
        var contribution = string.IsNullOrWhiteSpace(p.S("takeaway")) ? p.S("contribution") : p.S("takeaway"); if (string.IsNullOrWhiteSpace(contribution)) contribution = "핵심 내용을 기록해 보세요.";
        var preview = Ui.Text(contribution, 13, "#63636B"); preview.MaxHeight = rank.HasValue ? 72 : 58; preview.TextTrimming = TextTrimming.CharacterEllipsis; body.Children.Add(preview);
        var actions = Ui.Row(); actions.Children.Add(Ui.Button("열기", () => OpenPaper(id))); if (rank.HasValue && from != null) { actions.Children.Add(Ui.Button("↑", () => { Store.MoveRank(id, from, -1); Refresh(true); })); actions.Children.Add(Ui.Button("↓", () => { Store.MoveRank(id, from, 1); Refresh(true); })); }
        body.Children.Add(actions);
        var card = Ui.Panel(body); card.ToolTip = "끌어서 섹션 이동 · Shift + 끌기: 함께 배치 · 두 번 클릭: 상세"; Point origin = default; bool eligible = false;
        card.PreviewMouseLeftButtonDown += (_, e) => { origin = e.GetPosition(card); eligible = !Interactive(e.OriginalSource as DependencyObject); if (eligible) card.CaptureMouse(); };
        card.PreviewMouseMove += (_, e) => { if (!eligible || e.LeftButton != MouseButtonState.Pressed) return; var delta = e.GetPosition(card) - origin; if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return; eligible = false; card.ReleaseMouseCapture(); DragDrop.DoDragDrop(card, new DataObject("Read4Research.Paper", new DragPaper(id, from)), DragDropEffects.Move | DragDropEffects.Copy); };
        card.PreviewMouseLeftButtonUp += (_, _) => { eligible = false; if (card.IsMouseCaptured) card.ReleaseMouseCapture(); };
        card.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2 && !Interactive(e.OriginalSource as DependencyObject)) OpenPaper(id); }; if (from != null) { card.AllowDrop = true; SetupDrop(card, from, id); }
        return card;
    }
    static bool Interactive(DependencyObject? child) { while (child != null) { if (child is System.Windows.Controls.Primitives.ButtonBase or ComboBox or TextBox) return true; child = VisualTreeHelper.GetParent(child); } return false; }
    void SetupDrop(UIElement target, string sid, string? before)
    {
        target.DragOver += (_, e) => { e.Effects = e.Data.GetDataPresent("Read4Research.Paper") ? ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? DragDropEffects.Copy : DragDropEffects.Move) : DragDropEffects.None; e.Handled = true; };
        target.Drop += (_, e) => { if (e.Data.GetData("Read4Research.Paper") is DragPaper d) { Ui.Guard(() => { Store.Place(d.Id, sid, d.From, before, (Keyboard.Modifiers & ModifierKeys.Shift) != 0); Refresh(true); }); e.Handled = true; } };
    }
    public void OpenPaper(string id) { new PaperWindow(this, id).ShowDialog(); Refresh(true); }
    void Manage()
    {
        var win = new Window { Title = "서재 관리 · Read4Research", Owner = this, Width = 620, Height = 530, WindowStartupLocation = WindowStartupLocation.CenterOwner }; var body = new StackPanel { Margin = new Thickness(28) }; win.Content = Ui.Scroll(body);
        body.Children.Add(Ui.Text("서재 관리", 25, bold: true)); body.Children.Add(Ui.Text(Store.Root, 13, "#86868B")); body.Children.Add(Ui.Text("다른 PC에서는 이 폴더 전체를 OneDrive로 동기화한 뒤 Read4Research.exe를 실행하세요. 원문을 오프라인에서도 읽으려면 폴더를 ‘항상 이 장치에 유지’로 설정하세요.", 14));
        body.Children.Add(Ui.Button("서재 폴더 열기", () => Ui.Open(Store.Root)));
        body.Children.Add(Ui.Button("읽기 기록 백업", () => { var dialog = new SaveFileDialog { Filter = "JSON 백업|*.json", FileName = "Read4Research-backup-" + DateTime.Now.ToString("yyyyMMdd") + ".json" }; if (dialog.ShowDialog(win) == true) { LibraryStore.AtomicText(dialog.FileName, Store.Backup().ToJsonString(new() { WriteIndented = true }), true); MessageBox.Show(win, "기록을 백업했습니다. PDF와 MD는 포함되지 않으므로 paper_all 폴더도 별도로 보관하세요.", "Read4Research"); } }));
        body.Children.Add(Ui.Button("백업 기록 합치기", () => { var dialog = new OpenFileDialog { Filter = "JSON 백업|*.json" }; if (dialog.ShowDialog(win) == true) { int n = Store.Restore(JsonNode.Parse(File.ReadAllText(dialog.FileName))!.AsObject()); Refresh(true); MessageBox.Show(win, $"{n}개의 기록을 추가했습니다. 기존 기록은 유지됩니다.", "Read4Research"); } }));
        body.Children.Add(Ui.Button("Section / Subsection 관리",()=>new StructureWindow(this).ShowDialog()));
        body.Children.Add(Ui.Text("변경은 개별 기록 파일로 저장되어 다른 PC의 기록과 합쳐집니다. 같은 항목을 동시에 수정하면 나중 순서의 기록이 표시되며, 이전 메모는 상세 창의 기록에서 확인할 수 있습니다.", 13, "#86868B"));
        if (lib.Warnings.Count > 0) body.Children.Add(Ui.Text("읽지 못한 기록: " + string.Join(", ", lib.Warnings), 12, "#9E5839"));
        win.ShowDialog();
    }
    sealed record DragPaper(string Id, string? From);
}
