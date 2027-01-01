using Microsoft.Extensions.Logging;

namespace HanoutConnectePreview;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureMauiHandlers(_ =>
            {
#if ANDROID
                Microsoft.Maui.Handlers.WebViewHandler.Mapper.AppendToMapping(
                    nameof(Android.Webkit.WebViewClient),
                    (handler, _) =>
                    {
                        var webView = handler.PlatformView;
                        if (webView.Context is null || handler is not Microsoft.Maui.Handlers.WebViewHandler webViewHandler)
                            return;

                        webView.Settings.JavaScriptEnabled = true;
                        webView.Settings.DomStorageEnabled = true;
                        webView.Settings.DatabaseEnabled = true;
                        webView.Settings.AllowFileAccess = true;
                        webView.Settings.MediaPlaybackRequiresUserGesture = false;
                        webView.Settings.MixedContentMode = Android.Webkit.MixedContentHandling.CompatibilityMode;
                        webView.SetWebViewClient(new LocalAssetWebViewClient(webViewHandler, webView.Context));
                    });

                Microsoft.Maui.Handlers.WebViewHandler.Mapper.AppendToMapping(
                    nameof(Android.Webkit.WebChromeClient),
                    (handler, _) =>
                    {
                        handler.PlatformView.SetWebChromeClient(new CustomWebChromeClient());
                    });
#endif
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
