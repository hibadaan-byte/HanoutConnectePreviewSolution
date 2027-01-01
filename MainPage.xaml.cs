namespace HanoutConnectePreview;

public partial class MainPage : ContentPage
{
    private const string AppUrl = "https://appassets.local/index.html";
    private bool _charge;
    private bool _gestionRetour;

    public MainPage()
    {
        InitializeComponent();
        PreviewWebView.HandlerChanged += OnWebViewHandlerChanged;
        Loaded += OnPageLoaded;
    }

    private void OnWebViewHandlerChanged(object? sender, EventArgs e)
    {
        EnsureAndroidCameraBridge();
    }

    private void OnPageLoaded(object? sender, EventArgs e)
    {
        EnsureAndroidCameraBridge();

        if (_charge)
            return;

        _charge = true;
        PreviewWebView.Source = AppUrl;
    }

    private void EnsureAndroidCameraBridge()
    {
#if ANDROID
        if (PreviewWebView.Handler?.PlatformView is Android.Webkit.WebView androidWebView)
        {
            androidWebView.Settings.JavaScriptEnabled = true;
            androidWebView.Settings.DomStorageEnabled = true;
            androidWebView.Settings.DatabaseEnabled = true;
            androidWebView.Settings.AllowFileAccess = true;
            androidWebView.Settings.MediaPlaybackRequiresUserGesture = false;
            androidWebView.Settings.MixedContentMode = Android.Webkit.MixedContentHandling.CompatibilityMode;
            Android.Webkit.CookieManager.Instance?.SetAcceptCookie(true);
            Android.Webkit.CookieManager.Instance?.SetAcceptThirdPartyCookies(androidWebView, true);
            androidWebView.SetWebChromeClient(new CustomWebChromeClient());
        }
#endif
    }

    protected override bool OnBackButtonPressed()
    {
        if (_gestionRetour)
            return true;

        _gestionRetour = true;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                bool handled = false;
                if (PreviewWebView.Handler is not null)
                {
                    var result = await PreviewWebView.EvaluateJavaScriptAsync(
                        "window.__hanoutHandleBack ? window.__hanoutHandleBack() : false");
                    var normalized = result?.Trim().Trim('"');
                    handled = string.Equals(normalized, "true", StringComparison.OrdinalIgnoreCase);
                }

                if (handled)
                    return;

                if (PreviewWebView.CanGoBack)
                {
                    PreviewWebView.GoBack();
                    return;
                }

                var quitter = await DisplayAlertAsync(
                    "Quitter",
                    "Voulez-vous quitter Hanout Connecté ?",
                    "Quitter",
                    "Rester");
                if (quitter)
                {
                    Application.Current?.Quit();
                }
            }
            catch
            {
                if (PreviewWebView.CanGoBack)
                    PreviewWebView.GoBack();
            }
            finally
            {
                _gestionRetour = false;
            }
        });

        return true;
    }
}
