using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Read4Research.Core;

namespace Read4Research.Desktop;

public sealed class ImageNotesEditor : StackPanel
{
    readonly LibraryStore store;
    readonly Action changed;
    readonly JsonArray images;
    readonly StackPanel cards = new();
    readonly TextBlock empty = Ui.Text("아직 이미지가 없습니다. 그림이나 캡처를 복사한 뒤 여기에 붙여넣으세요.", 14, "#63636B");
    public JsonArray Snapshot() => (JsonArray)images.DeepClone();

    public ImageNotesEditor(LibraryStore store, JsonArray initial, Action changed, bool readOnly = false)
    {
        this.store = store; this.changed = changed; images = (JsonArray)initial.DeepClone();
        if (!readOnly)
        {
            Children.Add(Ui.Text("이미지 메모", 18, bold: true));
            var hint = Ui.Text("이 영역에서 Ctrl+V로 이미지를 붙여넣고, 아래에 설명과 쪽수·그림 번호를 적으세요.", 14, "#63636B");
            hint.TextWrapping = TextWrapping.Wrap; Children.Add(hint);
            var actions = Ui.Row();
            actions.Children.Add(Ui.Button("이미지 붙여넣기 · Ctrl+V", () => Paste(true)));
            actions.Children.Add(Ui.Button("이미지 파일 추가", PickFiles)); Children.Add(actions);
            var pasteArea = Ui.Panel(empty, "#F0F5FF"); pasteArea.Focusable = true;
            pasteArea.ToolTip = "클릭 후 Ctrl+V";
            System.Windows.Automation.AutomationProperties.SetName(pasteArea, "이미지 붙여넣기 영역");
            pasteArea.MouseLeftButtonDown += (_, _) => pasteArea.Focus(); Children.Add(pasteArea);
            PreviewKeyDown += (_, e) =>
            {
                if ((e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control) || (e.Key == Key.Insert && Keyboard.Modifiers == ModifierKeys.Shift))
                    Ui.Guard(() => { if (Paste(false)) e.Handled = true; });
            };
            // Handle the TextBox context menu Paste as well as the keyboard shortcut.
            DataObject.AddPastingHandler(this, (_, e) =>
            {
                if (e.DataObject.GetDataPresent(DataFormats.Bitmap) || e.DataObject.GetDataPresent(DataFormats.FileDrop))
                {
                    e.CancelCommand(); Ui.Guard(() => Paste(true));
                }
            });
        }
        Children.Add(cards);
        foreach (var item in images.OfType<JsonObject>()) AddCard(item, readOnly);
        if (readOnly && images.Count == 0) Children.Add(Ui.Text("이미지 메모 없음", 14, "#63636B"));
        UpdateHint();
    }

    void UpdateHint() => empty.Text = images.Count == 0
        ? "아직 이미지가 없습니다. 이곳을 클릭한 뒤 Ctrl+V로 붙여넣으세요."
        : $"이미지 {images.Count}개 · 이곳을 클릭한 뒤 Ctrl+V로 더 추가할 수 있습니다.";

    bool Paste(bool showMessage)
    {
        if (Clipboard.ContainsImage())
        {
            var bitmap = Clipboard.GetImage();
            if (bitmap != null) { AddImage(bitmap); return true; }
        }
        if (Clipboard.ContainsFileDropList())
        {
            var files = Clipboard.GetFileDropList().Cast<string>().Where(IsImageFile).ToArray();
            if (files.Length > 0) { foreach (var file in files) AddFile(file); return true; }
        }
        if (showMessage) MessageBox.Show(Window.GetWindow(this), "복사된 이미지가 없습니다. 그림 또는 화면 캡처를 복사하거나 이미지 파일 추가를 사용하세요.", "Read4Research");
        return false;
    }

    static bool IsImageFile(string path) => new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff" }.Contains(Path.GetExtension(path).ToLowerInvariant());
    void PickFiles()
    {
        var dialog = new OpenFileDialog { Title = "이미지 메모 추가", Filter = "이미지|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff", Multiselect = true };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) foreach (var file in dialog.FileNames) AddFile(file);
    }
    void AddFile(string path)
    {
        if (new FileInfo(path).Length > 20 * 1024 * 1024) throw new InvalidDataException("20MB 이하의 이미지 파일을 선택하세요.");
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        AddImage(decoder.Frames[0]);
    }
    void AddImage(BitmapSource bitmap)
    {
        if ((long)bitmap.PixelWidth * bitmap.PixelHeight > 40_000_000) throw new InvalidDataException("이미지가 너무 큽니다. 필요한 부분을 캡처하거나 크기를 줄여 주세요.");
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream(); encoder.Save(stream);
        var item = store.SaveNoteImage(stream.ToArray());
        images.Add(item); AddCard(item, false); UpdateHint(); changed();
    }

    void AddCard(JsonObject item, bool readOnly)
    {
        var body = new StackPanel(); var card = Ui.Panel(body);
        try
        {
            var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 1200; bitmap.UriSource = new Uri(store.ResolveFile(item.S("path"))); bitmap.EndInit(); bitmap.Freeze();
            body.Children.Add(new Image { Source = bitmap, MaxHeight = 420, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) });
        }
        catch { body.Children.Add(Ui.Text("이미지를 불러오지 못했습니다. 서재 폴더의 이미지 파일과 동기화 상태를 확인하세요.", 14, "#9A4E19")); }
        var actions = Ui.Row(); actions.Children.Add(Ui.Button("원본 이미지 열기", () => Ui.Open(store.ResolveFile(item.S("path")))));
        if (!readOnly) actions.Children.Add(Ui.Button("이미지 메모 삭제", () =>
        {
            images.Remove(item); cards.Children.Remove(card); UpdateHint(); changed();
        }));
        body.Children.Add(actions);
        var caption = Ui.Field(body, "이미지 설명 · 쪽수 / 그림 번호 / 해석", item.S("caption"), true);
        caption.IsReadOnly = readOnly;
        System.Windows.Automation.AutomationProperties.SetName(caption, "이미지 설명");
        if (!readOnly) caption.TextChanged += (_, _) => { item["caption"] = caption.Text; changed(); };
        cards.Children.Add(card);
    }
}
