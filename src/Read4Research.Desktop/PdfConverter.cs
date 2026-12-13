using System.IO;
using System.Text;
using Read4Research.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using Windows.Data.Pdf;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Read4Research.Desktop;

public sealed record ConversionResult(string Markdown, int Pages, int OcrPages, int ImageOnlyPages, bool AlreadyExists);
public static class PdfConverter
{
    public static Task<ConversionResult> ConvertAsync(string pdf, IProgress<string>? progress, CancellationToken token) => Task.Run(async () =>
    {
        var md = Path.ChangeExtension(pdf, ".md");
        if (File.Exists(md)) return new ConversionResult(md, 0, 0, 0, true);
        token.ThrowIfCancellationRequested();
        using var doc = UglyToad.PdfPig.PdfDocument.Open(pdf);
        var text = new StringBuilder();
        text.AppendLine("# " + Path.GetFileNameWithoutExtension(pdf)).AppendLine();
        text.AppendLine("[PDF 원문](" + Uri.EscapeDataString(Path.GetFileName(pdf)) + ")").AppendLine();
        text.AppendLine("> PDF에서 자동 변환한 문서입니다. 수식, 표, 다단 읽기 순서와 OCR 결과는 원문과 대조하세요. 변환 완료는 정독 완료를 뜻하지 않습니다.").AppendLine();
        PdfDocument? rendered = null; OcrEngine? engine = null; int ocr = 0, images = 0;
        var assetsName = "_md_assets/" + Guid.NewGuid().ToString("N");
        var assets = Path.Combine(Path.GetDirectoryName(pdf)!, assetsName.Replace('/', Path.DirectorySeparatorChar));
        for (int n = 1; n <= doc.NumberOfPages; n++)
        {
            token.ThrowIfCancellationRequested(); progress?.Report($"{n} / {doc.NumberOfPages}쪽 변환 중");
            var page = doc.GetPage(n); var content = ContentOrderTextExtractor.GetText(page);
            var reliable = content.Count(char.IsLetterOrDigit) >= 40 && content.Count(c => c == '\uFFFD') < Math.Max(3, content.Length / 50);
            text.AppendLine($"## {n}쪽").AppendLine();
            if (reliable) { text.AppendLine(content.Trim()).AppendLine(); continue; }
            if (rendered == null)
            {
                var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(pdf)); rendered = await PdfDocument.LoadFromFileAsync(file);
                engine = OcrEngine.IsLanguageSupported(new Language("en-US")) ? OcrEngine.TryCreateFromLanguage(new Language("en-US")) : OcrEngine.TryCreateFromUserProfileLanguages();
            }
            using var winpage = rendered.GetPage((uint)(n - 1)); using var stream = new InMemoryRandomAccessStream();
            var width = (uint)Math.Min(2200, OcrEngine.MaxImageDimension);
            width = (uint)Math.Min(width, width * winpage.Size.Width / Math.Max(winpage.Size.Width, winpage.Size.Height));
            await winpage.RenderToStreamAsync(stream, new PdfPageRenderOptions { DestinationWidth = width });
            token.ThrowIfCancellationRequested(); Directory.CreateDirectory(assets);
            var name = $"page-{n:0000}.png"; stream.Seek(0);
            using (var reader = new DataReader(stream.GetInputStreamAt(0))) { await reader.LoadAsync((uint)stream.Size); var bytes = new byte[(int)stream.Size]; reader.ReadBytes(bytes); await File.WriteAllBytesAsync(Path.Combine(assets, name), bytes, token); }
            stream.Seek(0); var decoder = await BitmapDecoder.CreateAsync(stream); using var bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            if (engine != null) { var result = await engine.RecognizeAsync(bitmap); content = string.Join(Environment.NewLine, result.Lines.Select(l => l.Text)); ocr++; }
            if (string.IsNullOrWhiteSpace(content)) { images++; text.AppendLine("> 이 페이지의 문자를 추출하지 못했습니다. 아래 원본 이미지를 확인하세요.").AppendLine(); }
            else text.AppendLine("> 자동 OCR · 문자와 수식을 원문 대조하세요.").AppendLine().AppendLine(content.Trim()).AppendLine();
            text.AppendLine($"![{n}쪽 원본]({assetsName}/{name})").AppendLine();
        }
        token.ThrowIfCancellationRequested(); LibraryStore.AtomicText(md, text.ToString());
        return new ConversionResult(md, doc.NumberOfPages, ocr, images, false);
    }, token);
}
