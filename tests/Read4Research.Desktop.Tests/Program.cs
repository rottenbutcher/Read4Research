using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Read4Research.Core;
using Read4Research.Desktop;

internal static class Program
{
    static int count;
    static void Check(bool condition, string label) { if (!condition) throw new Exception(label); Console.WriteLine("PASS: " + label); count++; }
    static object Field(object obj, string name) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(obj)!;
    static void Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(obj, args);
    static IEnumerable<T> Children<T>(DependencyObject parent) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            if (child is T match) yield return match;
            foreach (var descendant in Children<T>(child)) yield return descendant;
        }
    }
    static void WaitForAutosave()
    {
        var frame = new DispatcherFrame(); var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame);
    }
    [STAThread]
    static int Main()
    {
        var app = new App(); app.InitializeComponent(); app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try
        {
            var root = Path.Combine(Path.GetTempPath(), "Read4Research-desktop-tests-" + Guid.NewGuid().ToString("N"));
            var store = new LibraryStore(root);
            store.Append("paper.add", new() { ["paper"] = new JsonObject { ["id"] = "U-test", ["title"] = "Image test", ["notes"] = "Existing notes", ["status"] = "unread", ["versions"] = new JsonArray() } });
            var main = new MainWindow(store); main.Show(); main.Hide(); var window = new PaperWindow(main, "U-test");
            var editor = (ImageNotesEditor)Field(window, "imageNotes");
            var bitmap = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, Enumerable.Repeat((byte)255, 16).ToArray(), 8);
            Call(editor, "AddImage", bitmap); Call(editor, "AddImage", bitmap);
            var captions = Children<TextBox>(editor).ToList(); captions[0].Text = "Fig. 11 · 7쪽\n전단변형률 비교"; captions[1].Text = "두 번째 그림";
            WaitForAutosave();
            var saved = new LibraryStore(root).Read().Papers["U-test"];
            Check(saved.A("imageNotes").Count == 2 && saved.A("imageNotes")[0].S("caption") == captions[0].Text, "WPF image notes and captions autosave");
            Check(saved.S("notes") == "Existing notes", "image edits preserve existing text notes");
            window.Close();
            var reopened = new PaperWindow(main, "U-test"); var reopenedEditor = (ImageNotesEditor)Field(reopened, "imageNotes");
            Check(Children<Image>(reopenedEditor).Count() == 2 && Children<TextBox>(reopenedEditor).First().Text == captions[0].Text, "reopened detail renders both images and captions");
            var path = store.ResolveFile(saved.A("imageNotes")[0].S("path"));
            using (var file = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Check(file.Length > 0, "image preview releases file handle for synchronization");
            Children<TextBox>(reopenedEditor).First().Text = "Saved immediately on close"; reopened.Close();
            Check(store.Read().Papers["U-test"].A("imageNotes")[0].S("caption") == "Saved immediately on close", "closing detail flushes pending caption edits");
            var history = new ImageNotesEditor(store, saved.A("imageNotes"), () => { }, true);
            Check(Children<TextBox>(history).All(t => t.IsReadOnly) && Children<Image>(history).Count() == 2, "history renders immutable image captions");
            var missing = (JsonArray)saved.A("imageNotes").DeepClone(); missing[0]!["path"] = "paper_all/_note_images/missing.png";
            var missingEditor = new ImageNotesEditor(store, missing, () => { });
            Check(Children<TextBlock>(missingEditor).Any(t => t.Text.Contains("불러오지")) && Children<TextBox>(missingEditor).Count() == 2, "missing synced image leaves captions editable");
            main.Close(); Console.WriteLine($"{count} desktop checks passed. {root}"); app.Shutdown(); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); app.Shutdown(); return 1; }
    }
}
