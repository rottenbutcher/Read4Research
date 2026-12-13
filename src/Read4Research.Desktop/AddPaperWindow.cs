using System.IO;
using System.Text.RegularExpressions;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using Read4Research.Core;
using Microsoft.Win32;

namespace Read4Research.Desktop;

public sealed class AddPaperWindow : Window
{
    public AddPaperWindow(MainWindow main)
    {
        Style = (Style)Application.Current.FindResource(typeof(Window)); Owner = main; Title = "논문 추가 · Read4Research"; Width = 680; Height = 800; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var body = new StackPanel { Margin = new Thickness(28) }; Content = Ui.Scroll(body); body.Children.Add(Ui.Text("서재에 논문 추가", 26, bold: true)); body.Children.Add(Ui.Text("PDF를 선택해 시작하세요. 파일은 서재 안에 복사됩니다.", 14, "#86868B"));
        string? pdf = null; var fileLabel = Ui.Text("선택한 PDF가 없습니다.", 13, "#86868B"); var choose = Ui.Button("PDF 선택…", () => { }); body.Children.Add(choose); body.Children.Add(fileLabel);
        var title = Ui.Field(body, "논문 제목"); var author = Ui.Field(body, "저자"); var year = Ui.Field(body, "출판연도 (모르면 비워 두세요)"); var doi = Ui.Field(body, "DOI (선택)");
        var contribution = Ui.Field(body, "핵심 내용 · 이 연구가 무엇을 했는지 쉬운 말로", multiline: true);
        body.Children.Add(Ui.Text("중요도", 13, "#86868B")); var importance = Ui.Choice(["핵심", "일반", "참고"], 1); body.Children.Add(importance);
        var library=main.Store.Read();var sections = library.OrderedSections.ToArray(); body.Children.Add(Ui.Text("처음 배치할 Section / Subsection", 13, "#86868B")); var section = Ui.Choice(new[] { "배치하지 않고 서재에만 추가" }.Concat(sections.Select(library.SectionPath))); body.Children.Add(section);
        choose.Click += (_, _) => { var dialog = new OpenFileDialog { Filter = "PDF 논문|*.pdf" }; if (dialog.ShowDialog(this) != true) return; pdf = dialog.FileName; fileLabel.Text = Path.GetFileName(pdf) + (File.Exists(Path.ChangeExtension(pdf, ".md")) ? " · 같은 이름의 MD도 함께 가져옵니다." : ""); var stem = Path.GetFileNameWithoutExtension(pdf); var match = Regex.Match(stem, @"^\((\d{4})\)(.+?)(?:\(([^()]+)\))?$"); title.Text = match.Success ? match.Groups[2].Value.Trim() : stem; if (match.Success) { year.Text = match.Groups[1].Value; author.Text = match.Groups[3].Value; } };
        var add = Ui.Button("서재에 추가", () =>
        {
            if (pdf == null || !File.Exists(pdf)) throw new InvalidDataException("PDF를 선택하세요."); if (string.IsNullOrWhiteSpace(title.Text)) throw new InvalidDataException("논문 제목을 입력하세요.");
            int published = 0; if (year.Text.Trim() != "" && (!int.TryParse(year.Text, out published) || published < 1000 || published > 2200)) throw new InvalidDataException("출판연도를 확인하세요.");
            var version = main.Store.ImportFiles(pdf, File.Exists(Path.ChangeExtension(pdf, ".md")) ? Path.ChangeExtension(pdf, ".md") : null); var id = "U-" + Guid.NewGuid().ToString("N");
            main.Store.Append("paper.add", new() { ["paper"] = new JsonObject { ["id"] = id, ["title"] = title.Text.Trim(), ["author"] = author.Text.Trim(), ["year"] = published, ["doi"] = doi.Text.Trim(), ["contribution"] = contribution.Text.Trim(), ["importance"] = new[] { "core", "normal", "reference" }[importance.SelectedIndex], ["status"] = "unread", ["notes"] = "", ["takeaway"] = "", ["createdAt"] = DateTimeOffset.UtcNow.ToString("O"), ["sourceNote"] = "사용자 추가 · 검토 상태는 별도로 기록하세요.", ["versions"] = new JsonArray(version) } });
            if (section.SelectedIndex > 0) main.Store.Place(id, sections[section.SelectedIndex - 1].S("id")); main.Refresh(true); Close(); main.OpenPaper(id);
        }, true); add.Margin = new Thickness(0, 14, 0, 0); body.Children.Add(add);
    }
}
