using System.IO;
using System.Windows;
using Read4Research.Core;

namespace Read4Research.Desktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) => { MessageBox.Show(args.Exception.Message, "Read4Research", MessageBoxButton.OK, MessageBoxImage.Warning); args.Handled = true; };
        try
        {
            var i = Array.IndexOf(e.Args, "--data-root"); var root = i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : AppContext.BaseDirectory;
            if (e.Args.Contains("--convert-test")) { ConvertTest(e.Args); return; }
            new MainWindow(new LibraryStore(root)).Show();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Read4Research 시작 오류"); Shutdown(1); }
    }
    async void ConvertTest(string[] args)
    {
        try { var i = Array.IndexOf(args, "--convert-test"); var result = await PdfConverter.ConvertAsync(args[i + 1], null, CancellationToken.None); File.WriteAllText(args[i + 2], result.ToString()); Shutdown(0); }
        catch (Exception ex) { File.WriteAllText(args.Last(), ex.ToString()); Shutdown(1); }
    }
}
