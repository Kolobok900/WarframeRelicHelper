using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using System.Net;
using Windows.Media.Ocr;
using System.Drawing;
using FuzzySharp;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using WarframeRelicHelper.Interfaces;

namespace WarframeRelicHelper;
public partial class MainWindow : Window
{
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TRANSPARENT = 0x00000020;
    const int HOTKEY_SCAN = 9000;
    const int HOTKEY_TOGGLE = 9001;
    const int HOTKEY_EXIT = 9002;
    const int MOD_SHIFT = 0x0004;
    const int VK_F9 = 0x78;
    const int VK_F8 = 0x77;
    

    private readonly IMarketService _marketService;
    private readonly IOcrService _ocrService;
    private IntPtr _windowHandle;
    private bool _isScanning = false;
    private OcrEngine engine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
    public MainWindow(IMarketService marketService, IOcrService ocrService)
    {
        InitializeComponent();
        
        _ocrService = ocrService;
        _marketService = marketService;

        CloudflareBypasser.NavigationCompleted += OnNavigationCompleted;

        string itemUrl = "https://api." + "warframe.market" + "/v2/items";
        CloudflareBypasser.Source = new Uri(itemUrl);
    }

    private async void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        var baseUri = new Uri("https://api." + "warframe.market" + "/v2/");

        string rawJson = await CloudflareBypasser.ExecuteScriptAsync("document.body.innerText");
        string cleanJson = JsonSerializer.Deserialize<string>(rawJson) ?? "";

        if (!cleanJson.TrimStart().StartsWith("{"))
        {
            StatusText.Text = "Doing CloudFlare check...(if checkbox will show press it)";
            return;
        }

        var webViewCookies = await CloudflareBypasser.CoreWebView2.CookieManager.GetCookiesAsync(baseUri.GetLeftPart(UriPartial.Authority));
        string userAgent = CloudflareBypasser.CoreWebView2.Settings.UserAgent;
        var cookieContainer = new CookieContainer();

        foreach (var cookie in webViewCookies)
        {
            cookieContainer.Add(new Cookie(cookie.Name, cookie.Value, cookie.Path, cookie.Domain));
        }

        _marketService.Initialize(cookieContainer, userAgent);

        CloudflareBypasser.NavigationCompleted -= OnNavigationCompleted;
        
        CloudflareBypasser.Visibility = Visibility.Collapsed;

        SetWindowLong(_windowHandle, GWL_EXSTYLE, GetWindowLong(_windowHandle, GWL_EXSTYLE) | WS_EX_TRANSPARENT);

        int? count = _marketService.GetAllPrimeItems(cleanJson);
        StatusText.Text = $"Check was done! Loading item base. Loaded: {count}";
        ResultText.Text = "Ready! [F9] Scan | [F8] Hide | [Shift+F8] Exit";
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _windowHandle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_windowHandle)?.AddHook(HwndHook);

        RegisterHotKey(_windowHandle, HOTKEY_SCAN, 0x0000, VK_F9);

        RegisterHotKey(_windowHandle, HOTKEY_TOGGLE, 0x0000, VK_F8);
    
        RegisterHotKey(_windowHandle, HOTKEY_EXIT, MOD_SHIFT, VK_F8 );
    }
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        UnregisterHotKey(_windowHandle, HOTKEY_SCAN);
        UnregisterHotKey(_windowHandle, HOTKEY_TOGGLE);
        UnregisterHotKey(_windowHandle, HOTKEY_EXIT);
        try
        {
            CloudflareBypasser?.Dispose();
        }
        catch { }
    }
    private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (msg == WM_HOTKEY)
        {
            switch(wParam.ToInt32())
            {
                case HOTKEY_SCAN:
                    {
                        ScanRewardsAsync();
                        handled = true;
                        break;
                    }
                    case HOTKEY_TOGGLE:
                    {
                        ToggleOverlay();
                        handled = true;
                        break;
                    }
                    case HOTKEY_EXIT:
                    {
                        this.Close();
                        handled = true;
                        break;
                    }
            }
            
        }

        return IntPtr.Zero;
    }

    private void ToggleOverlay()
    {
        if (CloudflareBypasser.Visibility == Visibility.Visible)
        {
            return;
        }
        if (this.Visibility == Visibility.Visible)
        {
            this.Visibility = Visibility.Hidden;
            return;
        }
        if(this.Visibility == Visibility.Hidden)
        {
            this.Visibility = Visibility.Visible;
            return;
        }
    }

    private async void ScanRewardsAsync()
    {
        if (engine == null)
        {
            StatusText.Text = "Error: English OCR pack not installed in Windows!";
            return;
        }
        try
        {
            if(CloudflareBypasser.Visibility == Visibility.Visible)
            {
                return;
            }
            this.Visibility = Visibility.Visible;
            if (_isScanning)
            {
                return;
            }
            _isScanning = true;
            ResultText.Text = "";

            using var bmp = _ocrService.CaptureRewardsArea();

            var rewards = await _ocrService.RecognizeBitmapAsync(bmp, engine);

            var tasks = rewards.Select(async reward =>
            {
                try
                {
                   var info = await _marketService.GetPriceByRawNameAsync(reward.ToString());
                    if(info == null)
                    {
                        return $"{reward} | ? pl. | ? duc.";
                    }
                    if (info.Value.Platinum == 0 && info.Value.Ducats == 0)
                    {
                        return $"{reward} | Forma (Untradeable)";
                    }
                    if (info.Value.Platinum == null)
                    {
                        return $"{reward} | ? pl. | {info.Value.Ducats} duc. ";
                    }
                    else
                    {
                        return $"{reward} | {info.Value.Platinum} pl. | {info.Value.Ducats} duc. ";
                    }
                }
                catch
                {
                   return $"{reward} | ? pl. | ? duc.";
                }
            });
            var results = await Task.WhenAll(tasks);

            ResultText.Text = string.Join("\n", results);
        }
        finally
        {
            _isScanning = false;
        }
       
    }

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int index, int newStyle);
}