using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Android.Webkit;
using Microsoft.Maui.ApplicationModel;

namespace HanoutConnectePreview;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private const int FileChooserRequestCode = 9001;
    private IValueCallback? _pendingFileCallback;
    private Android.Net.Uri? _cameraImageUri;

    public static MainActivity? Instance { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Instance = this;
        base.OnCreate(savedInstanceState);

        if (Window is not null && OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            Window.InsetsController?.SetSystemBarsAppearance(
                (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars,
                (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars);
        }
    }

    protected override void OnPause()
    {
        try
        {
            CookieManager.Instance?.Flush();
        }
        catch
        {
            // Ignore flush errors
        }
        base.OnPause();
    }

    public override void OnRequestPermissionsResult(
        int requestCode,
        string[] permissions,
        Permission[] grantResults)
    {
        Platform.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
    }

    public async void OpenFileChooser(
        IValueCallback filePathCallback,
        WebChromeClient.FileChooserParams? fileChooserParams)
    {
        ClearPendingCallback();
        _pendingFileCallback = filePathCallback;

        try
        {
            bool captureOnly = fileChooserParams?.IsCaptureEnabled == true;
            Intent? cameraIntent = null;

            if (captureOnly)
            {
                var cameraPermission = await Permissions.RequestAsync<Permissions.Camera>();
                if (cameraPermission == PermissionStatus.Granted)
                {
                    cameraIntent = CreateCameraCaptureIntent();
                }
                else
                {
                    ClearPendingCallback();
                    return;
                }
            }
            else if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                var cameraStatus = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (cameraStatus == PermissionStatus.Granted)
                {
                    cameraIntent = CreateCameraCaptureIntent();
                }
            }

            if (captureOnly && cameraIntent is not null)
            {
                StartActivityForResult(cameraIntent, FileChooserRequestCode);
                return;
            }

            var contentIntent = new Intent(Intent.ActionGetContent);
            contentIntent.AddCategory(Intent.CategoryOpenable);
            contentIntent.SetType("image/*");

            var chooser = Intent.CreateChooser(contentIntent, "Choisir une image produit");
            if (chooser is null)
            {
                ClearPendingCallback();
                return;
            }

            if (cameraIntent is not null)
            {
                chooser.PutExtra(Intent.ExtraInitialIntents, new IParcelable[] { cameraIntent });
            }

            StartActivityForResult(chooser, FileChooserRequestCode);
        }
        catch
        {
            CleanupCameraUri();
            ClearPendingCallback();
        }
    }

    private Intent? CreateCameraCaptureIntent()
    {
        var values = new ContentValues();
        values.Put(MediaStore.IMediaColumns.DisplayName, $"hanout_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}.jpg");
        values.Put(MediaStore.IMediaColumns.MimeType, "image/jpeg");
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
        {
            values.Put(MediaStore.IMediaColumns.RelativePath, "Pictures/HanoutConnecte");
        }

        _cameraImageUri = ContentResolver?.Insert(MediaStore.Images.Media.ExternalContentUri!, values);
        if (_cameraImageUri is null)
            return null;

        var intent = new Intent(MediaStore.ActionImageCapture);
        intent.PutExtra(MediaStore.ExtraOutput, _cameraImageUri);
        intent.AddFlags(ActivityFlags.GrantWriteUriPermission | ActivityFlags.GrantReadUriPermission);
        return intent;
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        if (requestCode != FileChooserRequestCode)
            return;

        Android.Net.Uri[]? results = null;

        if (resultCode == Result.Ok)
        {
            if (data?.ClipData is { ItemCount: > 0 } clip)
            {
                var list = new List<Android.Net.Uri>();
                for (int i = 0; i < clip.ItemCount; i++)
                {
                    var uri = clip.GetItemAt(i)?.Uri;
                    if (uri is not null)
                        list.Add(uri);
                }
                if (list.Count > 0)
                    results = list.ToArray();
            }
            else if (data?.Data is not null)
            {
                results = new[] { data.Data };
            }
            else if (_cameraImageUri is not null)
            {
                results = new[] { _cameraImageUri };
                _cameraImageUri = null;
            }
        }

        if (_cameraImageUri is not null)
        {
            CleanupCameraUri();
        }

        var callback = _pendingFileCallback;
        _pendingFileCallback = null;
        callback?.OnReceiveValue(results);
    }

    private void ClearPendingCallback()
    {
        if (_pendingFileCallback is not null)
        {
            _pendingFileCallback.OnReceiveValue(null);
            _pendingFileCallback = null;
        }
    }

    private void CleanupCameraUri()
    {
        try
        {
            if (_cameraImageUri is not null)
            {
                ContentResolver?.Delete(_cameraImageUri, null, null);
                _cameraImageUri = null;
            }
        }
        catch
        {
            _cameraImageUri = null;
        }
    }
}
