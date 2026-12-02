using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using m3nuxa.App;
using Image = System.Drawing.Image;

namespace m3nuxa.Editor;

internal static class StepIconFinder
{
    private const int DownloadLimit = 512 * 1024;
    private const int IconSize = 64;
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        UseCookies = false,
        MaxAutomaticRedirections = 5,
        AutomaticDecompression = DecompressionMethods.All
    });
    private static readonly Regex LinkTags = new(
        """<!--.*?(?:-->|$)|<(?:script|style)\b[^>]*>.*?</(?:script|style)\s*>|<(?<tag>link|base)\b(?<attributes>(?:"[^"]*"|'[^']*'|[^"'>])*)>""",
        RegexOptions.IgnoreCase | RegexOptions.Singleline, TimeSpan.FromMilliseconds(250));
    private static readonly Regex Attributes = new(
        """(?<name>[^\s"'=<>/]+)(?:\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s"'=<>]+)))?""",
        RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(250));

    internal static async Task<byte[]?> FindAsync(string source, CancellationToken cancellationToken)
    {
        source = source.Trim();
        // Step templates can depend on a window or selection that only exists at execution time.
        if (source.Contains('{')) return null;
        if (Uri.TryCreate(source, UriKind.Absolute, out var url) && IsWebUrl(url))
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            try { return await FindFaviconAsync(url, timeout.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }
        }

        return await Task.Run(() =>
        {
            var path = Path.GetFullPath(Environment.ExpandEnvironmentVariables(source), AppContext.BaseDirectory);
            if (Path.GetExtension(path).ToLowerInvariant() is not (".exe" or ".dll") || !File.Exists(path)) return null;
            using var icon = ItemIcon.ExtractResource(path);
            return icon is null ? null : ToPng(icon);
        }, cancellationToken).WaitAsync(cancellationToken);
    }

    private static bool IsWebUrl(Uri uri) => uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0;

    private static async Task<byte[]?> FindFaviconAsync(Uri url, CancellationToken cancellationToken)
    {
        var (pageUrl, page) = await DownloadAsync(url, allowPrefix: true, cancellationToken).ConfigureAwait(false);
        if (page is not null && DecodeIcon(page) is { } directIcon) return directIcon;

        var defaultIcon = new Uri(pageUrl, "/favicon.ico");
        var seen = new HashSet<Uri> { defaultIcon };
        var icons = page is null ? [] : ReadIconLinks(pageUrl, Encoding.UTF8.GetString(page));
        foreach (var iconUrl in icons.Where(seen.Add).Take(4).Append(defaultIcon))
        {
            var (_, image) = await DownloadAsync(iconUrl, allowPrefix: false, cancellationToken);
            if (image is not null && DecodeIcon(image) is { } icon) return icon;
        }
        return null;
    }

    private static List<Uri> ReadIconLinks(Uri page, string html)
    {
        List<string> hrefs = [];
        Uri? baseUrl = null;
        try
        {
            foreach (Match tag in LinkTags.Matches(html))
            {
                if (!tag.Groups["tag"].Success) continue;
                string? href = null;
                string? rel = null;
                foreach (Match attribute in Attributes.Matches(tag.Groups["attributes"].Value))
                {
                    if (attribute.Groups["name"].Value.Equals("href", StringComparison.OrdinalIgnoreCase))
                        href ??= WebUtility.HtmlDecode(attribute.Groups["value"].Value);
                    if (attribute.Groups["name"].Value.Equals("rel", StringComparison.OrdinalIgnoreCase))
                        rel ??= attribute.Groups["value"].Value;
                }
                if (string.IsNullOrWhiteSpace(href)) continue;
                if (tag.Groups["tag"].Value.Equals("base", StringComparison.OrdinalIgnoreCase))
                {
                    if (baseUrl is null && Uri.TryCreate(page, href, out var resolved) && IsWebUrl(resolved))
                        baseUrl = resolved;
                }
                else if (rel?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                    .Any(value => value.Equals("icon", StringComparison.OrdinalIgnoreCase)) == true)
                    hrefs.Add(href);
            }
        }
        catch (RegexMatchTimeoutException) { }

        List<Uri> icons = [];
        foreach (var href in hrefs)
            if (Uri.TryCreate(baseUrl ?? page, href, out var uri) && IsWebUrl(uri))
                icons.Add(uri);
        return icons;
    }

    private static async Task<(Uri Url, byte[]? Data)> DownloadAsync(Uri url, bool allowPrefix, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            var finalUrl = response.RequestMessage?.RequestUri ?? url;
            if (!IsWebUrl(finalUrl)) return (url, null);
            if (!response.IsSuccessStatusCode ||
                (!allowPrefix && response.Content.Headers.ContentLength > DownloadLimit)) return (finalUrl, null);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var buffer = new byte[DownloadLimit + 1];
            var count = await stream.ReadAtLeastAsync(buffer.AsMemory(), buffer.Length, false, cancellationToken);
            if (!allowPrefix && count > DownloadLimit) return (finalUrl, null);
            return (finalUrl, buffer[..Math.Min(count, DownloadLimit)]);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            return (url, null);
        }
    }

    private static byte[]? DecodeIcon(byte[] data)
    {
        try
        {
            using var stream = new MemoryStream(data);
            if (data.AsSpan().StartsWith(new byte[] { 0, 0, 1, 0 }))
            {
                using var icon = new Icon(stream, IconSize, IconSize);
                using var bitmap = icon.ToBitmap();
                return ToPng(bitmap);
            }

            var bytes = data.AsSpan();
            if (!bytes.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
                !bytes.StartsWith(new byte[] { 255, 216, 255 }) &&
                !bytes.StartsWith("GIF87a"u8) && !bytes.StartsWith("GIF89a"u8)) return null;
            using var image = Image.FromStream(stream);
            return image.Width > 2048 || image.Height > 2048 ? null : ToPng(image);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or ExternalException or OutOfMemoryException)
        {
            return null;
        }
    }

    private static byte[] ToPng(Image image)
    {
        var scale = Math.Min(1, (double)IconSize / Math.Max(image.Width, image.Height));
        using var bitmap = new Bitmap(Math.Max(1, (int)Math.Round(image.Width * scale)),
            Math.Max(1, (int)Math.Round(image.Height * scale)), PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image, 0, 0, bitmap.Width, bitmap.Height);
        }
        using var output = new MemoryStream();
        bitmap.Save(output, ImageFormat.Png);
        return output.ToArray();
    }
}
