using Android.Graphics;
using Android.Webkit;
using Microsoft.Maui.ApplicationModel;

namespace HanoutConnectePreview;

public sealed class CustomWebChromeClient : WebChromeClient
{
    private static Bitmap? _emptyPoster;

    public override void OnPermissionRequest(PermissionRequest? request)
    {
        if (request is null)
            return;

        var resources = request.GetResources();
        if (resources is null || resources.Length == 0)
        {
            request.Deny();
            return;
        }

        bool needsCamera = resources.Contains(PermissionRequest.ResourceVideoCapture);
        bool needsMic = resources.Contains(PermissionRequest.ResourceAudioCapture);
        if (!needsCamera && !needsMic)
        {
            request.Grant(resources);
            return;
        }

        var activity = MainActivity.Instance;
        bool hasCamera = !needsCamera || (activity is not null &&
            activity.CheckSelfPermission(Android.Manifest.Permission.Camera) ==
            Android.Content.PM.Permission.Granted);
        bool hasMic = !needsMic || (activity is not null &&
            activity.CheckSelfPermission(Android.Manifest.Permission.RecordAudio) ==
            Android.Content.PM.Permission.Granted);

        if (hasCamera && hasMic)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    request.Grant(resources);
                }
                catch
                {
                    request.Deny();
                }
            });
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                bool grantedAll = true;
                if (!hasCamera)
                {
                    var camStatus = await Permissions.RequestAsync<Permissions.Camera>();
                    if (camStatus != PermissionStatus.Granted) grantedAll = false;
                }
                if (!hasMic)
                {
                    var micStatus = await Permissions.RequestAsync<Permissions.Microphone>();
                    if (micStatus != PermissionStatus.Granted) grantedAll = false;
                }

                if (grantedAll)
                {
                    request.Grant(resources);
                }
                else
                {
                    request.Deny();
                }
            }
            catch
            {
                request.Deny();
            }
        });
    }

    public override void OnGeolocationPermissionsShowPrompt(
        string? origin,
        GeolocationPermissions.ICallback? callback)
    {
        if (callback is null || string.IsNullOrEmpty(origin))
            return;

        var activity = MainActivity.Instance;
        if (activity is not null &&
            (activity.CheckSelfPermission(Android.Manifest.Permission.AccessFineLocation) ==
             Android.Content.PM.Permission.Granted ||
             activity.CheckSelfPermission(Android.Manifest.Permission.AccessCoarseLocation) ==
             Android.Content.PM.Permission.Granted))
        {
            callback.Invoke(origin, true, false);
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                callback.Invoke(origin, status == PermissionStatus.Granted, false);
            }
            catch
            {
                callback.Invoke(origin, false, false);
            }
        });
    }

    public override Bitmap? DefaultVideoPoster =>
        _emptyPoster ??= Bitmap.CreateBitmap(1, 1, Bitmap.Config.Argb8888!);

    public override bool OnShowFileChooser(
        Android.Webkit.WebView? webView,
        IValueCallback? filePathCallback,
        FileChooserParams? fileChooserParams)
    {
        if (filePathCallback is null || MainActivity.Instance is null)
            return false;

        MainActivity.Instance.OpenFileChooser(filePathCallback, fileChooserParams);
        return true;
    }
}
