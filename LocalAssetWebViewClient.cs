#if ANDROID
using Android.Content;
using Android.Webkit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace HanoutConnectePreview;

/// <summary>
/// Hérite de MauiWebViewClient afin de ne pas casser le cycle de vie MAUI
/// et sert le build web embarqué dans Resources/Raw/ sous https://appassets.local/
/// 100 % hors ligne (modules ES, Tailwind CSS, images locales, localStorage).
/// </summary>
public sealed class LocalAssetWebViewClient : MauiWebViewClient
{
    public const string VirtualHost = "appassets.local";
    private readonly Context _context;

    public LocalAssetWebViewClient(WebViewHandler handler, Context context) : base(handler)
    {
        _context = context;
    }

    public override WebResourceResponse? ShouldInterceptRequest(Android.Webkit.WebView? view, IWebResourceRequest? request)
    {
        var uri = request?.Url;
        if (uri is not null && string.Equals(uri.Host, VirtualHost, StringComparison.OrdinalIgnoreCase))
        {
            var rawPath = (uri.EncodedPath ?? string.Empty).TrimStart('/');
            if (string.IsNullOrWhiteSpace(rawPath))
                rawPath = "index.html";

            rawPath = Uri.UnescapeDataString(rawPath);
            if (rawPath.Contains("..", StringComparison.Ordinal))
                return null;

            return OpenAssetResponse(rawPath) ?? OpenAssetResponse("index.html");
        }

        return base.ShouldInterceptRequest(view, request);
    }

    public override bool ShouldOverrideUrlLoading(Android.Webkit.WebView? view, IWebResourceRequest? request)
    {
        var uri = request?.Url;
        if (uri is not null && !string.Equals(uri.Host, VirtualHost, StringComparison.OrdinalIgnoreCase))
        {
            var scheme = uri.Scheme?.ToLowerInvariant() ?? string.Empty;
            var host = uri.Host?.ToLowerInvariant() ?? string.Empty;

            if (scheme == "whatsapp" || host == "wa.me" || host == "api.whatsapp.com")
            {
                try
                {
                    var waIntent = new Intent(Intent.ActionView, uri);
                    waIntent.AddFlags(ActivityFlags.NewTask);
                    _context.StartActivity(waIntent);
                    return true;
                }
                catch
                {
                    if (scheme == "whatsapp")
                    {
                        var phone = uri.GetQueryParameter("phone");
                        var text = uri.GetQueryParameter("text");
                        var fallback = string.IsNullOrWhiteSpace(phone)
                            ? $"https://api.whatsapp.com/send?text={Uri.EscapeDataString(text ?? string.Empty)}"
                            : $"https://api.whatsapp.com/send?phone={Uri.EscapeDataString(phone)}&text={Uri.EscapeDataString(text ?? string.Empty)}";
                        try
                        {
                            var webIntent = new Intent(Intent.ActionView, Android.Net.Uri.Parse(fallback));
                            webIntent.AddFlags(ActivityFlags.NewTask);
                            _context.StartActivity(webIntent);
                        }
                        catch
                        {
                            // Ignore si aucun navigateur externe n'est disponible
                        }
                    }
                    return true;
                }
            }

            try
            {
                var intent = new Intent(Intent.ActionView, uri);
                intent.AddFlags(ActivityFlags.NewTask);
                _context.StartActivity(intent);
            }
            catch
            {
                // Ignore si aucun navigateur externe n'est disponible
            }
            return true;
        }

        return base.ShouldOverrideUrlLoading(view, request);
    }

    private WebResourceResponse? OpenAssetResponse(string assetPath)
    {
        try
        {
            var stream = _context.Assets?.Open(assetPath);
            if (stream is null)
                return null;

            return new WebResourceResponse(GetMimeType(assetPath), "UTF-8", stream);
        }
        catch (Java.IO.FileNotFoundException)
        {
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static string GetMimeType(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext switch
        {
            ".html" or ".htm" => "text/html",
            ".js" or ".mjs" => "text/javascript",
            ".css" => "text/css",
            ".json" => "application/json",
            ".svg" => "image/svg+xml",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".ico" => "image/x-icon",
            ".woff2" => "font/woff2",
            ".woff" => "font/woff",
            ".ttf" => "font/ttf",
            _ => "application/octet-stream"
        };
    }
}
#endif
