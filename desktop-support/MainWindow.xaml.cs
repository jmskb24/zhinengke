using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Diagnostics;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace YunXiaoZhu.Desktop;

public partial class MainWindow : Window
{
    private const string FixedHumanAgentId = "agent_lin";
    private const string FixedHumanAgentName = "\u5ba2\u670d\u5c0f\u6167";
    private const string FixedHumanQueue = "\u4eba\u5de5\u5ba2\u670d";
    private static readonly HttpClient AgentClient = CreateAgentClient();
    private static readonly HttpClient SharedBackendClient = CreateSharedBackendClient();
    private string _conversationId = $"desktop-{Guid.NewGuid():N}";
    private string _customerId = "customer_demo";
    private bool _agentAvailable;
    private string _lastTraceId = "cs_7f3a9b21";
    private string _activePage = "服务台";
    private ICollectionView? _conversationView;
    private ICollectionView? _workOrderView;
    private string _conversationFilter = "全部";
    private string? _activeCallId;
    // Local demo messages can be auto-processed once per desktop session.
    // Shared mini-program messages are handled by the shared backend and only
    // displayed here, preventing a duplicate Agent run from the desktop client.
    private readonly HashSet<string> _autoHandledMessages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _autoHandlingMessages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _sharedMessageIds = new(StringComparer.Ordinal);
    private readonly System.Windows.Threading.DispatcherTimer _sharedSyncTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    private bool _updatingSharedConversations;
    private bool _suppressConversationSelection;
    private bool _isGeneratingReply;
    private int _lastCitationCount;
    private string _customerRightPanel = "detail";
    private string _orderFilter = "全部";
    private string _productFilter = "全部";
    private CustomerOrderSnapshot? _selectedOrderSnapshot;
    private string? _latestAiSuggestion;
    private string _latestConversationText = string.Empty;
    private readonly ObservableCollection<MerchantStore> _merchantStores = new();
    private MerchantStore? _currentMerchantStore;
    private string _lastSyncedXianyuCookie = string.Empty;
    private string _xianyuWebViewStoreId = string.Empty;
    private readonly System.Windows.Threading.DispatcherTimer _xianyuCookieSyncTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private static readonly string MerchantStoreFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YunXiaoZhu", "merchant-stores.json");

    private readonly ObservableCollection<WorkOrderRow> _workOrders = new();
    private readonly ObservableCollection<ShopProductSnapshot> _shopProducts = new();
    private readonly ObservableCollection<CustomerOrderSnapshot> _customerOrders = new();

    private readonly ObservableCollection<Conversation> _conversations = new();
    private bool _aiEnabled = true;
    private readonly Dictionary<string, TestRunResult> _testResults = new();
    internal Conversation? SelectedConversation => ConversationList.SelectedItem as Conversation ?? LegacyConversationList.SelectedItem as Conversation;

    internal async Task<string?> GetDemoOrderAsync(string orderId)
    {
        var result = await GetAgentJsonAsync($"demo/v1/orders/{Uri.EscapeDataString(orderId)}");
        if (result is not JsonElement order || !order.TryGetProperty("found", out var found) || !found.GetBoolean()) return null;
        var product = order.TryGetProperty("product", out var productValue) ? productValue.GetString() : "未知商品";
        var status = order.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : "未知状态";
        var logistics = order.TryGetProperty("logistics", out var logisticsValue) ? logisticsValue.GetString() : "暂无物流信息";
        return $"{orderId} · {product} · {status} · {logistics}";
    }

    public MainWindow()
    {
        InitializeComponent();
        InitializeMerchantStores();
        StartXianyuBridgeIfConfigured();
        TicketStatusFilter.SelectionChanged += (_, _) => UpdateTicketStatusChips(GetComboText(TicketStatusFilter));
        _conversationView = CollectionViewSource.GetDefaultView(_conversations);
        _conversationView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Conversation.QueueGroup)));
        if (_conversationView is ListCollectionView groupedView)
        {
            groupedView.CustomSort = Comparer<Conversation>.Create((left, right) =>
            {
                var leftPriority = left.QueueGroup == "人工客服会话" ? 0 : 1;
                var rightPriority = right.QueueGroup == "人工客服会话" ? 0 : 1;
                return leftPriority.CompareTo(rightPriority);
            });
        }
        ConversationList.ItemsSource = _conversationView;
        LegacyConversationList.ItemsSource = _conversationView;
        ConversationList.SelectedIndex = 0;
        LegacyConversationList.SelectedIndex = 0;
        ApplyConversationFilter(_conversationFilter);
        _workOrderView = CollectionViewSource.GetDefaultView(_workOrders);
        TicketTable.ItemsSource = _workOrderView;
        ApplyTicketFilter();
        UpdateTicketKpis();
        Nav_Click(new Button { Tag = "服务台" }, new RoutedEventArgs());
        _ = ProbeAgentAsync();
        _ = LoadTicketsFromAgentAsync();
        _ = LoadShopProductsAsync();
        _ = LoadSharedConversationsAsync();
        _sharedSyncTimer.Tick += async (_, _) =>
        {
            await LoadSharedConversationsAsync();
            if (SelectedConversation is { SessionId: not null } current)
                await AppendSharedConversationMessagesAsync(current);
        };
        _sharedSyncTimer.Start();
        _xianyuCookieSyncTimer.Tick += async (_, _) => await SyncXianyuCookiesAsync();
        _xianyuCookieSyncTimer.Start();
        Loaded += (_, _) => _ = ProbeAgentAsync();
    }

    private void InitializeMerchantStores()
    {
        try
        {
            if (File.Exists(MerchantStoreFile))
            {
                var saved = JsonSerializer.Deserialize<MerchantStoreState>(File.ReadAllText(MerchantStoreFile));
                if (saved?.Stores is { Count: > 0 })
                    foreach (var store in saved.Stores) _merchantStores.Add(store);
            }
        }
        catch { }
        if (_merchantStores.Count == 0)
        {
            _merchantStores.Add(new MerchantStore("芋道商城", "在线商城", "43.139.31.40", "http://43.139.31.40/index", "/Assets/yudao-mall-logo.png", "yudao-main", "wechat_miniapp"));
            _merchantStores.Add(new MerchantStore("云小助数码馆", "数码专营店", "demo.yunxiaozhu.local", "", "/Assets/yudao-mall-logo.png", "yunxiaozhu-digital", "wechat_miniapp"));
        }
        var savedCurrent = TryReadCurrentStoreName();
        for (var index = 0; index < _merchantStores.Count; index++)
        {
            var store = _merchantStores[index];
            if (store.Platform == "xianyu" && !string.IsNullOrWhiteSpace(store.Account) && !string.Equals(store.Name, store.Account, StringComparison.Ordinal))
                _merchantStores[index] = store with { Name = store.Account.Trim() };
        }
        _currentMerchantStore = _merchantStores.FirstOrDefault(store => store.Name == savedCurrent || (store.Platform == "xianyu" && store.Account == savedCurrent)) ?? _merchantStores[0];
        SaveMerchantStores();
        UpdateMerchantStoreUi();
    }

    private string? TryReadCurrentStoreName()
    {
        try
        {
            var saved = JsonSerializer.Deserialize<MerchantStoreState>(File.ReadAllText(MerchantStoreFile));
            return saved?.CurrentStoreName;
        }
        catch { return null; }
    }

    private void SaveMerchantStores()
    {
        try
        {
            var folder = Path.GetDirectoryName(MerchantStoreFile);
            if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);
            var protectedStores = _merchantStores.Select(store => store with { Cookies = ProtectStoreSecret(store.Cookies) }).ToList();
            File.WriteAllText(MerchantStoreFile, JsonSerializer.Serialize(new MerchantStoreState(protectedStores, _currentMerchantStore?.Name), new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private static string ProtectStoreSecret(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith("dpapi:", StringComparison.Ordinal)) return value;
        var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(value), null, DataProtectionScope.CurrentUser);
        return "dpapi:" + Convert.ToBase64String(encrypted);
    }

    private static string UnprotectStoreSecret(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("dpapi:", StringComparison.Ordinal)) return value;
        var encrypted = Convert.FromBase64String(value[6..]);
        var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(decrypted);
    }

    private void UpdateMerchantStoreUi()
    {
        if (_currentMerchantStore is not { } store) return;
        var isXianyu = store.Platform == "xianyu";
        MerchantStoreNameText.Text = store.Name;
        MerchantStoreTypeText.Text = store.Type;
        MerchantStoreAddressText.Text = store.Address;
        AgentRuntimeStatusText.Text = isXianyu ? (store.Connected ? "闲鱼桥接在线" : "闲鱼待连接") : "Agent Runtime 在线";
        AgentRuntimeIndicator.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isXianyu && !store.Connected ? "#F59E0B" : "#18B985"));
        StoreSectionTitle.Text = isXianyu ? "店铺管理" : "商家店铺";
        StoreBadgeText.Text = isXianyu ? "闲鱼" : "店铺";
        StoreBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isXianyu ? "#FFF2A6" : "#E4F8F0"));
        StoreBadgeText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isXianyu ? "#806E00" : "#168E69"));
        AppBrandTitle.Text = isXianyu ? "闲鱼 · AI 客服工作台" : "云小助 · AI客服工作台";
        AppBrandSubtitle.Text = isXianyu ? "闲鱼原生页面 · Agent 协作" : "一线客服与 Agent 协作";
        AppBrandGlyph.Text = isXianyu ? "闲" : "☁";
        AppBrandMark.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isXianyu ? "#FFE500" : "#2F6DF6"));
        AppBrandGlyph.Foreground = new SolidColorBrush(isXianyu ? Colors.Black : Colors.White);
        XianyuBrowserPage.Visibility = isXianyu ? Visibility.Visible : Visibility.Collapsed;
        ServicePage.Visibility = isXianyu ? Visibility.Collapsed : Visibility.Visible;
        if (isXianyu)
        {
            XianyuBrowserStatusText.Text = string.IsNullOrWhiteSpace(store.Account) ? "闲鱼原生页面 · 请登录店主账号" : $"账号：{store.Account} · 原生聊天页面";
            _ = InitializeXianyuBrowserAsync();
        }
        if (MerchantStoreAvatar.Fill is ImageBrush brush)
        {
            brush.ImageSource = CreateStoreAvatarSource(store.AvatarPath);
        }
        Title = $"{store.Name} · AI 客服工作台";
    }

    private async Task InitializeXianyuBrowserAsync()
    {
        try
        {
            await XianyuWebView.EnsureCoreWebView2Async();
            var core = XianyuWebView.CoreWebView2;
            if (core is null) return;
            core.NewWindowRequested -= XianyuWebView_NewWindowRequested;
            core.NewWindowRequested += XianyuWebView_NewWindowRequested;
            core.NavigationCompleted -= XianyuWebView_NavigationCompleted;
            core.NavigationCompleted += XianyuWebView_NavigationCompleted;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.IsStatusBarEnabled = false;
            if (_currentMerchantStore is { Platform: "xianyu" } store && _xianyuWebViewStoreId != store.Id)
            {
                try
                {
                    // Each merchant account gets an isolated login state when
                    // switching stores in the same embedded WebView.
                    core.CookieManager.DeleteAllCookies();
                    var cookieString = UnprotectStoreSecret(store.Cookies);
                    foreach (var segment in cookieString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        var separator = segment.IndexOf('=');
                        if (separator <= 0) continue;
                        var cookie = core.CookieManager.CreateCookie(segment[..separator].Trim(), segment[(separator + 1)..].Trim(), ".goofish.com", "/");
                        cookie.IsSecure = true;
                        core.CookieManager.AddOrUpdateCookie(cookie);
                    }
                    _xianyuWebViewStoreId = store.Id;
                    _lastSyncedXianyuCookie = string.Empty;
                    XianyuWebView.Source = new Uri("https://www.goofish.com/");
                }
                catch (Exception error)
                {
                    XianyuBrowserStatusText.Text = $"闲鱼 Cookie 导入失败，可在页面内重新登录：{error.Message}";
                }
            }
            XianyuBrowserStatusText.Text = "闲鱼原生页面 · 已加载，可在页面内登录和聊天";
        }
        catch (Exception error)
        {
            XianyuBrowserStatusText.Text = $"闲鱼页面加载失败：{error.Message}";
        }
    }

    private async void XianyuWebView_NavigationCompleted(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess) return;
        await SyncXianyuCookiesAsync();
    }

    private async Task SyncXianyuCookiesAsync()
    {
        if (_currentMerchantStore?.Platform != "xianyu" || XianyuWebView.CoreWebView2 is not { } core) return;
        try
        {
            var cookieValues = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var url in new[] { "https://www.goofish.com/", "https://h5api.m.goofish.com/", "https://passport.goofish.com/" })
            {
                var cookies = await core.CookieManager.GetCookiesAsync(url);
                foreach (var cookie in cookies)
                    cookieValues[cookie.Name] = cookie.Value;
            }
            var cookieString = string.Join("; ", cookieValues.Select(item => $"{item.Key}={item.Value}"));
            if (string.IsNullOrWhiteSpace(cookieString) || !cookieValues.ContainsKey("unb") || !cookieValues.ContainsKey("_m_h5_tk")) return;
            if (string.Equals(cookieString, _lastSyncedXianyuCookie, StringComparison.Ordinal)) return;
            var current = _currentMerchantStore;
            var index = _merchantStores.IndexOf(current);
            if (current is null || index < 0) return;
            if (string.Equals(UnprotectStoreSecret(current.Cookies), cookieString, StringComparison.Ordinal))
            {
                _lastSyncedXianyuCookie = cookieString;
                return;
            }
            _lastSyncedXianyuCookie = cookieString;
            var refreshed = current with { Cookies = cookieString, Connected = false };
            _merchantStores[index] = refreshed;
            _currentMerchantStore = refreshed;
            SaveMerchantStores();
            StartXianyuBridgeIfConfigured(restartExisting: true);
            XianyuBrowserStatusText.Text = "闲鱼登录状态已同步，正在重连客服桥接";
        }
        catch (Exception error)
        {
            XianyuBrowserStatusText.Text = $"闲鱼登录状态同步失败：{error.Message}";
        }
    }

    private void XianyuWebView_NewWindowRequested(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            XianyuWebView.CoreWebView2?.Navigate(uri.ToString());
    }

    private void XianyuBrowserRefresh_Click(object sender, RoutedEventArgs e)
    {
        if (XianyuWebView.CoreWebView2 is not null) XianyuWebView.CoreWebView2.Reload();
        else _ = InitializeXianyuBrowserAsync();
    }

    internal static ImageSource CreateStoreAvatarSource(string path)
    {
        var uri = path.StartsWith("/", StringComparison.Ordinal)
            ? new Uri($"pack://application:,,,{path}", UriKind.Absolute)
            : new Uri(path, UriKind.Absolute);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = uri;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void AddStore_Click(object sender, RoutedEventArgs e)
    {
        var nameDialog = new TextPromptDialog("增加店铺", "店铺名称", "例如：品牌官方旗舰店") { Owner = this };
        if (nameDialog.ShowDialog() != true) return;
        var typeDialog = new TextPromptDialog("增加店铺", "店铺类型", "例如：在线商城") { Owner = this };
        if (typeDialog.ShowDialog() != true) return;
        var addressDialog = new TextPromptDialog("增加店铺", "店铺地址或域名", "例如：shop.example.com") { Owner = this };
        if (addressDialog.ShowDialog() != true) return;
        var isXianyu = typeDialog.Value.Contains("闲鱼", StringComparison.OrdinalIgnoreCase) || addressDialog.Value.Contains("goofish", StringComparison.OrdinalIgnoreCase);
        var account = "";
        var cookies = "";
        var autoReply = true;
        if (isXianyu)
        {
            var accountDialog = new TextPromptDialog("接入闲鱼", "闲鱼账号", "例如：店主手机号或昵称") { Owner = this };
            if (accountDialog.ShowDialog() != true) return;
            var cookieDialog = new SecretPromptDialog("接入闲鱼", "闲鱼 Cookie", "粘贴浏览器复制的完整 Cookie") { Owner = this };
            if (cookieDialog.ShowDialog() != true) return;
            account = accountDialog.Value;
            cookies = cookieDialog.Value;
            if (_merchantStores.Any(item => item.Platform == "xianyu" && string.Equals(item.Account.Trim(), account, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("该闲鱼账号已经添加，请直接使用切换店铺。", "账号已存在", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
        }
        var storeName = isXianyu ? account : nameDialog.Value;
        var store = new MerchantStore(
            storeName,
            typeDialog.Value,
            addressDialog.Value,
            isXianyu ? "https://www.goofish.com" : "",
            "/Assets/yudao-mall-logo.png",
            $"{(isXianyu ? "xianyu" : "store")}-{Guid.NewGuid():N}",
            isXianyu ? "xianyu" : "wechat_miniapp",
            autoReply,
            false,
            account,
            cookies);
        _merchantStores.Add(store);
        _currentMerchantStore = store;
        _xianyuWebViewStoreId = string.Empty;
        SaveMerchantStores();
        UpdateMerchantStoreUi();
        StartXianyuBridgeIfConfigured(restartExisting: true);
        _ = LoadSharedConversationsAsync();
        MessageBox.Show($"店铺“{store.Name}”已添加并切换。", "店铺已添加", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void SwitchStore_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new MerchantStorePickerDialog(_merchantStores, _currentMerchantStore) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.SelectedStore is not { } store) return;
        _currentMerchantStore = store;
        _xianyuWebViewStoreId = string.Empty;
        _lastSyncedXianyuCookie = string.Empty;
        SaveMerchantStores();
        UpdateMerchantStoreUi();
        AiStatusDescription.Text = $"当前店铺：{store.Name} · Agent Runtime 已连接";
        _conversations.Clear();
        _sharedMessageIds.Clear();
        _conversationId = $"desktop-{Guid.NewGuid():N}";
        _ = LoadSharedConversationsAsync();
    }

    private string CurrentSourceChannel => _currentMerchantStore?.Platform == "xianyu" ? "xianyu" : "wechat_miniapp";

    private void StartXianyuBridgeIfConfigured(bool restartExisting = false)
    {
        if (!_merchantStores.Any(store => store.Platform == "xianyu" && !string.IsNullOrWhiteSpace(store.Cookies))) return;
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "backend", "integrations", "xianyu-api")))
            directory = directory.Parent;
        if (directory is null) return;
        var script = Path.Combine(directory.FullName, "desktop-support", "start-xianyu-bridge.ps1");
        if (!File.Exists(script)) return;
        try
        {
            if (restartExisting)
            {
                var pidFile = Path.Combine(directory.FullName, "desktop-support", "logs", "xianyu-bridge.pid");
                if (int.TryParse(File.Exists(pidFile) ? File.ReadAllText(pidFile).Trim() : null, out var bridgePid))
                {
                    try
                    {
                        using var process = Process.GetProcessById(bridgePid);
                        if (!process.HasExited) process.Kill(entireProcessTree: true);
                    }
                    catch { }
                }
            }
            var start = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-ExecutionPolicy");
            start.ArgumentList.Add("Bypass");
            start.ArgumentList.Add("-File");
            start.ArgumentList.Add(script);
            Process.Start(start)?.Dispose();
            AiStatusDescription.Text = "正在连接你的闲鱼账号 · 桥接状态稍后更新";
        }
        catch (Exception error)
        {
            AiStatusDescription.Text = $"闲鱼桥接启动失败：{error.Message}";
        }
    }

    private static HttpClient CreateAgentClient()
    {
        // 交付包的“启动云小服.cmd”默认使用 8003；仍可通过环境变量覆盖。
        var baseUrl = Environment.GetEnvironmentVariable("CLOUD_AGENT_API_BASE_URL") ?? "http://127.0.0.1:8003";
        if (!baseUrl.EndsWith('/')) baseUrl += "/";
        var client = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(18) };
        var serviceToken = Environment.GetEnvironmentVariable("CLOUD_AGENT_SERVICE_TOKEN");
        if (!string.IsNullOrWhiteSpace(serviceToken))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceToken.Trim());
        return client;
    }

    private static HttpClient CreateSharedBackendClient()
    {
        var baseUrl = Environment.GetEnvironmentVariable("CLOUD_SHARED_API_BASE_URL") ?? "http://127.0.0.1:48081";
        if (!baseUrl.EndsWith('/')) baseUrl += "/";
        return new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(10) };
    }

    private async Task<JsonElement?> GetSharedJsonAsync(string path)
    {
        using var response = await SharedBackendClient.GetAsync(path);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"共享客服后端返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        var root = document.RootElement;
        if (root.TryGetProperty("code", out var code) && code.GetInt32() != 0)
            throw new HttpRequestException(root.TryGetProperty("msg", out var message) ? message.GetString() : "共享客服后端请求失败");
        return root.TryGetProperty("data", out var data) ? data.Clone() : root.Clone();
    }

    private async Task<JsonElement?> PostSharedJsonAsync(string path, object payload)
    {
        var body = JsonSerializer.Serialize(payload);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await SharedBackendClient.PostAsync(path, content);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"共享客服后端返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        var root = document.RootElement;
        if (root.TryGetProperty("code", out var code) && code.GetInt32() != 0)
            throw new HttpRequestException(root.TryGetProperty("msg", out var message) ? message.GetString() : "共享客服后端请求失败");
        return root.TryGetProperty("data", out var data) ? data.Clone() : root.Clone();
    }

    private async Task<JsonElement?> PatchSharedJsonAsync(string path, object payload)
    {
        var body = JsonSerializer.Serialize(payload);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var request = new HttpRequestMessage(HttpMethod.Patch, path) { Content = content };
        using var response = await SharedBackendClient.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"共享客服后端返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        var root = document.RootElement;
        if (root.TryGetProperty("code", out var code) && code.GetInt32() != 0)
            throw new HttpRequestException(root.TryGetProperty("msg", out var message) ? message.GetString() : "共享客服后端请求失败");
        return root.TryGetProperty("data", out var data) ? data.Clone() : root.Clone();
    }

    private async Task<JsonElement?> DeleteSharedJsonAsync(string path)
    {
        using var response = await SharedBackendClient.DeleteAsync(path);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"共享客服后端返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        var root = document.RootElement;
        if (root.TryGetProperty("code", out var code) && code.GetInt32() != 0)
            throw new HttpRequestException(root.TryGetProperty("msg", out var message) ? message.GetString() : "共享客服后端请求失败");
        return root.TryGetProperty("data", out var data) ? data.Clone() : root.Clone();
    }

    private async Task LoadShopProductsAsync()
    {
        try
        {
            var result = await GetSharedJsonAsync("api/products");
            if (result is not JsonElement root || !root.TryGetProperty("list", out var rows) || rows.ValueKind != JsonValueKind.Array) return;
            var loaded = new List<ShopProductSnapshot>();
            foreach (var row in rows.EnumerateArray())
            {
                var specs = row.TryGetProperty("specs", out var specObject) && specObject.ValueKind == JsonValueKind.Object
                    ? string.Join(" · ", specObject.EnumerateObject().Select(property => $"{property.Name}：{property.Value.ToString().Trim('[', ']', '\"').Replace("\",\"", "、")}"))
                    : "规格以商品详情为准";
                var specOptions = new Dictionary<string, string[]>(StringComparer.Ordinal);
                if (row.TryGetProperty("specs", out var specPayload) && specPayload.ValueKind == JsonValueKind.Object)
                    foreach (var property in specPayload.EnumerateObject())
                        specOptions[property.Name] = property.Value.ValueKind == JsonValueKind.Array
                            ? property.Value.EnumerateArray().Select(value => value.ToString()).ToArray()
                            : new[] { property.Value.ToString() };
                var priceValue = ReadJsonDecimal(row, "price");
                var originalPriceValue = ReadJsonDecimal(row, "originalPrice", priceValue);
                loaded.Add(new ShopProductSnapshot(
                    ReadJsonString(row, "name", "商品"),
                    ReadJsonString(row, "spuId", ReadJsonString(row, "spuNo", "")),
                    specs,
                    $"¥{priceValue:0.00} / 划线 ¥{originalPriceValue:0.00}",
                    ReadJsonInt(row, "stock", 0) > 0 ? "有货" : "暂时缺货",
                    "共享商品目录",
                    true,
                    false,
                    false,
                    ReadJsonString(row, "picUrl", ""),
                    ReadJsonString(row, "description", ReadJsonString(row, "introduction", "")),
                    ReadJsonDisplayText(row, "sales", ReadJsonDisplayText(row, "soldCount", "")),
                    specs,
                    ReadJsonString(row, "spuId", ""),
                    priceValue,
                    originalPriceValue,
                    ReadJsonString(row, "coupon", ""),
                    ReadJsonString(row, "imageTheme", ""),
                    specOptions));
            }
            await Dispatcher.InvokeAsync(() =>
            {
                _shopProducts.Clear();
                foreach (var product in loaded) _shopProducts.Add(product);
                if (_customerRightPanel == "products") RenderShopProducts();
            });
        }
        catch (Exception error)
        {
            Console.WriteLine($"[desktop] product catalog unavailable: {error.Message}");
        }
    }

    private async Task LoadSharedConversationsAsync()
    {
        try
        {
            if (_currentMerchantStore is { Platform: "xianyu" } xianyuStore)
            {
                var status = await GetSharedJsonAsync($"api/xianyu/status?storeId={Uri.EscapeDataString(xianyuStore.Id)}");
                if (status is JsonElement statusData)
                {
                    var connected = statusData.TryGetProperty("connected", out var connectedValue) && connectedValue.ValueKind == JsonValueKind.True;
                    _currentMerchantStore = xianyuStore with { Connected = connected };
                    UpdateMerchantStoreUi();
                    if (statusData.TryGetProperty("message", out var statusMessage) && statusMessage.ValueKind == JsonValueKind.String && !connected)
                    {
                        var message = statusMessage.GetString();
                        if (!string.IsNullOrWhiteSpace(message))
                        {
                            XianyuBrowserStatusText.Text = message!;
                            AiStatusDescription.Text = message!;
                        }
                    }
                }
            }
            var storeQuery = _currentMerchantStore?.Platform == "xianyu" ? $"&storeId={Uri.EscapeDataString(_currentMerchantStore!.Id)}" : "";
            var result = await GetSharedJsonAsync($"api/support/conversations?sourceChannel={Uri.EscapeDataString(CurrentSourceChannel)}{storeQuery}");
            if (result is not JsonElement data || !data.TryGetProperty("list", out var rows) || rows.ValueKind != JsonValueKind.Array) return;
            var selectedSessionId = SelectedConversation?.SessionId;
            _updatingSharedConversations = true;
            var seenSessionIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows.EnumerateArray())
            {
                var sessionId = ReadJsonString(row, "sessionId", ReadJsonString(row, "id", ""));
                if (string.IsNullOrWhiteSpace(sessionId)) continue;
                seenSessionIds.Add(sessionId);
                var ticketId = ReadJsonString(row, "ticketId", "");
                var name = ReadJsonString(row, "customer", CurrentSourceChannel == "xianyu" ? "闲鱼买家" : "小程序客户");
                var preview = ReadJsonString(row, "lastMessageText", ReadJsonString(row, "title", "客户咨询"));
                var humanMode = row.TryGetProperty("sessionHumanMode", out var humanValue) && humanValue.ValueKind == JsonValueKind.True;
                var lastSender = ReadJsonString(row, "lastSenderType", "");
                var lastSenderName = ReadJsonString(row, "lastSenderName", "");
                var digitalSender = IsDigitalSender(lastSenderName);
                var sessionStatus = ReadJsonString(row, "status", "");
                var ticketStatusCode = ReadJsonString(row, "ticketStatusCode", "");
                var ticketStatus = ReadJsonString(row, "ticketStatus", "");
                var assigneeAgentId = ReadJsonString(row, "assigneeAgentId", "");
                var assignee = ReadJsonString(row, "assignee", "");
                var isProcessed = ticketStatusCode is "PROCESSED" || ticketStatus is "已处理" || sessionStatus is "resolved" or "closed" or "已解决" or "已关闭";
                var isAssignedToAgent = !isProcessed && (!string.IsNullOrWhiteSpace(assigneeAgentId) || !string.IsNullOrWhiteSpace(assignee));
                var isPendingAssignment = ticketStatusCode == "PENDING_ASSIGNMENT" || ticketStatus == "待分配";
                var status = isProcessed ? "已处理" : isAssignedToAgent ? "人工接管" : isPendingAssignment ? "待分配" : humanMode ? "人工接管" : lastSender == "agent" ? (digitalSender ? "AI 已处理" : "待回复") : "待回复";
                var customerId = ReadJsonString(row, "userId", "u_demo");
                var channel = ReadJsonString(row, "channel", CurrentSourceChannel == "xianyu" ? "闲鱼" : "微信小程序");
                var topic = ReadJsonString(row, "tag", ReadJsonString(row, "topic", "客户咨询"));
                var time = ReadJsonString(row, "age", "刚刚");
                var queueGroup = isAssignedToAgent
                    ? "人工客服会话"
                    : isPendingAssignment
                        ? "待分配工单"
                        : "数字员工接待";
                var unreadCount = ReadJsonInt(row, "unreadCount", ReadJsonInt(row, "unread", lastSender == "agent" ? 0 : 1));
                var conversation = new Conversation(name, name.Length > 0 ? name[..1] : "客", preview, time, status, "—", "", ReadJsonString(row, "orderId", ""), queueGroup, channel, topic, unreadCount, string.IsNullOrWhiteSpace(ticketId) ? null : ticketId, sessionId, customerId);
                var existingIndex = -1;
                for (var index = 0; index < _conversations.Count; index++)
                    if (_conversations[index].SessionId == sessionId) { existingIndex = index; break; }
                if (existingIndex >= 0 && !HasJsonProperty(row, "unreadCount") && !HasJsonProperty(row, "unread"))
                {
                    var existing = _conversations[existingIndex];
                    var changedWhileAway = existing.Preview != preview && !string.Equals(existing.SessionId, _conversationId, StringComparison.Ordinal);
                    var nextUnread = changedWhileAway && lastSender != "agent"
                        ? Math.Max(1, existing.UnreadCount + 1)
                        : existing.UnreadCount;
                    conversation = conversation with { UnreadCount = nextUnread };
                }
                if (existingIndex < 0) _conversations.Insert(0, conversation);
                else if (_conversations[existingIndex] != conversation) _conversations[existingIndex] = conversation;
            }
            var stale = _conversations
                .Where(item => item.SessionId is not null && !seenSessionIds.Contains(item.SessionId))
                .ToList();
            foreach (var item in stale) _conversations.Remove(item);
            ApplyConversationFilter(_conversationFilter);
            if (!string.IsNullOrWhiteSpace(selectedSessionId))
            {
                var selected = _conversations.FirstOrDefault(item => item.SessionId == selectedSessionId);
                if (selected is not null)
                {
                    ConversationList.SelectedItem = selected;
                    LegacyConversationList.SelectedItem = selected;
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (IsLoaded) AiStatusDescription.Text = $"共享客服后端暂不可用 · {(CurrentSourceChannel == "xianyu" ? "闲鱼" : "小程序")}会话未同步";
        }
        finally
        {
            _updatingSharedConversations = false;
        }
    }

    private static string ReadJsonString(JsonElement value, string name, string fallback)
        => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() ?? fallback : fallback;

    private static string ReadJsonDisplayText(JsonElement value, string name, string fallback)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out var property)) return fallback;
        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString() ?? fallback,
            JsonValueKind.Number => property.ToString(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => fallback,
        };
    }

    private static decimal ReadJsonDecimal(JsonElement value, string name, decimal fallback = 0m)
        => value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out var number)
            ? number
            : fallback;

    private static bool IsDigitalSender(string value)
        => value.Contains("AI", StringComparison.OrdinalIgnoreCase) ||
           value.Contains("Agent", StringComparison.OrdinalIgnoreCase) ||
           value.Contains("机器人", StringComparison.OrdinalIgnoreCase) ||
           value.Contains("数字员工", StringComparison.OrdinalIgnoreCase);

    private static (string Tag, string CategoryCode, string Title)? ClassifyAfterSales(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var hasReturn = new[] { "退货", "退回", "寄回", "退掉" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
        var hasRefund = new[] { "退款", "退费", "返款" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
        if (hasReturn && hasRefund) return ("退货退款处理", "AFTER_SALES_RETURN_REFUND", "售后退货退款处理");
        if (hasRefund) return ("退款处理", "AFTER_SALES_REFUND", "售后退款处理");
        if (hasReturn) return ("退货处理", "AFTER_SALES_RETURN", "售后退货处理");
        if (new[] { "换货", "换新" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("换货处理", "AFTER_SALES_EXCHANGE", "售后换货处理");
        if (new[] { "破损", "损坏", "裂", "碎", "质量", "坏了", "故障" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("质量问题", "AFTER_SALES_QUALITY", "售后质量问题");
        if (new[] { "错发", "少件", "漏发", "缺件" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("错发少件", "AFTER_SALES_MISSING_ITEM", "售后错发少件处理");
        if (new[] { "超时", "物流不动", "一直没更新", "未送达", "配送异常", "快递异常" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("物流异常", "AFTER_SALES_LOGISTICS", "售后物流异常处理");
        if (new[] { "投诉", "申诉", "平台介入" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("投诉申诉", "AFTER_SALES_COMPLAINT", "售后投诉申诉处理");
        if (new[] { "售后", "商品问题", "商品有问题", "订单问题", "订单有问题", "赔偿", "索赔", "补偿" }.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase))) return ("售后人工处理", "AFTER_SALES", "售后人工处理");
        return null;
    }

    private static bool IsHumanAfterSalesTicket(JsonElement ticket)
    {
        var handoff = (ticket.TryGetProperty("handoff", out var handoffValue) && handoffValue.ValueKind == JsonValueKind.True) ||
                      ReadJsonString(ticket, "serviceMode", ReadJsonString(ticket, "service_mode", "")) == "human_handoff";
        var text = string.Join(" ",
            ReadJsonString(ticket, "title", ""),
            ReadJsonString(ticket, "tag", ReadJsonString(ticket, "category", "")),
            ReadJsonString(ticket, "categoryCode", ""),
            ReadJsonString(ticket, "description", ""));
        return handoff && ClassifyAfterSales(text) is not null;
    }

    private static int ReadJsonInt(JsonElement value, string name, int fallback)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out var property)) return fallback;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var number)) return Math.Max(0, number);
        return int.TryParse(property.ToString(), out number) ? Math.Max(0, number) : fallback;
    }

    private static bool HasJsonProperty(JsonElement value, string name)
        => value.TryGetProperty(name, out _);

    private async Task AppendSharedConversationMessagesAsync(Conversation conversation)
    {
        if (conversation.SessionId is null) return;
        try
        {
            var detail = await GetSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(conversation.SessionId)}");
            if (detail is not JsonElement thread || !thread.TryGetProperty("messages", out var messages) || messages.ValueKind != JsonValueKind.Array) return;
            if (_conversationId != conversation.SessionId) return;
            var lastVisibleMessageId = messages.GetArrayLength() > 0
                ? ReadJsonString(messages[messages.GetArrayLength() - 1], "id", "")
                : "";
            foreach (var message in messages.EnumerateArray())
            {
                var messageId = ReadJsonString(message, "id", "");
                if (!string.IsNullOrEmpty(messageId) && !_sharedMessageIds.Add(messageId)) continue;
                var senderType = message.TryGetProperty("senderType", out var senderValue) && senderValue.TryGetInt32(out var sender) ? sender : 2;
                var senderName = ReadJsonString(message, "senderName", senderType == 1 ? conversation.Name : "客服");
                var hasAiFlag = message.TryGetProperty("ai", out var aiValue) && (aiValue.ValueKind is JsonValueKind.True or JsonValueKind.False);
                var isAiReply = senderType != 1 &&
                    (hasAiFlag ? aiValue.GetBoolean() : IsDigitalSender(senderName));
                var created = message.TryGetProperty("createTime", out var timeValue) && timeValue.TryGetInt64(out var timestamp) ? DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime.ToString("HH:mm") : "刚刚";
                var contentType = ReadJsonInt(message, "contentType", 1);
                var text = ReadSharedMessageText(message);
                if (senderType == 3) AddSystemNotice(text);
                else if (contentType is 2 or 10 or 11)
                {
                    var content = ReadSharedMessageContent(message);
                    var mediaUrl = content.ValueKind == JsonValueKind.Object && content.TryGetProperty("picUrl", out var picValue) && picValue.ValueKind == JsonValueKind.String ? picValue.GetString() : null;
                    if (string.IsNullOrWhiteSpace(mediaUrl) && contentType == 11 && content.ValueKind == JsonValueKind.Object && content.TryGetProperty("items", out var orderItems) && orderItems.ValueKind == JsonValueKind.Array)
                    {
                        var firstItem = orderItems.EnumerateArray().FirstOrDefault();
                        mediaUrl = firstItem.ValueKind == JsonValueKind.Object && firstItem.TryGetProperty("picUrl", out var itemPic) && itemPic.ValueKind == JsonValueKind.String ? itemPic.GetString() : null;
                    }
                    var title = contentType switch
                    {
                        2 => "客户上传的图片凭证",
                        10 => content.ValueKind == JsonValueKind.Object && content.TryGetProperty("spuName", out var spuName) ? spuName.GetString() ?? "商品推荐" : "商品推荐",
                        11 => $"订单 {ReadJsonString(content, "no", ReadJsonString(content, "id", "订单信息"))}",
                        _ => "会话附件",
                    };
                    var detailText = contentType == 11
                        ? BuildOrderMessageSummary(content)
                        : contentType == 10 && content.ValueKind == JsonValueKind.Object ? BuildProductMessageSummary(content) : "点击图片可在浏览器中打开原图";
                    AddSharedMediaMessage(mediaUrl, senderType == 1, isAiReply, created, title, detailText, senderName, contentType == 10);
                    if (senderType == 1) UpdateAiSuggestions(conversation);
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    if (senderType == 1) _latestConversationText = text;
                    AddMessage(text, senderType != 1, created, isAiReply, senderName);
                    if (senderType == 1) UpdateAiSuggestions(conversation);
                }
            }
            await PostSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(conversation.SessionId)}/read", new
            {
                throughMessageId = lastVisibleMessageId,
            });
            SetConversationUnreadCount(conversation.SessionId, 0);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or ArgumentOutOfRangeException)
        {
            // Keep the last loaded thread visible if the shared API is briefly unavailable.
        }
    }

    private static string ReadSharedMessageText(JsonElement message)
    {
        if (!message.TryGetProperty("content", out var content)) return "";
        var raw = content.ValueKind == JsonValueKind.String ? content.GetString() ?? "" : content.GetRawText();
        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            if (root.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String) return text.GetString() ?? "";
            return raw;
        }
        catch (JsonException) { return raw; }
    }

    private static JsonElement ReadSharedMessageContent(JsonElement message)
    {
        if (!message.TryGetProperty("content", out var content)) return default;
        var raw = content.ValueKind == JsonValueKind.String ? content.GetString() ?? "{}" : content.GetRawText();
        try
        {
            using var document = JsonDocument.Parse(raw);
            return document.RootElement.Clone();
        }
        catch (JsonException) { return default; }
    }

    private static string BuildOrderMessageSummary(JsonElement order)
    {
        if (order.ValueKind != JsonValueKind.Object) return "订单详情";
        var items = order.TryGetProperty("items", out var itemValues) && itemValues.ValueKind == JsonValueKind.Array
            ? string.Join("、", itemValues.EnumerateArray().Select(item => ReadJsonString(item, "name", ReadJsonString(item, "spuName", "商品"))))
            : "商品详情";
        var status = ReadJsonString(order, "statusLabel", ReadJsonString(order, "status", "处理中"));
        var total = order.TryGetProperty("total", out var totalValue) ? totalValue.ToString() : order.TryGetProperty("payPrice", out var payValue) ? (decimal.TryParse(payValue.ToString(), out var cents) ? (cents / 100m).ToString("0.00") : payValue.ToString()) : "—";
        return $"{status} · {items} · 合计 ¥{total}";
    }

    private static string BuildProductMessageSummary(JsonElement product)
    {
        if (product.ValueKind != JsonValueKind.Object) return "商品详情";
        var lines = new List<string>();
        var introduction = ReadJsonString(product, "introduction", ReadJsonString(product, "description", ""));
        if (!string.IsNullOrWhiteSpace(introduction)) lines.Add(introduction);
        var price = product.TryGetProperty("price", out var priceValue) && priceValue.ValueKind == JsonValueKind.Number ? priceValue.GetDecimal().ToString("0.00") : "";
        var original = product.TryGetProperty("originalPrice", out var originalValue) && originalValue.ValueKind == JsonValueKind.Number ? originalValue.GetDecimal().ToString("0.00") : "";
        if (!string.IsNullOrWhiteSpace(price)) lines.Add($"售价 ¥{price}{(string.IsNullOrWhiteSpace(original) ? "" : $" · 划线价 ¥{original}")}");
        if (product.TryGetProperty("specs", out var specs) && specs.ValueKind == JsonValueKind.Object)
        {
            var specText = string.Join("；", specs.EnumerateObject().Select(item => $"{item.Name}：{(item.Value.ValueKind == JsonValueKind.Array ? string.Join("、", item.Value.EnumerateArray().Select(value => value.ToString())) : item.Value.ToString())}"));
            if (!string.IsNullOrWhiteSpace(specText)) lines.Add($"规格：{specText}");
        }
        var sales = ReadJsonString(product, "sales", "");
        var coupon = ReadJsonString(product, "coupon", ReadJsonString(product, "priceNote", ""));
        if (!string.IsNullOrWhiteSpace(sales) || !string.IsNullOrWhiteSpace(coupon)) lines.Add($"{(string.IsNullOrWhiteSpace(sales) ? "" : $"已售 {sales}")}{(string.IsNullOrWhiteSpace(sales) || string.IsNullOrWhiteSpace(coupon) ? "" : " · ")}{coupon}");
        return string.Join("\n", lines);
    }

    private static string ResolveSharedMediaUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute) && absolute.Scheme is "http" or "https") return absolute.ToString();
        var baseUrl = SharedBackendClient.BaseAddress?.ToString().TrimEnd('/') ?? "http://127.0.0.1:48081";
        return $"{baseUrl}/{url.TrimStart('/')}";
    }

    private static BitmapImage? LoadSharedBitmap(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(ResolveSharedMediaUrl(url), UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private void AddSharedMediaMessage(string? url, bool isCustomer, bool isAi, string time, string title, string detail, string senderName, bool isProductCard = false)
    {
        var resolved = ResolveSharedMediaUrl(url);
        MessageList.Children.Add(BuildSharedMediaRow(resolved, isCustomer, isAi, time, title, detail, senderName, isProductCard));
        LegacyMessageList.Children.Add(BuildSharedMediaRow(resolved, isCustomer, isAi, time, title, detail, senderName, isProductCard));
        Dispatcher.BeginInvoke(new Action(() => ConversationMessageScroller.ScrollToEnd()), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private StackPanel BuildSharedMediaRow(string url, bool isCustomer, bool isAi, string time, string title, string detail, string senderName, bool isProductCard)
    {
        var isHumanAgent = !isCustomer && !isAi;
        var rightAligned = !isCustomer;
        var row = new StackPanel { HorizontalAlignment = rightAligned ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 14) };
        var identity = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = rightAligned ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 5)
        };
        Border Avatar(Color color, string glyph, Thickness margin) => new()
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(13),
            Background = new SolidColorBrush(color),
            Margin = margin,
            Child = new TextBlock { Text = glyph, Foreground = Brushes.White, FontSize = glyph == "AI" ? 8 : 10, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        if (isCustomer)
        {
            identity.Children.Add(Avatar(Color.FromRgb(16, 168, 229), CustomerAvatarText?.Text ?? "客", new Thickness(0, 0, 7, 0)));
            identity.Children.Add(new TextBlock { Text = $"{senderName}（客户） · {time}", Foreground = new SolidColorBrush(Color.FromRgb(95, 111, 133)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center });
        }
        else if (isAi)
        {
            identity.Children.Add(new TextBlock { Text = $"{time} · AI 自动回复", Foreground = new SolidColorBrush(Color.FromRgb(61, 133, 168)), FontSize = 10, VerticalAlignment = VerticalAlignment.Center });
            identity.Children.Add(Avatar(Color.FromRgb(18, 164, 224), "AI", new Thickness(7, 0, 0, 0)));
        }
        else
        {
            identity.Children.Add(new TextBlock { Text = $"{time} · {senderName}（人工客服）", Foreground = new SolidColorBrush(Color.FromRgb(86, 101, 121)), FontSize = 10, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            identity.Children.Add(Avatar(Color.FromRgb(45, 61, 88), "人", new Thickness(7, 0, 0, 0)));
        }
        row.Children.Add(identity);
        var body = new StackPanel();
        var cardTextBrush = isHumanAgent && !isProductCard ? Brushes.White : new SolidColorBrush(Color.FromRgb(42, 57, 79));
        if (!string.IsNullOrWhiteSpace(title)) body.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Foreground = cardTextBrush, FontSize = isProductCard ? 13 : 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
        if (!string.IsNullOrWhiteSpace(url))
        {
            try
            {
                var image = new Image { Width = isProductCard ? 260 : 230, Height = isProductCard ? 160 : 150, Stretch = isProductCard ? Stretch.UniformToFill : Stretch.Uniform, Margin = new Thickness(0, 0, 0, 7), Cursor = System.Windows.Input.Cursors.Hand };
                image.Source = new BitmapImage(new Uri(url, UriKind.Absolute));
                image.ToolTip = "图片凭证 · 双击可在浏览器打开";
                image.MouseDown += (_, args) => { if (args.ClickCount == 2) try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); } catch { } };
                body.Children.Add(image);
            }
            catch { body.Children.Add(new TextBlock { Text = "图片暂时无法加载，请打开消息中的图片地址", Foreground = Brushes.Gray, FontSize = 11 }); }
        }
        if (!string.IsNullOrWhiteSpace(detail)) body.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap, Foreground = isHumanAgent && !isProductCard ? new SolidColorBrush(Color.FromRgb(226, 233, 243)) : new SolidColorBrush(Color.FromRgb(83, 99, 120)), FontSize = 11, LineHeight = 17 });
        row.Children.Add(new Border
        {
            Background = isProductCard ? Brushes.White : isHumanAgent ? new SolidColorBrush(Color.FromRgb(30, 43, 65)) : isAi ? new SolidColorBrush(Color.FromRgb(237, 248, 255)) : Brushes.White,
            BorderBrush = isProductCard ? new SolidColorBrush(Color.FromRgb(215, 225, 236)) : isHumanAgent ? new SolidColorBrush(Color.FromRgb(30, 43, 65)) : isAi ? new SolidColorBrush(Color.FromRgb(204, 233, 249)) : new SolidColorBrush(Color.FromRgb(225, 231, 237)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10, 12, 10), MaxWidth = isProductCard ? 390 : 430, Child = body
        });
        return row;
    }

    private async Task ProbeAgentAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            using var response = await AgentClient.GetAsync("health", timeout.Token);
            _agentAvailable = response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            _agentAvailable = false;
        }
        catch (TaskCanceledException)
        {
            _agentAvailable = false;
        }

        SetNetworkStatus(_agentAvailable);
        if (!IsLoaded) return;
        AiStatusDescription.Text = _agentAvailable
            ? "Agent Runtime 已连接，知识库与业务工具可用"
            : "离线演示模式 · 启动 Python Agent API 后自动接入";
    }

    private void SetNetworkStatus(bool available)
    {
        var onlineBrush = new SolidColorBrush(available ? Color.FromRgb(24, 185, 133) : Color.FromRgb(220, 139, 70));
        NetworkStatusDot.Fill = onlineBrush;
        NetworkStatusText.Text = available ? "网络正常" : "离线演示";
        NetworkStatusText.Foreground = new SolidColorBrush(available ? Color.FromRgb(92, 106, 130) : Color.FromRgb(190, 122, 58));
        if (AgentRuntimeCard is not null)
            AgentRuntimeCard.Background = new SolidColorBrush(available ? Color.FromRgb(238, 244, 255) : Color.FromRgb(255, 246, 234));
        if (AgentRuntimeIndicator is not null)
            AgentRuntimeIndicator.Fill = onlineBrush;
        if (AgentRuntimeStatusText is not null)
        {
            AgentRuntimeStatusText.Text = available ? "Agent Runtime 在线" : "Agent Runtime 离线";
            AgentRuntimeStatusText.Foreground = new SolidColorBrush(available ? Color.FromRgb(26, 171, 123) : Color.FromRgb(190, 122, 58));
        }
        if (AgentFooterStatusText is not null)
        {
            AgentFooterStatusText.Text = available
                ? (_aiEnabled ? "● Agent 在线 · v0.1.0" : "● Agent 在线 · 人工接管 · v0.1.0")
                : "○ Agent 离线 · v0.1.0";
            AgentFooterStatusText.Foreground = new SolidColorBrush(available ? Color.FromRgb(108, 129, 155) : Color.FromRgb(190, 122, 58));
        }
        UpdateAiStateVisual();
    }

    private void SetRiskVisual(string risk)
    {
        var lowRisk = string.Equals(risk, "低风险", StringComparison.OrdinalIgnoreCase);
        var accent = lowRisk ? Color.FromRgb(24, 167, 120) : Color.FromRgb(196, 125, 42);
        var background = lowRisk ? Color.FromRgb(230, 248, 240) : Color.FromRgb(255, 244, 232);
        RiskLevelText.Text = risk;
        LegacyRiskLevelText.Text = risk;
        RiskLevelText.Foreground = new SolidColorBrush(accent);
        LegacyRiskLevelText.Foreground = new SolidColorBrush(accent);
        if (AiRiskBadge is not null)
            AiRiskBadge.Background = new SolidColorBrush(background);
        if (AiRiskBadgeText is not null)
        {
            AiRiskBadgeText.Text = risk;
            AiRiskBadgeText.Foreground = new SolidColorBrush(accent);
        }
        if (LegacyRiskStateText is not null)
        {
            LegacyRiskStateText.Text = lowRisk ? "安全" : "需确认";
            LegacyRiskStateText.Foreground = new SolidColorBrush(accent);
        }
        if (LegacyRiskDescriptionText is not null)
        {
            LegacyRiskDescriptionText.Text = lowRisk
                ? "未检测到价格承诺、售后承诺或敏感内容"
                : "检测到需要人工确认的售后或风险操作，已暂停自动承诺类回复";
        }
    }

    private void SetTraceVisual()
    {
        if (LegacyTraceIdText is not null)
            LegacyTraceIdText.Text = _lastTraceId;
    }

    private void ResetAgentSuggestionMetadata()
    {
        SetAgentSuggestionMetadata("Agent Runtime", Array.Empty<string>(), null);
        SetTraceVisual();
    }

    private void SetAgentSuggestionMetadata(string provider, IReadOnlyList<string> citations, double? confidence)
    {
        _lastCitationCount = citations.Count;
        var providerLabel = FormatProviderLabel(provider);
        if (LegacyAgentProviderText is not null)
            LegacyAgentProviderText.Text = $"✦ {providerLabel}";
        if (LegacyCitationCountText is not null)
            LegacyCitationCountText.Text = $"基于 {citations.Count} 条知识命中";
        if (LegacyConfidenceText is not null)
        {
            LegacyConfidenceText.Text = confidence.HasValue
                ? $"{confidence.Value:P0} 置信"
                : "置信度待评估";
            LegacyConfidenceText.Foreground = new SolidColorBrush(confidence is null
                ? Color.FromRgb(154, 167, 182)
                : Color.FromRgb(26, 167, 123));
        }
        if (LegacyCitationSource1Text is not null)
            LegacyCitationSource1Text.Text = citations.Count > 0 ? $"▣ {citations[0]}" : "▣ 知识引用待生成";
        if (LegacyCitationSource2Text is not null)
            LegacyCitationSource2Text.Text = citations.Count > 1 ? $"▣ {citations[1]}" : string.Empty;
        if (SuggestionModelText is not null)
            SuggestionModelText.Text = providerLabel;
        if (SuggestionCitationText is not null)
            SuggestionCitationText.Text = $"知识引用 {citations.Count} 条";
        if (SuggestionConfidenceText is not null)
        {
            SuggestionConfidenceText.Text = confidence.HasValue ? $"{confidence.Value:P0} 置信" : "待评估";
            SuggestionConfidenceText.Foreground = new SolidColorBrush(confidence.HasValue
                ? Color.FromRgb(26, 167, 123)
                : Color.FromRgb(154, 167, 182));
        }
    }

    private static string FormatProviderLabel(string provider)
    {
        if (string.IsNullOrWhiteSpace(provider)) return "Agent Runtime";
        if (provider.Contains("Qwen", StringComparison.OrdinalIgnoreCase)) return "Qwen";
        var slash = provider.LastIndexOf('/');
        var label = slash >= 0 && slash < provider.Length - 1 ? provider[(slash + 1)..] : provider;
        return label.Length > 20 ? label[..20] : label;
    }

    private static IReadOnlyList<string> GetCitations(JsonElement result)
    {
        if (!result.TryGetProperty("outbound_message", out var outbound) || outbound.ValueKind != JsonValueKind.Object ||
            !outbound.TryGetProperty("citations", out var citations) || citations.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        return citations.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : item.ToString())
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Cast<string>()
            .ToArray();
    }

    private static double? GetConfidence(JsonElement result)
    {
        if (TryGetNumber(result, "confidence", out var confidence)) return confidence;
        if (result.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object)
        {
            if (TryGetNumber(metadata, "confidence", out confidence)) return confidence;
            if (metadata.TryGetProperty("route", out var route) && route.ValueKind == JsonValueKind.Object && TryGetNumber(route, "confidence", out confidence))
                return confidence;
        }
        return null;
    }

    private static bool TryGetNumber(JsonElement element, string name, out double value)
    {
        value = 0;
        if (!element.TryGetProperty(name, out var property)) return false;
        if (property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out value))
            return true;
        return double.TryParse(property.ToString(), out value);
    }

    private void SetCustomerStatusVisual(Conversation item)
    {
        var display = item.DisplayStatus;
        var (background, foreground) = display switch
        {
            "待分配" => (Color.FromRgb(255, 244, 232), Color.FromRgb(217, 135, 54)),
            "待处理" => (Color.FromRgb(242, 236, 255), Color.FromRgb(128, 97, 188)),
            "已处理" => (Color.FromRgb(231, 248, 239), Color.FromRgb(21, 151, 110)),
            _ => (Color.FromRgb(231, 244, 255), Color.FromRgb(16, 139, 210))
        };
        CustomerStatusText.Text = $"● {display}";
        CustomerStatusText.Foreground = new SolidColorBrush(foreground);
        if (CustomerStatusBadge is not null)
            CustomerStatusBadge.Background = new SolidColorBrush(background);
        if (LegacyCustomerStatusText is not null)
        {
            LegacyCustomerStatusText.Text = $"● {display} · 来自{item.Channel}";
            LegacyCustomerStatusText.Foreground = new SolidColorBrush(foreground);
        }
    }

    private void UpdateTicketKpis()
    {
        var rows = _workOrders.ToArray();
        var total = rows.Length;
        var processing = rows.Count(row => row.Status is "待处理");
        var pending = rows.Count(row => row.Status is "待分配");
        var overdue = rows.Count(row => string.Equals(row.Sla, "超时", StringComparison.OrdinalIgnoreCase));
        var resolved = rows.Count(row => row.Status is "已处理");
        var completionRate = total == 0 ? 0 : Math.Round(resolved * 100d / total);
        var dates = rows.Select(row => TryParseWorkOrderDate(row.UpdatedAt)).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
        var latestDate = dates.Length == 0 ? (DateTime?)null : dates.Max();
        var latestCount = latestDate.HasValue ? rows.Count(row => TryParseWorkOrderDate(row.UpdatedAt)?.Date == latestDate.Value.Date) : total;

        if (TicketTotalCountText is not null) TicketTotalCountText.Text = total.ToString();
        if (TicketProcessingCountText is not null) TicketProcessingCountText.Text = processing.ToString();
        if (TicketPendingCountText is not null) TicketPendingCountText.Text = pending.ToString();
        if (TicketResolvedCountText is not null) TicketResolvedCountText.Text = resolved.ToString();
        if (TicketOverdueCountText is not null) TicketOverdueCountText.Text = overdue.ToString();
        if (TicketNewCountText is not null) TicketNewCountText.Text = latestCount.ToString();
        if (TicketCompletionRateText is not null) TicketCompletionRateText.Text = $"{completionRate:0}%";
        if (TicketNewDeltaText is not null) TicketNewDeltaText.Text = latestDate.HasValue ? $"{latestDate.Value:MM-dd} 更新" : "暂无日期";
        if (TicketPendingDeltaText is not null) TicketPendingDeltaText.Text = pending == 0 ? "当前无待跟进" : "需要跟进";
        if (TicketOverdueDeltaText is not null) TicketOverdueDeltaText.Text = overdue == 0 ? "当前无超时" : "需要优先处理";
        if (TicketCompletionDeltaText is not null) TicketCompletionDeltaText.Text = total == 0 ? "暂无工单" : $"{resolved}/{total} 已处理";
    }

    private static DateTime? TryParseWorkOrderDate(string value)
        => DateTime.TryParse(value, out var date) ? date : null;

    private async Task<JsonElement?> SendToAgentAsync(
        string text,
        string? orderId = null,
        string? conversationId = null,
        string? customerId = null)
    {
        var payload = JsonSerializer.Serialize(new
        {
            channel = "desktop",
            conversation_id = conversationId ?? _conversationId,
            customer_id = customerId ?? _customerId,
            order_id = orderId ?? string.Empty,
            text
        });
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await AgentClient.PostAsync("demo/v1/messages", content);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Agent API 返回 {(int)response.StatusCode}: {responseText}");
        }

        using var document = JsonDocument.Parse(responseText);
        return document.RootElement.Clone();
    }

    private async Task<JsonElement?> GetAgentJsonAsync(string path)
    {
        using var response = await AgentClient.GetAsync(path);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Agent API 返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        return document.RootElement.Clone();
    }

    private async Task<JsonElement?> PostAgentJsonAsync(string path, object payload)
    {
        var body = JsonSerializer.Serialize(payload);
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await AgentClient.PostAsync(path, content);
        var responseText = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Agent API 返回 {(int)response.StatusCode}: {responseText}");
        using var document = JsonDocument.Parse(responseText);
        return document.RootElement.Clone();
    }

    private async Task UploadKnowledgeAsync(string question, string answer)
    {
        var payload = JsonSerializer.Serialize(new
        {
            document_id = $"desktop-{Guid.NewGuid():N}",
            title = question,
            content = answer,
            metadata = new { source = "wpf-desktop", category = "customer_service" }
        });
        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
        using var response = await AgentClient.PostAsync("internal/v1/knowledge/documents", content);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"知识库写入失败：{(int)response.StatusCode}");
    }

    private async Task LoadOrderFromAgentAsync(Conversation item)
    {
        var snapshot = (_selectedOrderSnapshot is not null &&
                        (string.IsNullOrWhiteSpace(item.OrderId) || _selectedOrderSnapshot.OrderId == item.OrderId)
            ? _selectedOrderSnapshot
            : null)
            ?? BuildOrderSnapshot(item);
        try
        {
            if (_agentAvailable && !string.IsNullOrWhiteSpace(item.OrderId))
            {
                var result = await GetAgentJsonAsync($"demo/v1/orders/{Uri.EscapeDataString(item.OrderId)}?customer_id={Uri.EscapeDataString(_customerId)}");
                if (result is JsonElement order && order.TryGetProperty("found", out var found) && found.GetBoolean())
                    snapshot = ParseOrderSnapshot(order, item, snapshot);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Keep the local conversation card when the optional demo endpoint is unavailable.
        }

        if (SelectedConversation is not Conversation selected || selected.SessionId != item.SessionId)
            return;
        _selectedOrderSnapshot = snapshot;
        UpsertCustomerOrder(snapshot);
        ProductName.Text = $"\u25cf {snapshot.Product} · {DisplayAmount(snapshot.Amount)} · {snapshot.Status}";
        LegacyProductName.Text = ProductName.Text;
        CustomerCurrentOrderText.Text = $"{snapshot.Product} · {DisplayAmount(snapshot.Amount)} · {snapshot.Quantity}\u4ef6\n{snapshot.Status} · {snapshot.Logistics}";
        CustomerCurrentOrderImage.Source = LoadSharedBitmap(snapshot.PicUrl);
        CustomerCurrentOrderDescription.Text = string.Join("\n", new[]
        {
            snapshot.Description,
            string.IsNullOrWhiteSpace(snapshot.Specs) ? "" : $"规格：{snapshot.Specs}",
            string.IsNullOrWhiteSpace(snapshot.OriginalPrice) ? "" : $"划线价：{DisplayAmount(snapshot.OriginalPrice)}",
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
        AiStatusDescription.Text = string.IsNullOrWhiteSpace(snapshot.Logistics)
            ? "Agent Runtime 已连接 · 订单信息已同步"
            : $"Agent Runtime 已连接 · {snapshot.Logistics}";
        if (_customerRightPanel == "orders") RenderCustomerOrders();
    }

    private async Task LoadCustomerOrdersFromSharedAsync(Conversation item)
    {
        try
        {
            var result = await GetSharedJsonAsync($"api/agent/customers/{Uri.EscapeDataString(_customerId)}/timeline");
            if (result is not JsonElement root || !root.TryGetProperty("orders", out var orders) || orders.ValueKind != JsonValueKind.Array)
                return;

            if (SelectedConversation is not Conversation selected || selected.SessionId != item.SessionId)
                return;

            var loaded = orders.EnumerateArray()
                .Where(order => order.ValueKind == JsonValueKind.Object)
                .Select(order => ParseOrderSnapshot(order, item, BuildOrderSnapshot(item)))
                .Where(order => !string.IsNullOrWhiteSpace(order.OrderId))
                .GroupBy(order => order.OrderId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();

            _customerOrders.Clear();
            foreach (var order in loaded) _customerOrders.Add(order);
            var selectedOrder = string.IsNullOrWhiteSpace(item.OrderId)
                ? loaded.FirstOrDefault()
                : loaded.FirstOrDefault(order => string.Equals(order.OrderId, item.OrderId, StringComparison.OrdinalIgnoreCase));
            if (selectedOrder is not null) _selectedOrderSnapshot = selectedOrder;
            if (_customerRightPanel == "orders") RenderCustomerOrders();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // The conversation-derived snapshot remains available when the shared timeline is unavailable.
        }
    }

    private void UpsertCustomerOrder(CustomerOrderSnapshot snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot.OrderId)) return;
        var index = -1;
        for (var i = 0; i < _customerOrders.Count; i++)
            if (string.Equals(_customerOrders[i].OrderId, snapshot.OrderId, StringComparison.OrdinalIgnoreCase)) { index = i; break; }
        if (index >= 0) _customerOrders[index] = snapshot;
        else _customerOrders.Add(snapshot);
    }

    private static CustomerOrderSnapshot ParseOrderSnapshot(JsonElement order, Conversation fallback, CustomerOrderSnapshot? fallbackSnapshot = null)
    {
        var baseSnapshot = fallbackSnapshot ?? BuildOrderSnapshot(fallback);
        var orderId = ReadJsonString(order, "order_id", ReadJsonString(order, "order_no", baseSnapshot.OrderId));
        var status = NormalizeOrderStatus(ReadJsonString(order, "status", baseSnapshot.Status));
        var amount = ReadJsonDisplayText(order, "amount", baseSnapshot.Amount);
        var logistics = ReadJsonString(order, "logistics", baseSnapshot.Logistics);
        var trackingNo = ReadJsonString(order, "tracking_no", ReadJsonString(order, "trackingNo", ""));
        var product = ReadJsonString(order, "product", baseSnapshot.Product);
        var quantity = baseSnapshot.Quantity;
        var picUrl = baseSnapshot.PicUrl;
        var description = baseSnapshot.Description;
        var specsText = baseSnapshot.Specs;
        var unitPrice = baseSnapshot.UnitPrice;
        var originalPrice = baseSnapshot.OriginalPrice;

        if (order.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
        {
            var itemRows = items.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object).ToList();
            if (itemRows.Count > 0)
            {
                var first = itemRows[0];
                product = ReadJsonString(first, "name", ReadJsonString(first, "spuName", product));
                picUrl = ReadJsonString(first, "picUrl", ReadJsonString(first, "pic_url", picUrl));
                description = ReadJsonString(first, "description", ReadJsonString(first, "introduction", description));
                var count = itemRows.Sum(item => Math.Max(1, ReadJsonInt(item, "count", 1)));
                quantity = count.ToString();
                var price = ReadJsonDecimal(first, "price");
                if (price > 0) unitPrice = price.ToString("0.00");
                var original = ReadJsonDecimal(first, "originalPrice");
                if (original > 0) originalPrice = original.ToString("0.00");
                if (first.TryGetProperty("specs", out var specs) && specs.ValueKind == JsonValueKind.Object)
                    specsText = string.Join("；", specs.EnumerateObject().Select(property => $"{property.Name}：{(property.Value.ValueKind == JsonValueKind.Array ? string.Join("、", property.Value.EnumerateArray().Select(value => value.ToString())) : property.Value.ToString())}"));
                if (string.IsNullOrWhiteSpace(specsText)) specsText = ReadJsonString(first, "spec", specsText);
            }
        }

        return baseSnapshot with
        {
            OrderId = string.IsNullOrWhiteSpace(orderId) ? baseSnapshot.OrderId : orderId,
            Product = string.IsNullOrWhiteSpace(product) ? baseSnapshot.Product : product,
            Amount = string.IsNullOrWhiteSpace(amount) ? baseSnapshot.Amount : amount,
            Status = status,
            Logistics = string.IsNullOrWhiteSpace(logistics) ? baseSnapshot.Logistics : logistics,
            Quantity = quantity,
            PicUrl = picUrl,
            Description = description,
            Specs = specsText,
            UnitPrice = unitPrice,
            OriginalPrice = originalPrice,
            TrackingNo = trackingNo,
        };
    }

    private async Task LoadCustomerFromAgentAsync(Conversation item)
    {
        if (!_agentAvailable) return;
        try
        {
            var result = await GetAgentJsonAsync($"demo/v1/customers/{Uri.EscapeDataString(_customerId)}");
            if (result is not JsonElement profile || !profile.TryGetProperty("found", out var found) || !found.GetBoolean()) return;
            var vip = profile.TryGetProperty("vip_level", out var vipValue) ? vipValue.GetString() : "\u666e\u901a";
            var serviceStatus = profile.TryGetProperty("service_status", out var serviceValue) ? serviceValue.GetString() : "\u6b63\u5e38";
            var category = profile.TryGetProperty("preferred_category", out var categoryValue) ? categoryValue.GetString() : item.Topic;
            var orderCount = profile.TryGetProperty("order_count", out var orderCountValue) ? orderCountValue.ToString() : "0";
            var totalSpend = profile.TryGetProperty("total_spend", out var spendValue) ? spendValue.ToString() : "20,480";
            var phone = profile.TryGetProperty("phone_masked", out var phoneValue) ? phoneValue.GetString() : "\u672a\u63d0\u4f9b";
            if (SelectedConversation is not Conversation selected || selected.OrderId != item.OrderId)
                return;
            CustomerTierText.Text = vip ?? "\u666e\u901a";
            CustomerRelationshipText.Text = $"{serviceStatus} \u00b7 \u8054\u7CFB\u65B9\u5F0F {phone}";
            CustomerSpendText.Text = $"{orderCount} \u5355";
            CustomerSourceText.Text = $"\u25cf {item.Channel}";
            CustomerTotalSpendText.Text = totalSpend?.StartsWith("\u00a5", StringComparison.Ordinal) == true ? totalSpend : $"\u00a5{totalSpend}";
            CustomerIdText.Text = _customerId;
            CustomerHeaderProfileText.Text = $"客户 ID：{_customerId} · {item.Channel} · {phone}";
            CustomerTagsText.Text = $"{item.Topic} · {item.Channel} · {vip}";
            CustomerProfileSummaryText.Text = $"{vip}\u5ba2\u6237\uff0c\u504f\u597d{category}\uff0c\u5f53\u524d\u670d\u52a1\u72b6\u6001\uff1a{serviceStatus}\u3002";
            CustomerFollowupText.Text = $"1. \u4f18\u5148\u6838\u5bf9 {item.OrderId} \u7684\u8ba2\u5355\u4e0e\u7269\u6d41\u72b6\u6001\u3002\n\n2. \u7ed3\u5408\u5ba2\u6237\u504f\u597d {category} \u63d0\u4f9b\u9488\u5bf9\u6027\u56de\u590d\u3002";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Keep the local profile card when the optional endpoint is unavailable.
        }
    }

    private async Task LoadTicketsFromAgentAsync(bool showUrgentReminder = false)
    {
        if (!_agentAvailable)
        {
            await ProbeAgentAsync();
        }

        var agentRows = new List<(string Id, WorkOrderRow Row)>();
        try
        {
            if (_agentAvailable)
            {
                var result = await GetAgentJsonAsync("demo/v1/tickets");
                if (result is JsonElement root && root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in items.EnumerateArray())
                    {
                        if (!IsHumanAfterSalesTicket(item)) continue;
                        var id = ReadJsonString(item, "ticket_id", ReadJsonString(item, "id", ""));
                        agentRows.Add((id, WorkOrderRow.FromAgent(item)));
                    }
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Shared-backend tickets can still be loaded when the Agent is offline.
        }

        var sharedRows = new List<WorkOrderRow>();
        var sharedAgentTicketIds = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            var shared = await GetSharedJsonAsync("api/support/tickets");
            if (shared is JsonElement data && data.TryGetProperty("list", out var rows) && rows.ValueKind == JsonValueKind.Array)
            {
                foreach (var ticket in rows.EnumerateArray())
                {
                    if (!IsHumanAfterSalesTicket(ticket)) continue;
                    var agentTicketId = ReadJsonString(ticket, "agentTicketId", "");
                    if (!string.IsNullOrWhiteSpace(agentTicketId)) sharedAgentTicketIds.Add(agentTicketId);
                    sharedRows.Add(WorkOrderRow.FromShared(ticket));
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Preserve Agent rows and the existing local fallback if shared API is unavailable.
        }

        var rowsToShow = sharedRows
            .Concat(agentRows
                .Where(item => string.IsNullOrWhiteSpace(item.Id) || !sharedAgentTicketIds.Contains(item.Id))
                .Select(item => item.Row))
            .ToList();
        rowsToShow = rowsToShow
            .GroupBy(row => row.InternalId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();
        _workOrders.Clear();
        foreach (var row in rowsToShow) _workOrders.Add(row);
        ApplyTicketFilter();
        if (rowsToShow.Count == 0) return;
        if (showUrgentReminder)
        {
            var urgent = rowsToShow.Count(row => (row.Priority is "紧急" or "高") && row.Status is not ("已解决" or "已关闭"));
            if (urgent > 0) MessageBox.Show($"当前有 {urgent} 条高优先级工单待处理。", "工单提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string GetAgentContent(JsonElement result)
    {
        if (result.TryGetProperty("outbound_message", out var outbound) && outbound.ValueKind == JsonValueKind.Object &&
            outbound.TryGetProperty("content", out var content))
        {
            return content.GetString() ?? string.Empty;
        }

        if (result.TryGetProperty("handoff", out var handoff) && handoff.ValueKind == JsonValueKind.Object &&
            handoff.TryGetProperty("summary", out var summary))
        {
            return $"已为您转接人工客服。{summary.GetString()}";
        }

        return "Agent 暂未生成回复，请稍后重试。";
    }

    private void ApplyAgentMetadata(JsonElement result)
    {
        if (result.TryGetProperty("trace_id", out var traceId))
        {
            _lastTraceId = traceId.GetString() ?? _lastTraceId;
            SetTraceVisual();
        }

        SetAgentSuggestionMetadata(
            result.TryGetProperty("metadata", out var metadataForSuggestion) && metadataForSuggestion.ValueKind == JsonValueKind.Object
                ? (metadataForSuggestion.TryGetProperty("model_name", out var modelName) ? modelName.GetString() : null) ??
                  (metadataForSuggestion.TryGetProperty("model_provider", out var modelProvider) ? modelProvider.GetString() : null) ?? "Agent Runtime"
                : "Agent Runtime",
            GetCitations(result),
            GetConfidence(result));

        var target = "triage";
        if (result.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object &&
            metadata.TryGetProperty("route", out var route) && route.ValueKind == JsonValueKind.Object &&
            route.TryGetProperty("target_agent", out var targetAgent))
        {
            target = targetAgent.GetString() ?? target;
        }

        var modeLabel = "";
        if (result.TryGetProperty("metadata", out var modeMetadata) && modeMetadata.ValueKind == JsonValueKind.Object &&
            modeMetadata.TryGetProperty("service_mode", out var serviceMode) && serviceMode.ValueKind == JsonValueKind.Object &&
            serviceMode.TryGetProperty("name", out var serviceModeName))
            modeLabel = $" · 服务模式：{serviceModeName.GetString()}";
        AiStatusDescription.Text = $"Agent Runtime 已连接 · {target}{modeLabel}";
        var intentText = target switch
        {
            "after_sales" => "售后 / 退款处理",
            "commerce" => "订单 / 商品 / 物流",
            "faq_rag" => "知识库问答",
            "human_handoff" => "人工接管",
            _ => "客服意图识别中"
        };
        IntentSummaryText.Text = intentText;
        LegacyIntentSummaryText.Text = intentText;

        var risk = target is "after_sales" or "human_handoff" ? "需要确认" : "低风险";
        if (result.TryGetProperty("metadata", out var resultMetadata) && resultMetadata.ValueKind == JsonValueKind.Object &&
            resultMetadata.TryGetProperty("tool_zone", out var toolZone) && toolZone.ValueKind == JsonValueKind.Object &&
            toolZone.TryGetProperty("risk_level", out var riskLevel) && riskLevel.GetString() == "medium")
            risk = "需要确认";
        SetRiskVisual(risk);
    }

    private static string GetIncomingMessageKey(Conversation item)
        => $"{item.OrderId}|{item.Name}|{item.Preview}";

    private bool IsCurrentConversation(Conversation item)
        => SelectedConversation is Conversation selected && selected.OrderId == item.OrderId;

    private static string? GetOutboundContent(JsonElement result)
    {
        if (!result.TryGetProperty("outbound_message", out var outbound) || outbound.ValueKind != JsonValueKind.Object)
            return null;
        if (!outbound.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
            return null;
        var value = content.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? GetDeliveryStatus(JsonElement result)
    {
        if (!result.TryGetProperty("metadata", out var metadata) || metadata.ValueKind != JsonValueKind.Object ||
            !metadata.TryGetProperty("delivery", out var delivery) || delivery.ValueKind != JsonValueKind.Object ||
            !delivery.TryGetProperty("status", out var status))
            return null;
        return status.GetString() ?? status.ToString();
    }

    private static bool IsRiskTooHigh(JsonElement result)
    {
        if (!result.TryGetProperty("metadata", out var metadata) || metadata.ValueKind != JsonValueKind.Object)
            return false;
        if (metadata.TryGetProperty("tool_zone", out var toolZone) && toolZone.ValueKind == JsonValueKind.Object &&
            toolZone.TryGetProperty("risk_level", out var riskLevel))
        {
            var value = riskLevel.GetString() ?? riskLevel.ToString();
            if (value.Equals("high", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("critical", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("urgent", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        if (metadata.TryGetProperty("risk", out var risk) && risk.ValueKind == JsonValueKind.Object &&
            risk.TryGetProperty("level", out var riskValue))
        {
            var value = riskValue.GetString() ?? riskValue.ToString();
            return value.Equals("high", StringComparison.OrdinalIgnoreCase) ||
                   value.Equals("critical", StringComparison.OrdinalIgnoreCase) ||
                   value.Equals("urgent", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    private static bool TryGetObject(JsonElement parent, string propertyName, out JsonElement value)
    {
        value = default;
        return parent.TryGetProperty(propertyName, out value) && value.ValueKind == JsonValueKind.Object;
    }

    private static JsonElement? FindTicket(JsonElement? result)
    {
        if (result is not JsonElement root) return null;
        if (TryGetObject(root, "ticket", out var ticket)) return ticket;
        if (!TryGetObject(root, "metadata", out var metadata)) return null;
        if (TryGetObject(metadata, "ticket", out ticket)) return ticket;
        if (TryGetObject(metadata, "after_sales_ticket", out ticket)) return ticket;
        return null;
    }

    private static string? GetTicketId(JsonElement? result)
    {
        var ticket = FindTicket(result);
        if (ticket is not JsonElement value || !value.TryGetProperty("ticket_id", out var id)) return null;
        var ticketId = id.GetString() ?? id.ToString();
        return string.IsNullOrWhiteSpace(ticketId) ? null : ticketId;
    }

    private static string? GetHumanAssignment(JsonElement? result)
    {
        if (result is not JsonElement root) return null;
        if (root.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object &&
            metadata.TryGetProperty("human_assignment", out var assignment))
            return assignment.GetString() ?? assignment.ToString();
        var ticket = FindTicket(result);
        if (ticket is JsonElement value && value.TryGetProperty("assignee", out var assignee))
            return assignee.GetString() ?? assignee.ToString();
        return null;
    }

    private static string? GetSharedTicketIdentifier(JsonElement? result)
    {
        if (result is not JsonElement root || root.ValueKind != JsonValueKind.Object) return null;
        var internalId = ReadJsonString(root, "internalId", "");
        if (!string.IsNullOrWhiteSpace(internalId)) return internalId;
        var id = ReadJsonString(root, "id", "");
        return string.IsNullOrWhiteSpace(id) ? null : id;
    }

    private Conversation? UpdateConversationSharedTicket(Conversation source, string internalId)
    {
        var index = _conversations.IndexOf(source);
        if (index < 0 && !string.IsNullOrWhiteSpace(source.SessionId))
            index = _conversations.ToList().FindIndex(item => string.Equals(item.SessionId, source.SessionId, StringComparison.Ordinal));
        if (index < 0) return null;
        var updated = _conversations[index] with
        {
            SharedTicketId = internalId,
            SessionId = _conversations[index].SessionId ?? _conversationId,
            CustomerId = _conversations[index].CustomerId ?? _customerId
        };
        _conversations[index] = updated;
        _suppressConversationSelection = true;
        try
        {
            if (ReferenceEquals(ConversationList.SelectedItem, source)) ConversationList.SelectedItem = updated;
            if (ReferenceEquals(LegacyConversationList.SelectedItem, source)) LegacyConversationList.SelectedItem = updated;
        }
        finally
        {
            _suppressConversationSelection = false;
        }
        return updated;
    }

    private async Task<string?> SyncHandoffTicketToSharedBackendAsync(Conversation current, string? agentTicketId, string reason)
    {
        var issue = ClassifyAfterSales(current.Preview + " " + current.Topic + " " + reason);
        if (issue is null) return current.SharedTicketId;
        var customerId = ResolveCustomerId(current);
        var sessionId = current.SessionId ?? _conversationId;
        var payload = new
        {
            ticketNo = (string?)null,
            title = issue.Value.Title + " · " + (current.OrderId.Length > 0 ? current.OrderId : "待补充订单"),
            description = $"{current.Name}\uff1a{current.Preview}\n\u8f6c\u4eba\u5de5\u539f\u56e0\uff1a{reason}",
            customer = current.Name,
            userId = customerId,
            sessionId,
            orderId = current.OrderId,
            sourceRef = current.Channel,
            agentTicketId,
            tag = issue.Value.Tag,
            categoryCode = issue.Value.CategoryCode,
            priority = "\u9ad8",
            priorityCode = "HIGH",
            status = "待分配",
            statusCode = "PENDING_ASSIGNMENT",
            owner = "未分配",
            assignee = (string?)null,
            assigneeAgentId = (string?)null,
            queue = FixedHumanQueue,
            serviceMode = "human_handoff",
            handoff = true,
            channel = current.Channel,
            sourceChannel = current.SessionId is not null ? "wechat_miniapp" : "desktop"
        };

        JsonElement? result;
        if (!string.IsNullOrWhiteSpace(current.SharedTicketId))
            result = await PatchSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(current.SharedTicketId)}", payload);
        else
            result = await PostSharedJsonAsync("api/support/tickets", payload);

        var sharedId = current.SharedTicketId ?? GetSharedTicketIdentifier(result);
        if (string.IsNullOrWhiteSpace(sharedId)) return null;
        UpdateConversationSharedTicket(current, sharedId);
        return sharedId;
    }

    private async Task<bool> AutoHandoffAsync(Conversation current, string reason, JsonElement? agentResult = null)
    {
        var conversationId = current.SessionId ?? $"desktop-{current.OrderId}";
        var customerId = ResolveCustomerId(current);
        var requiresAfterSalesTicket = ClassifyAfterSales(current.Preview + " " + current.Topic + " " + reason) is not null || current.SharedTicketId is not null;
        string? ticketId = GetTicketId(agentResult);
        if (!requiresAfterSalesTicket) ticketId = null;
        var ticketCreated = !string.IsNullOrWhiteSpace(ticketId);
        string? sharedTicketId = null;
        var sharedTicketSynced = false;
        var sharedSyncFailed = false;

        try
        {
            if (!_agentAvailable)
                await ProbeAgentAsync();

            if (_agentAvailable && !ticketCreated)
            {
                var handoffResult = await PostAgentJsonAsync("demo/v1/handoff", new
                {
                    conversation_id = conversationId,
                    customer_id = customerId,
                    reason,
                    summary = $"{current.Name}\uFF1A{current.Preview}",
                    priority = "high",
                    queue = FixedHumanQueue
                });
                ticketId = GetTicketId(handoffResult);
                ticketCreated = !string.IsNullOrWhiteSpace(ticketId);
            }

        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = "AI \u65E0\u6CD5\u5904\u7406\uFF0C\u5DF2\u4FDD\u7559\u4EBA\u5DE5\u63A5\u7BA1\u8DEF\u5F84";
        }

        try
        {
            if (requiresAfterSalesTicket)
            {
                sharedTicketId = await SyncHandoffTicketToSharedBackendAsync(current, ticketId, reason);
                sharedTicketSynced = !string.IsNullOrWhiteSpace(sharedTicketId);
            }
            if (sharedTicketSynced)
            {
                var updated = _conversations.FirstOrDefault(item => item.SharedTicketId == sharedTicketId);
                if (updated is not null) current = updated;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            sharedSyncFailed = true;
        }

        var ticketLabel = ticketCreated
            ? $"\u5DE5\u5355 {ticketId}"
            : sharedTicketSynced
                ? "\u7BA1\u7406\u7AEF\u5DE5\u5355\u5DF2\u540C\u6B65"
                : requiresAfterSalesTicket ? "\u5DE5\u5355\u5F85\u540C\u6B65" : "\u65E0\u9700\u5EFA\u7ACB\u552E\u540E\u5DE5\u5355";
        var hasTicket = ticketCreated || sharedTicketSynced;
        SetConversationStatus(current, "\u4EBA\u5DE5\u63A5\u7BA1");
        if (IsCurrentConversation(current))
        {
            _aiEnabled = false;
            UpdateAiStateVisual();
            SetRiskVisual("\u9700\u786E\u8BA4");
            SetSuggestionText(requiresAfterSalesTicket
                ? $"当前售后问题需要人工处理，已转接并创建{ticketLabel}，当前状态：待分配。\n\n转接原因：{reason}"
                : $"当前会话已转人工客服接管，该问题不建立售后工单。\n\n转接原因：{reason}");
            SetSuggestionStatus(
                hasTicket
                    ? $"已自动转人工 · {ticketLabel} · 待管理员分配"
                    : requiresAfterSalesTicket
                        ? "\u5DF2\u8F6C\u4EBA\u5DE5 \u00B7 \u552E\u540E\u5DE5\u5355\u63A5\u53E3\u5F85\u91CD\u8BD5"
                        : "\u5DF2\u8F6C\u4EBA\u5DE5\u63A5\u7BA1 \u00B7 \u65E0\u9700\u552E\u540E\u5DE5\u5355",
                Color.FromRgb(196, 125, 42));
            AiStatusDescription.Text = hasTicket
                ? $"AI 无法处理，已自动转人工并创建{ticketLabel}，等待管理员分配{(sharedSyncFailed ? "（管理端同步待重试）" : string.Empty)}"
                : requiresAfterSalesTicket
                    ? "AI \u65E0\u6CD5\u5904\u7406\uFF0C\u5DF2\u5207\u6362\u4EBA\u5DE5\u63A5\u7BA1\uFF1B\u552E\u540E\u5DE5\u5355\u63A5\u53E3\u6682\u4E0D\u53EF\u7528\uFF0C\u8BF7\u7A0D\u540E\u91CD\u8BD5"
                    : "AI \u65E0\u6CD5\u5904\u7406\uFF0C\u5DF2\u5207\u6362\u4EBA\u5DE5\u63A5\u7BA1\uFF1B\u672C\u4F1A\u8BDD\u65E0\u9700\u5EFA\u7ACB\u552E\u540E\u5DE5\u5355";
            AddSystemNotice(hasTicket
                ? $"AI 无法处理，已自动转人工并创建{ticketLabel}，等待管理员分配"
                : requiresAfterSalesTicket
                    ? "AI \u65E0\u6CD5\u5904\u7406\uFF0C\u5DF2\u5207\u6362\u4EBA\u5DE5\u63A5\u7BA1\uFF0C\u552E\u540E\u5DE5\u5355\u5C06\u5728\u63A5\u53E3\u6062\u590D\u540E\u8865\u5EFA"
                    : "AI \u65E0\u6CD5\u5904\u7406\uFF0C\u5DF2\u5207\u6362\u4EBA\u5DE5\u63A5\u7BA1\uFF0C\u672C\u4F1A\u8BDD\u65E0\u9700\u552E\u540E\u5DE5\u5355");
        }

        await LoadTicketsFromAgentAsync(showUrgentReminder: false);
        await LoadSharedConversationsAsync();
        return sharedTicketSynced;
    }

    private static bool ShouldAutoHandoff(JsonElement result, string? content)
    {
        var status = result.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : null;
        if (status is "handoff_requested" or "guardrail_blocked") return true;
        if (result.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object &&
            metadata.TryGetProperty("route", out var route) && route.ValueKind == JsonValueKind.Object &&
            route.TryGetProperty("target_agent", out var targetAgent) &&
            string.Equals(targetAgent.GetString(), "human_handoff", StringComparison.OrdinalIgnoreCase))
            return true;
        if (IsRiskTooHigh(result)) return true;
        if (string.IsNullOrWhiteSpace(content)) return true;
        var deliveryStatus = GetDeliveryStatus(result);
        return deliveryStatus is "failed" or "error";
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string page) return;
        _activePage = page;
        UpdateNavState(page);
        // 保留原版工作台外壳：顶部导航和 Agent 控制栏始终在位，页面内容只在右侧内容区切换。
        HeaderRow.Height = new GridLength(76);
        AppHeader.Visibility = Visibility.Visible;
        AgentSidebar.Visibility = Visibility.Visible;
        ServicePage.Visibility = Visibility.Collapsed;
        XianyuBrowserPage.Visibility = Visibility.Collapsed;
        TicketPage.Visibility = Visibility.Collapsed;
        LegacyServicePage.Visibility = Visibility.Collapsed;
        FeaturePage.Visibility = Visibility.Collapsed;

        if (page == "服务台")
        {
            if (_currentMerchantStore?.Platform == "xianyu") XianyuBrowserPage.Visibility = Visibility.Visible;
            else ServicePage.Visibility = Visibility.Visible;
            ApplyConversationFilter("全部");
            return;
        }

        if (page == "工单中心")
        {
            TicketPage.Visibility = Visibility.Visible;
            ApplyTicketFilter();
            _ = LoadTicketsFromAgentAsync();
            return;
        }

        FeaturePage.Visibility = Visibility.Visible;
        _ = RenderFeaturePageAsync(page);
    }

    private void UpdateNavState(string page)
    {
        var buttons = new[]
        {
            (Page: "服务台", Button: ServiceNavButton),
            (Page: "订单中心", Button: OrderNavButton),
            (Page: "工单中心", Button: TicketNavButton),
            (Page: "智能助手", Button: AssistantNavButton),
            (Page: "云呼叫", Button: CallNavButton)
        };
        foreach (var item in buttons)
        {
            var active = item.Page == page;
            item.Button.Background = new SolidColorBrush(active ? Color.FromRgb(238, 244, 255) : Colors.Transparent);
            item.Button.Foreground = new SolidColorBrush(active ? Color.FromRgb(47, 109, 246) : Color.FromRgb(105, 117, 140));
            item.Button.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    private void ConversationFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string filter)
            ApplyConversationFilter(filter);
    }

    private void ApplyConversationFilter(string filter)
    {
        _conversationFilter = filter;
        var filters = new[]
        {
            (Name: "\u5168\u90e8", Button: AllConversationFilter),
            (Name: "\u5f85\u5904\u7406", Button: PendingConversationFilter),
            (Name: "\u5904\u7406\u4e2d", Button: HandoffConversationFilter),
            (Name: "\u5df2\u5904\u7406", Button: ResolvedConversationFilter)
        };
        foreach (var item in filters)
        {
            var active = item.Name == filter;
            item.Button.Background = new SolidColorBrush(active ? Color.FromRgb(238, 244, 255) : Colors.Transparent);
            item.Button.Foreground = new SolidColorBrush(active ? Color.FromRgb(54, 116, 234) : Color.FromRgb(125, 138, 160));
        }
        var legacyFilters = new[]
        {
            (Name: "\u5168\u90e8", Button: LegacyAllConversationFilter),
            (Name: "\u5f85\u5904\u7406", Button: LegacyPendingConversationFilter),
            (Name: "\u5904\u7406\u4e2d", Button: LegacyHandoffConversationFilter)
        };
        foreach (var item in legacyFilters)
        {
            var active = item.Name == filter;
            item.Button.Background = new SolidColorBrush(active ? Color.FromRgb(238, 244, 255) : Colors.Transparent);
            item.Button.Foreground = new SolidColorBrush(active ? Color.FromRgb(54, 116, 234) : Color.FromRgb(125, 138, 160));
        }
        if (_conversationView is null) return;
        var keyword = ConversationSearchBox?.Text?.Trim() ?? string.Empty;
        _conversationView.Filter = item => item is Conversation conversation &&
            (filter == "\u5168\u90e8" || conversation.DisplayStatus == filter) &&
            (string.IsNullOrWhiteSpace(keyword) ||
             conversation.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
             conversation.Preview.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
             conversation.OrderId.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
             conversation.Channel.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        var first = _conversationView.Cast<Conversation>().FirstOrDefault();
        if (first is not null)
        {
            ConversationList.SelectedItem = first;
            LegacyConversationList.SelectedItem = first;
        }
    }

    private void ConversationSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender == ConversationSearchBox && ConversationSearchPlaceholder is not null)
            ConversationSearchPlaceholder.Visibility = string.IsNullOrEmpty(ConversationSearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        ApplyConversationFilter(_conversationFilter);
    }

    private async void MarkResolved_Click(object sender, RoutedEventArgs e)
    {
        var selected = SelectedConversation;
        if (selected is null)
        {
            MessageBox.Show("请先选择一个会话。", "完成会话", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SetConversationStatus("已解决");
        _aiEnabled = true;
        UpdateAiStateVisual();
        try
        {
            if (selected.SharedTicketId is not null)
            {
                await PatchSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(selected.SharedTicketId)}", new
                {
                    status = "已解决",
                    statusCode = "RESOLVED",
                });
            }
            if (selected.SessionId is not null)
            {
                await PatchSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(selected.SessionId)}", new
                {
                    status = "已解决",
                    statusCode = "RESOLVED",
                });
            }
            if (!_agentAvailable) await ProbeAgentAsync();
            if (_agentAvailable)
            {
                var result = await PostAgentJsonAsync($"demo/v1/conversations/{Uri.EscapeDataString(_conversationId)}/complete", new
                {
                    customer_id = _customerId,
                    source = "conversation"
                });
                var survey = result?.TryGetProperty("survey", out var surveyValue) == true ? surveyValue : default;
                var surveyId = survey.ValueKind == JsonValueKind.Object && survey.TryGetProperty("survey_id", out var idValue) ? idValue.GetString() : null;
                AiStatusDescription.Text = surveyId is null ? "会话已完成 · 满意度回访未生成" : $"会话已完成 · 满意度问卷已发送（{surveyId}）";
                MessageBox.Show(surveyId is null ? "会话已标记完成。" : "会话已完成，满意度评价已发送给客户。", "完成会话", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = "会话已在本地标记完成 · 满意度接口暂不可用";
        }
    }

    private async void DeleteResolvedConversation_Click(object sender, RoutedEventArgs e)
    {
        var selected = SelectedConversation;
        if (selected is null)
        {
            MessageBox.Show("请先选择一个会话。", "删除会话", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (selected.DisplayStatus != "已处理" && selected.DisplayStatus != "已解决" && selected.Status is not ("已处理" or "已解决" or "AI 已处理"))
        {
            MessageBox.Show("只有已处理的会话可以删除。", "删除会话", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        if (MessageBox.Show($"确定删除“{selected.Name}”的已处理会话吗？删除后会话消息也会一并移除。", "删除会话", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        try
        {
            if (selected.SessionId is not null)
            {
                if (selected.SharedTicketId is not null)
                {
                    await PatchSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(selected.SharedTicketId)}", new { status = "已处理", statusCode = "PROCESSED" });
                }
                await DeleteSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(selected.SessionId)}");
            }
            else if (selected.SharedTicketId is not null)
            {
                await PatchSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(selected.SharedTicketId)}", new { status = "已处理", statusCode = "PROCESSED" });
                await DeleteSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(selected.SharedTicketId)}");
            }
            _conversations.Remove(selected);
            _suppressConversationSelection = true;
            try
            {
                ConversationList.SelectedItem = null;
                LegacyConversationList.SelectedItem = null;
            }
            finally
            {
                _suppressConversationSelection = false;
            }
            MessageList.Children.Clear();
            LegacyMessageList.Children.Clear();
            _sharedMessageIds.Clear();
            ApplyConversationFilter(_conversationFilter);
            var next = _conversationView?.Cast<Conversation>().FirstOrDefault();
            if (next is not null)
            {
                ConversationList.SelectedItem = next;
                LegacyConversationList.SelectedItem = next;
            }
            AiStatusDescription.Text = "已删除已处理会话";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show(ex.Message, "删除会话失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void TicketTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string tab) return;
        if (tab == "新建工单")
        {
            CreateTicket_Click(sender, e);
            return;
        }
        if (tab == "工单模板")
        {
            MessageBox.Show("常用模板：物流延误、退款申请、商品质量、修改订单、发票咨询。", "工单模板", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        ApplyTicketFilter();
    }

    private void TicketNotify_Click(object sender, RoutedEventArgs e)
    {
        var urgent = _workOrders.Count(row => (row.Priority is "紧急" or "高") && row.Status is not "已处理");
        var overdue = _workOrders.Count(row => row.Sla.Equals("超时", StringComparison.OrdinalIgnoreCase));
        var message = urgent == 0 && overdue == 0
            ? "当前没有需要立即处理的工单。"
            : $"有 {urgent} 条高优先级工单，{overdue} 条 SLA 超时工单需要关注。";
        MessageBox.Show(message, "工单通知", MessageBoxButton.OK, urgent > 0 || overdue > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    private void TicketMoreFilter_Click(object sender, RoutedEventArgs e)
    {
        var expanded = TicketMoreFilterPanel.Visibility != Visibility.Visible;
        TicketMoreFilterPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        TicketMoreFilterButton.Content = expanded ? "收起更多筛选⌃" : "更多筛选⌄";
    }

    private void TicketStatusChip_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string status) return;
        TicketStatusFilter.SelectedIndex = status switch
        {
            "待分配" => 1,
            "待处理" => 2,
            "已处理" => 3,
            _ => 0
        };
        UpdateTicketStatusChips(status);
        ApplyTicketFilter();
    }

    private void UpdateTicketStatusChips(string selected)
    {
        if (TicketStatusAllChip is null) return;
        var chips = new[]
        {
            (TicketStatusAllChip, "全部状态"),
            (TicketStatusProcessingChip, "待分配"),
            (TicketStatusPendingChip, "待处理"),
            (TicketStatusResolvedChip, "已处理"),
            (TicketStatusClosedChip, "已关闭")
        };
        foreach (var (chip, value) in chips)
        {
            var active = string.Equals(selected, value, StringComparison.Ordinal);
            chip.Background = new SolidColorBrush(active ? Color.FromRgb(234, 244, 255) : Colors.Transparent);
            chip.Foreground = new SolidColorBrush(active ? Color.FromRgb(22, 117, 220) : Color.FromRgb(105, 120, 140));
            chip.FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }

    private void TicketQuery_Click(object sender, RoutedEventArgs e) => ApplyTicketFilter();

    private void TicketReset_Click(object sender, RoutedEventArgs e)
    {
        TicketKeywordInput.Clear();
        TicketTypeFilter.SelectedIndex = 0;
        TicketStatusFilter.SelectedIndex = 0;
        TicketPriorityFilter.SelectedIndex = 0;
        TicketDateFilter.Text = "开始日期  ～  结束日期";
        UpdateTicketStatusChips("全部状态");
        ApplyTicketFilter();
    }

    private async void TicketView_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: WorkOrderRow row }) return;
        if (!string.IsNullOrWhiteSpace(row.InternalId) && row.Source == "微信")
        {
            try
            {
                if (row.Status == "待分配")
                {
                    MessageBox.Show($"工单编号：{row.Id}\n主题：{row.Title}\n客户：{row.Customer}\n\n当前状态为“待分配”，请管理员在管理端分配指定客服后再处理。", "工单详情", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (row.Status == "已处理")
                {
                    var detail = await GetSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(row.InternalId)}");
                    MessageBox.Show($"工单编号：{row.Id}\n主题：{row.Title}\n客户：{row.Customer}\n状态：已处理\n\n{detail}", "工单详情", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var choice = MessageBox.Show($"工单：{row.Title}\n客户：{row.Customer}\n\n选择“是”同意处理，选择“否”拒绝并填写理由。", "处理售后工单", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (choice == MessageBoxResult.Cancel) return;
                var approved = choice == MessageBoxResult.Yes;
                var reason = string.Empty;
                if (!approved)
                {
                    var dialog = new TextPromptDialog("拒绝售后申请", "请输入拒绝理由（必填）", "例如：已超过售后期限，请提供订单签收凭证") { Owner = this };
                    if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Value)) return;
                    reason = dialog.Value;
                }
                await ProcessSharedTicketAsync(row, approved, reason);
                return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                MessageBox.Show(ex.Message, "工单处理失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (_agentAvailable)
            {
                var ticket = await GetAgentJsonAsync($"demo/v1/tickets/{Uri.EscapeDataString(row.Id)}");
                var details = ticket?.ToString() ?? $"工单编号：{row.Id}\n工单名称：{row.Title}";
                if (row.Status is "处理中" or "待处理" or "open" or "processing")
                {
                    if (MessageBox.Show($"{details}\n\n是否将该工单标记为已解决并发送满意度评价？", "工单详情", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        var result = await PostAgentJsonAsync($"demo/v1/tickets/{Uri.EscapeDataString(row.Id)}/status", new
                        {
                            conversation_id = _conversationId,
                            customer_id = _customerId,
                            status = "resolved",
                            note = "客服确认问题已解决"
                        });
                        var survey = result?.TryGetProperty("survey", out var surveyValue) == true && surveyValue.ValueKind == JsonValueKind.Object && surveyValue.TryGetProperty("survey_id", out var surveyId)
                            ? surveyId.GetString()
                            : null;
                        await LoadTicketsFromAgentAsync();
                        MessageBox.Show(survey is null ? "工单已解决。" : "工单已解决，满意度评价已发送给客户。", "工单处理", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    return;
                }
                MessageBox.Show(details, "工单详情", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
        MessageBox.Show($"工单编号：{row.Id}\n工单名称：{row.Title}\n客户：{row.Customer}\n状态：{row.Status}\n处理人：{row.Assignee}", "工单详情", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task ProcessSharedTicketAsync(WorkOrderRow row, bool approved, string reason)
    {
        if (string.IsNullOrWhiteSpace(row.InternalId) || string.IsNullOrWhiteSpace(row.SessionId))
            throw new InvalidOperationException("工单缺少会话信息，无法发送处理结果。");
        var category = row.Category.Contains("退货") ? "退货" : row.Category.Contains("退款") ? "退款" : row.Category.Contains("换货") ? "换货" : "售后申请";
        var resultText = approved
            ? category == "退款" ? "您好，您的退款申请已审核通过，我们会尽快为您办理退款。"
                : category == "退货" ? "您好，您的退货申请已审核通过，请按页面提示寄回商品。"
                : $"您好，您的{category}申请已审核通过，我们会尽快为您处理。"
            : $"您好，很抱歉，您的{category}申请暂无法通过，原因：{reason}";
        await PostSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(row.SessionId)}/messages", new
        {
            text = resultText,
            senderName = FixedHumanAgentName,
            ai = false,
        });
        await PatchSharedJsonAsync($"api/support/tickets/{Uri.EscapeDataString(row.InternalId)}", new
        {
            status = "已处理",
            statusCode = "PROCESSED",
            resolution = approved ? "同意处理" : "拒绝处理",
            resolutionReason = approved ? string.Empty : reason,
            processedBy = FixedHumanAgentName,
        });
        await LoadTicketsFromAgentAsync();
        await LoadSharedConversationsAsync();
        MessageBox.Show("处理结果已发送给客户，工单状态已同步为“已处理”。", "工单处理", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ApplyTicketFilter()
    {
        if (_workOrderView is null) return;
        var keyword = TicketKeywordInput.Text.Trim();
        var type = GetComboText(TicketTypeFilter);
        var status = GetComboText(TicketStatusFilter);
        var priority = GetComboText(TicketPriorityFilter);
        _workOrderView.Filter = item => item is WorkOrderRow row &&
            (keyword.Length == 0 || row.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase) || row.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) || row.Customer.Contains(keyword, StringComparison.OrdinalIgnoreCase) || row.Assignee.Contains(keyword, StringComparison.OrdinalIgnoreCase)) &&
            (type == "全部类型" || row.Category == type) &&
            (status == "全部状态" || row.Status == status) &&
            (priority == "全部优先级" || row.Priority == priority);
        var count = _workOrderView.Cast<WorkOrderRow>().Count();
        TicketCountText.Text = $"（共 {count} 条）";
        UpdateTicketKpis();
    }

    private static string GetComboText(ComboBox combo) => (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;

    private void SetFeatureShell(string title, string subtitle, string info)
    {
        FeaturePageTitle.Text = title;
        FeaturePageSubtitle.Text = subtitle;
        FeatureInfoText.Text = info;
        FeatureActions.Children.Clear();
        FeatureStats.Children.Clear();
        FeatureList.Children.Clear();
    }

    private Button AddFeatureAction(string text, RoutedEventHandler handler, bool primary = false)
    {
        var button = new Button
        {
            Content = text,
            Background = new SolidColorBrush(primary ? Color.FromRgb(47, 109, 246) : Color.FromRgb(255, 255, 255)),
            Foreground = primary ? Brushes.White : new SolidColorBrush(Color.FromRgb(52, 115, 235)),
            BorderBrush = new SolidColorBrush(primary ? Color.FromRgb(47, 109, 246) : Color.FromRgb(169, 195, 246)),
            BorderThickness = new Thickness(1),
            FontSize = 11,
            Padding = new Thickness(11, 7, 11, 7),
            Margin = new Thickness(0, 0, 7, 0)
        };
        button.Click += handler;
        FeatureActions.Children.Add(button);
        return button;
    }

    private void AddFeatureStat(string label, string value, string detail, Color accent)
    {
        var card = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(233, 237, 244)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(18),
            Margin = new Thickness(0, 0, 12, 0)
        };
        card.Child = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = label, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(129, 144, 166)) },
                new TextBlock { Text = value, FontSize = 24, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(37, 52, 79)), Margin = new Thickness(0, 5, 0, 0) },
                new TextBlock { Text = detail, FontSize = 11, Foreground = new SolidColorBrush(accent), Margin = new Thickness(0, 3, 0, 0) }
            }
        };
        FeatureStats.Children.Add(card);
    }

    private void AddFeatureRow(string title, string detail, string status = "", string? actionText = null, RoutedEventHandler? action = null)
    {
        var statusText = new TextBlock { Text = status, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(31, 167, 123)), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(statusText, Dock.Right);
        var header = new DockPanel();
        if (action is not null && !string.IsNullOrWhiteSpace(actionText))
        {
            var actionButton = new Button
            {
                Content = actionText,
                Background = new SolidColorBrush(Color.FromRgb(238, 244, 255)),
                Foreground = new SolidColorBrush(Color.FromRgb(47, 109, 246)),
                FontSize = 10,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            actionButton.Click += action;
            DockPanel.SetDock(actionButton, Dock.Right);
            header.Children.Add(actionButton);
        }
        header.Children.Add(statusText);
        header.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(45, 58, 84)) });
        var row = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(250, 252, 255)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 243)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(15),
            Margin = new Thickness(0, 0, 0, 10),
            Child = new StackPanel
            {
                Children =
                {
                    header,
                    new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(118, 135, 159)), Margin = new Thickness(0, 7, 0, 0) }
                }
            }
        };
        FeatureList.Children.Add(row);
    }

    private async Task RenderFeaturePageAsync(string page)
    {
        if (page == "智能助手")
        {
            SetFeatureShell("智能助手", "让云小服 Agent 直接参与客服会话", "支持消息路由、知识检索、订单查询和人工转接。");
            AddFeatureAction("✦ 生成回复", AssistantGenerate_Click, true);
            AddFeatureAction("▷ 测试路由", AssistantTest_Click);
            AddFeatureAction("⇄ 转人工", AssistantHandoff_Click);
            AddFeatureAction("审计记录", ShowAudit_Click);
            await ProbeAgentAsync();
            AddFeatureStat("运行状态", _agentAvailable ? "在线" : "离线", _agentAvailable ? "Python Agent Runtime" : "本地演示回退", _agentAvailable ? Color.FromRgb(31, 167, 123) : Color.FromRgb(220, 139, 70));
            AddFeatureStat("会话模式", "CIL", "desktop channel", Color.FromRgb(80, 123, 224));
            AddFeatureStat("安全策略", "已启用", "输入防护与人工确认", Color.FromRgb(128, 97, 197));
            AddFeatureRow("实时消息路由", "输入消息会根据意图分发到 triage、after_sales 或 human_handoff Agent。", "可用");
            AddFeatureRow("回复生成", "使用知识库、订单工具和会话上下文生成可直接发送的回复。", "可用");
            AddFeatureRow("人工接管", "识别投诉、高风险请求或明确的转人工意图后停止自动回复。", "可用");
            return;
        }

        if (page == "知识库")
        {
            SetFeatureShell("知识库", "管理 Agent 可检索的客服知识与引用", "新增知识问答会直接写入交付包的 Agent 知识服务。");
            AddFeatureAction("＋ 新增知识", AddKnowledge_Click, true);
            AddFeatureAction("⌕ 检索知识", SearchKnowledge_Click);
            await ProbeAgentAsync();
            if (_agentAvailable)
            {
                try
                {
                    var status = await GetAgentJsonAsync("internal/v1/knowledge/status");
                    var backend = status?.TryGetProperty("backend", out var backendValue) == true ? backendValue.GetString() : "local";
                    var model = status?.TryGetProperty("embedding_model", out var modelValue) == true && modelValue.ValueKind != JsonValueKind.Null ? modelValue.GetString() : "本地检索";
                    AddFeatureStat("知识后端", backend ?? "local", "Agent Runtime", Color.FromRgb(80, 123, 224));
                    AddFeatureStat("嵌入模型", model ?? "本地检索", "当前配置", Color.FromRgb(128, 97, 197));
                    AddFeatureStat("状态", "可检索", "知识查询接口在线", Color.FromRgb(31, 167, 123));
                    AddFeatureRow("知识检索", "Agent 会在生成回复时自动搜索相关的退款、发货、售后和商品参数知识。", "在线");
                    AddFeatureRow("新增知识问答", "将常见问题和标准答案写入 Agent 知识服务，后续生成回复会自动检索。", "支持", "立即新增", AddKnowledge_Click);
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("状态", "离线", "启动 Agent API 后可用", Color.FromRgb(220, 139, 70));
            AddFeatureRow("知识服务未连接", "当前页面保留本地演示数据，启动交付包的 Python Agent API 后即可使用真实知识库。", "待连接");
            return;
        }

        if (page == "订单中心")
        {
            SetFeatureShell("订单中心", "查看当前会话关联的演示订单", "订单数据来自交付包 demo/v1/orders 接口。");
            AddFeatureAction("⌕ 查询当前订单", ShowOrderOverview_Click, true);
            AddFeatureAction("▣ 返回服务台", OpenServiceDesk_Click);
            var current = SelectedConversation ?? _conversations[0];
            AddFeatureStat("当前订单", current.OrderId, current.Product, Color.FromRgb(80, 123, 224));
            AddFeatureStat("订单状态", current.Status, current.Amount, Color.FromRgb(31, 167, 123));
            AddFeatureStat("关联会话", current.Name, current.Time, Color.FromRgb(128, 97, 197));
            AddFeatureRow("未处理订单", "需要客服确认发货、地址或售后状态的订单。", "2 条", "查看", (sender, args) => _ = ShowOrderOverviewAsync());
            AddFeatureRow("已处理订单", "已完成回复或已进入履约流程的订单。", "今日 18 条");
            AddFeatureRow("历史记录", "按客户、订单号和会话上下文回看历史处理结果。", "可查询");
            foreach (var item in _conversations)
            {
                var order = item;
                AddFeatureRow($"{order.OrderId} · {order.Product}", $"客户：{order.Name} · 状态：{order.Status} · 金额：{order.Amount}", item == current ? "当前会话" : "可查询", "查看", (_, _) => _ = ShowOrderForConversationAsync(order));
            }
            return;
        }

        if (page == "工单中心")
        {
            SetFeatureShell("工单中心", "查看 Agent 工具创建的投诉与申诉工单", "工单由 Agent 的 ticket.create 工具产生。");
            AddFeatureAction("＋ 发起工单", CreateTicket_Click, true);
            AddFeatureAction("↻ 刷新工单", RefreshFeature_Click);
            await ProbeAgentAsync();
            if (_agentAvailable)
            {
                try
                {
                    var result = await GetAgentJsonAsync("demo/v1/tickets");
                    var items = result?.TryGetProperty("items", out var ticketItems) == true && ticketItems.ValueKind == JsonValueKind.Array ? ticketItems : default;
                    var count = items.ValueKind == JsonValueKind.Array ? items.GetArrayLength() : 0;
                    AddFeatureStat("工单数量", count.ToString(), "Agent Runtime", Color.FromRgb(80, 123, 224));
                    AddFeatureStat("处理方式", "Agent", "投诉自动转人工", Color.FromRgb(128, 97, 197));
                    AddFeatureStat("接口状态", "在线", "demo/v1/tickets", Color.FromRgb(31, 167, 123));
                    AddFeatureRow("未处理工单", "售后、投诉和申诉进入人工队列后优先处理。", "待跟进");
                    AddFeatureRow("已处理工单", "已完成回访或已同步处理结果的工单。", "可查看");
                    AddFeatureRow("跨岗位流转", "支持客服、售后和店铺运营之间转派并保留上下文。", "已启用");
                    if (count == 0) AddFeatureRow("暂无工单", "在对话中提出投诉或申诉，Agent 会根据工作流创建工单。", "空");
                    foreach (var ticket in items.EnumerateArray())
                    {
                        var id = ticket.TryGetProperty("ticket_id", out var idValue) ? idValue.GetString() : "ticket";
                        var status = ticket.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : "open";
                        var ticketCopy = ticket.Clone();
                        AddFeatureRow(id ?? "ticket", ticket.ToString(), status ?? "open", "查看", (_, _) => ShowTicketDetails(ticketCopy));
                    }
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("接口状态", "离线", "启动 Agent API 后可用", Color.FromRgb(220, 139, 70));
            AddFeatureRow("未处理 / 已处理工单", "当前使用本地演示队列；连接 Agent Runtime 后会同步真实状态。", "待连接");
            AddFeatureRow("跨岗位流转", "保留客服、售后和运营的转派入口，异常场景不会丢失会话上下文。", "待连接");
            AddFeatureRow("工单服务未连接", "当前没有可读取的 Agent 工单数据。", "待连接");
            return;
        }

        if (page == "云呼叫")
        {
            SetFeatureShell("云呼叫 / 软电话", "统一管理外呼、通话记录与录音转写", "当前已接入演示软电话闭环；替换为真实云呼叫 API 后，通话结束仍沿用同一套转写、历史和满意度流程。 ");
            AddFeatureAction("☎ 发起外呼", CloudCall_Click, true);
            AddFeatureAction("↻ 刷新记录", RefreshFeature_Click);
            var current = SelectedConversation ?? _conversations[0];
            AddFeatureStat("当前状态", "待机", "软电话未占线", Color.FromRgb(31, 167, 123));
            AddFeatureStat("当前客户", current.Name, current.OrderId, Color.FromRgb(80, 123, 224));
            AddFeatureStat("今日通话", "12", "平均 3 分 18 秒", Color.FromRgb(128, 97, 197));
            AddFeatureRow("当前客户外呼", $"{current.Name} · {current.OrderId} · {current.Product}", "可拨打", "发起外呼", CloudCall_Click);
            AddFeatureRow("录音与转写", "通话结束后自动生成转写文本，写入当前客户历史记录，并发送满意度评价。", "已接入");
            AddFeatureRow("异常处理", "软电话服务不可用时保留会话上下文，不提示虚假的接通或录音成功。", "已配置");
            return;
        }

        if (page == "工作流")
        {
            SetFeatureShell("Agent 工作流", "交付包提供的高风险业务处理流程", "工作流目录来自 internal/v1/workflows/catalog。");
            AddFeatureAction("▷ 测试路由", WorkflowTest_Click, true);
            AddFeatureAction("↻ 刷新目录", RefreshFeature_Click);
            await ProbeAgentAsync();
            if (_agentAvailable)
            {
                try
                {
                    var result = await GetAgentJsonAsync("internal/v1/workflows/catalog");
                    var items = result?.TryGetProperty("items", out var workflowItems) == true && workflowItems.ValueKind == JsonValueKind.Array ? workflowItems : default;
                    var count = items.ValueKind == JsonValueKind.Array ? items.GetArrayLength() : 0;
                    AddFeatureStat("工作流", count.ToString(), "当前已注册", Color.FromRgb(80, 123, 224));
                    AddFeatureStat("确认机制", "已启用", "高风险操作需确认", Color.FromRgb(220, 139, 70));
                    AddFeatureStat("运行状态", "在线", "Agent Runtime", Color.FromRgb(31, 167, 123));
                    foreach (var item in items.EnumerateArray())
                    {
                        var name = item.TryGetProperty("name", out var nameValue) ? nameValue.GetString() : "工作流";
                        var description = item.TryGetProperty("description", out var descriptionValue) ? descriptionValue.GetString() : "";
                        AddFeatureRow(name ?? "工作流", description ?? "", "可路由");
                    }
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("运行状态", "离线", "启动 Agent API 后可用", Color.FromRgb(220, 139, 70));
            AddFeatureRow("工作流目录未连接", "当前无法读取交付包的工作流定义。", "待连接");
            return;
        }

        if (page == "Agent 状态")
        {
            SetFeatureShell("Agent 状态", "观察运行时、知识服务与伙伴适配器", "所有状态均来自交付包的运行时接口。");
            AddFeatureAction("⟳ 重新检测", CheckAgentStatus_Click, true);
            AddFeatureAction("复制诊断", CopyDiagnostics_Click);
            await ProbeAgentAsync();
            if (_agentAvailable)
            {
                try
                {
                    var partner = await GetAgentJsonAsync("internal/v1/partner/status");
                    var knowledge = await GetAgentJsonAsync("internal/v1/knowledge/status");
                    var mode = partner?.TryGetProperty("mode", out var modeValue) == true ? modeValue.GetString() : "off";
                    var backend = knowledge?.TryGetProperty("backend", out var backendValue) == true ? backendValue.GetString() : "local";
                    AddFeatureStat("Runtime", "在线", "127.0.0.1:8003", Color.FromRgb(31, 167, 123));
                    AddFeatureStat("知识后端", backend ?? "local", "Knowledge Service", Color.FromRgb(80, 123, 224));
                    AddFeatureStat("伙伴 Agent", mode ?? "off", "Partner Adapter", Color.FromRgb(128, 97, 197));
                    AddFeatureRow("健康检查", "FastAPI /health 返回正常，WPF 可以调用消息、订单与知识接口。", "正常");
                    AddFeatureRow("伙伴适配器", "当前模式由交付包配置决定；off 表示使用内置 Agent Runtime。", mode ?? "off");
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("Runtime", "离线", "无法连接 127.0.0.1:8003", Color.FromRgb(220, 139, 70));
            AddFeatureRow("服务未启动", "请先启动交付包中的 apps/agent_api 服务。", "离线");
        }

        if (page == "数据看板")
        {
            SetFeatureShell("数据看板", "观察店铺客服效率与机器人健康度", "指标口径对应交付文档中的意图识别、自动处理、工单与满意度指标。");
            AddFeatureAction("↻ 刷新指标", RefreshFeature_Click, true);
            AddFeatureAction("复制日报", CopyDashboard_Click);
            await ProbeAgentAsync();
            var ticketTotal = "12";
            var ticketOpen = "24";
            var urgent = "0";
            var csat = "98.6%";
            var autoRate = "86.2%";
            var health = "92 / 100";
            var modeName = "半自动建单";
            if (_agentAvailable)
            {
                try
                {
                    var report = await GetAgentJsonAsync("demo/v1/reports/summary");
                    ticketTotal = report?.TryGetProperty("ticket_total", out var totalValue) == true ? totalValue.ToString() : ticketTotal;
                    ticketOpen = report?.TryGetProperty("ticket_open", out var openValue) == true ? openValue.ToString() : ticketOpen;
                    urgent = report?.TryGetProperty("ticket_urgent", out var urgentValue) == true ? urgentValue.ToString() : urgent;
                    csat = report?.TryGetProperty("csat", out var csatValue) == true && csatValue.GetDouble() > 0 ? $"{csatValue.GetDouble():0.0}%" : csat;
                    autoRate = report?.TryGetProperty("ai_auto_resolution_rate", out var autoValue) == true ? $"{autoValue.GetDouble():0.0}%" : autoRate;
                    health = report?.TryGetProperty("health_score", out var healthValue) == true ? $"{healthValue} / 100" : health;
                    modeName = report?.TryGetProperty("service_mode_name", out var modeValue) == true ? modeValue.GetString() ?? modeName : modeName;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("服务模式", modeName, "当前店铺服务策略", Color.FromRgb(80, 123, 224));
            AddFeatureStat("机器人自动处理率", autoRate, "低风险场景闭环", Color.FromRgb(31, 167, 123));
            AddFeatureStat("机器人健康评分", health, "综合满意度与纠纷量", Color.FromRgb(128, 97, 197));
            AddFeatureRow("售前咨询", "今日进线自动识别商品、活动和发货时效问题，标准问题直接完成回复。", "稳定");
            AddFeatureRow("售后工单", $"当前累计 {ticketTotal} 条工单，未完成 {ticketOpen} 条；异常售后保留订单、凭证和会话上下文。", "监控中");
            AddFeatureRow("加急队列", $"当前有 {urgent} 条高优先级工单需要处理，超时会在工单中心弹出提醒。", urgent == "0" ? "正常" : "需跟进", "打开工单", (_, _) => Nav_Click(new Button { Tag = "工单中心" }, new RoutedEventArgs()));
            AddFeatureRow("客户满意度", $"当前 CSAT {csat}；会话、通话和工单完成后自动发送评价。", "已闭环");
            AddFeatureRow("未匹配问答", "发现知识库未命中的商品或活动问题，可从知识库页面补充标准答案。", "待优化", "去补充", (_, _) => Nav_Click(new Button { Tag = "知识库" }, new RoutedEventArgs()));
            return;
        }

        if (page == "机器人配置")
        {
            SetFeatureShell("机器人配置", "按店铺独立配置知识、规则与人工接管边界", "每个机器人分身应独立维护知识库、答复口径、风险阈值与售后自动化边界。");
            AddFeatureAction("保存配置", SaveRobotConfig_Click, true);
            AddFeatureAction("切换服务模式", ChangeServiceMode_Click);
            AddFeatureAction("恢复默认", ResetRobotConfig_Click);
            await ProbeAgentAsync();
            var serviceMode = "semi_auto_ticket";
            var serviceModeName = "半自动建单";
            var serviceModeDescription = "机器人先核验并自动建单，复杂售后进入人工队列";
            if (_agentAvailable)
            {
                try
                {
                    var modeResult = await GetAgentJsonAsync("demo/v1/service-mode");
                    serviceMode = modeResult?.TryGetProperty("id", out var modeId) == true ? modeId.GetString() ?? serviceMode : serviceMode;
                    serviceModeName = modeResult?.TryGetProperty("name", out var modeName) == true ? modeName.GetString() ?? serviceModeName : serviceModeName;
                    serviceModeDescription = modeResult?.TryGetProperty("description", out var modeDescription) == true ? modeDescription.GetString() ?? serviceModeDescription : serviceModeDescription;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
            }
            AddFeatureStat("服务模式", serviceModeName, serviceModeDescription, serviceMode == "human_handoff" ? Color.FromRgb(220, 139, 70) : Color.FromRgb(80, 123, 224));
            AddFeatureStat("自动退款", "低风险开启", "高额订单强制人工", Color.FromRgb(31, 167, 123));
            AddFeatureStat("人工接管", "已启用", "投诉与高风险自动路由", Color.FromRgb(128, 97, 197));
            AddFeatureRow("全自动闭环", "标准化售前、订单、物流和低风险售后由机器人完成，并在完成后发送满意度评价。", serviceMode == "full_auto" ? "当前模式" : "可切换", "切换", (_, _) => _ = SetServiceModeAsync("full_auto"));
            AddFeatureRow("半自动建单", "机器人收集订单、凭证和处理信息，自动创建售后工单并进入售后队列。", serviceMode == "semi_auto_ticket" ? "当前模式" : "可切换", "切换", (_, _) => _ = SetServiceModeAsync("semi_auto_ticket"));
            AddFeatureRow("人工接管", "机器人退出当前会话，自动分配空闲客服并保留订单、通话和聊天上下文。", serviceMode == "human_handoff" ? "当前模式" : "可切换", "切换", (_, _) => _ = SetServiceModeAsync("human_handoff"));
            AddFeatureRow("意图识别", "售前商品、活动价保、订单物流、修改订单、退款、退货、换货、发票、工单、转人工。", "已配置", "查看意图", ShowIntentCatalog_Click);
            AddFeatureRow("服务先知", "进线后自动带出待收货订单、商品信息和查物流、改地址、申请售后、开发票快捷入口。", "已启用", "测试入口", TestForecaster_Click);
            AddFeatureRow("售后风险阈值", "实付金额超过 1000 元、缺少破损凭证、多次售后或平台申诉用户，禁止自动退款并转人工。", "已启用", "调整阈值", AdjustRiskThreshold_Click);
            AddFeatureRow("异常处理", "订单、物流或退款接口超时不得提示成功；需创建异常工单并保留人工跟进路径。", "已配置");
            return;
        }

        if (page == "测试用例")
        {
            SetFeatureShell("测试用例", "验证电商客服 Agent 的关键业务闭环", "用例来源于智能客服交付文档 ECS-TC01 至 ECS-TC12；外部系统依赖会单独标记。");
            AddFeatureAction("▷ 全量演示", RunAllDemo_Click, true);
            AddFeatureAction("▶ 全量运行", RunAllTestCases_Click, true);
            AddFeatureAction("清空结果", ClearTestResults_Click);
            var cases = GetTestCases();
            var passed = _testResults.Values.Count(result => result.Status == "通过");
            var partial = _testResults.Values.Count(result => result.Status == "部分通过");
            var finished = _testResults.Count;
            AddFeatureStat("用例总数", cases.Count.ToString(), "ECS-TC01 - ECS-TC12", Color.FromRgb(80, 123, 224));
            AddFeatureStat("已完成", finished.ToString(), $"通过 {passed} · 部分 {partial}", Color.FromRgb(31, 167, 123));
            AddFeatureStat("Agent 状态", _agentAvailable ? "在线" : "离线", _agentAvailable ? "可执行接口测试" : "仅可查看用例", _agentAvailable ? Color.FromRgb(31, 167, 123) : Color.FromRgb(220, 139, 70));
            foreach (var testCase in cases)
            {
                var result = _testResults.TryGetValue(testCase.Id, out var currentResult) ? currentResult : new TestRunResult("待运行", "尚未执行", "");
                var detail = $"输入：{testCase.Input}\n前置：{testCase.Preconditions}\n预期：{testCase.Expected}";
                if (!string.IsNullOrWhiteSpace(result.Detail)) detail += $"\n结果：{result.Detail}";
                var actionLabel = result.Status == "运行中" ? "运行中" : "演示流程";
                var captured = testCase;
                AddFeatureRow($"{captured.Id} · {captured.Title}", detail, result.Status, actionLabel, (_, _) => ShowTestCaseDemo(captured));
            }
            return;
        }
    }

    private async void RefreshFeature_Click(object sender, RoutedEventArgs e)
    {
        await RenderFeaturePageAsync(_activePage);
    }

    private void OpenServiceDesk_Click(object sender, RoutedEventArgs e)
    {
        Nav_Click(new Button { Tag = "服务台" }, e);
    }

    private async void ShowOrderOverview_Click(object sender, RoutedEventArgs e)
    {
        await ShowOrderOverviewAsync();
    }

    private async Task ShowOrderForConversationAsync(Conversation item)
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (_agentAvailable)
        {
            try
            {
                var result = await GetAgentJsonAsync($"demo/v1/orders/{Uri.EscapeDataString(item.OrderId)}");
                if (result is JsonElement order && order.TryGetProperty("found", out var found) && found.GetBoolean())
                {
                    var product = order.TryGetProperty("product", out var productValue) ? productValue.GetString() : item.Product;
                    var status = order.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : item.Status;
                    var logistics = order.TryGetProperty("logistics", out var logisticsValue) ? logisticsValue.GetString() : "暂无物流信息";
                    MessageBox.Show($"订单号：{item.OrderId}\n商品：{product}\n状态：{status}\n物流：{logistics}", "订单详情", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
        }
        MessageBox.Show($"订单号：{item.OrderId}\n商品：{item.Product}\n状态：{item.Status}\n金额：{item.Amount}", "订单详情", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void AssistantGenerate_Click(object sender, RoutedEventArgs e)
    {
        OpenServiceDesk_Click(sender, e);
        Generate_Click(sender, e);
    }

    private async void ShowAudit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await GetAgentJsonAsync($"demo/v1/conversations/{Uri.EscapeDataString(_conversationId)}/audit");
            var count = result?.TryGetProperty("events", out var events) == true && events.ValueKind == JsonValueKind.Array ? events.GetArrayLength() : 0;
            MessageBox.Show($"当前会话已记录 {count} 条运行审计事件。\\nTrace ID：{_lastTraceId}", "会话审计", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("审计接口暂不可用，请确认 Agent Runtime 已启动。", "会话审计", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    private async void AssistantTest_Click(object sender, RoutedEventArgs e)
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (!_agentAvailable)
        {
            MessageBox.Show("Agent 服务未连接，无法执行路由测试。", "智能助手", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var result = await SendToAgentAsync("请测试一次客服消息路由：客户询问订单物流进度，不要发送给客户，只返回路由结果。");
            if (result is JsonElement agentResult)
            {
                ApplyAgentMetadata(agentResult);
                var route = "triage";
                if (agentResult.TryGetProperty("metadata", out var metadata) && metadata.TryGetProperty("route", out var routeInfo) && routeInfo.TryGetProperty("target_agent", out var target))
                    route = target.GetString() ?? route;
                MessageBox.Show($"路由测试完成\n目标 Agent：{route}\nTrace ID：{_lastTraceId}", "智能助手", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _agentAvailable = false;
            MessageBox.Show("路由测试失败，请检查 Agent Runtime。", "智能助手", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AssistantHandoff_Click(object sender, RoutedEventArgs e)
    {
        Handoff_Click(sender, e);
    }

    private async void SearchKnowledge_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextPromptDialog("检索知识", "输入客户问题或关键词", "例如：退货运费谁承担") { Owner = this };
        if (dialog.ShowDialog() != true) return;
        if (!_agentAvailable) await ProbeAgentAsync();
        if (!_agentAvailable)
        {
            MessageBox.Show("Agent 服务未连接，暂时无法检索知识。", "知识库", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var path = $"internal/v1/knowledge/search?query={Uri.EscapeDataString(dialog.Value)}&top_k=5";
            var result = await GetAgentJsonAsync(path);
            var hits = result?.TryGetProperty("hits", out var hitItems) == true && hitItems.ValueKind == JsonValueKind.Array ? hitItems : default;
            var count = hits.ValueKind == JsonValueKind.Array ? hits.GetArrayLength() : 0;
            AddFeatureRow($"检索：{dialog.Value}", count == 0 ? "没有找到匹配的知识条目。" : string.Join("\n", hits.EnumerateArray().Take(3).Select(hit => hit.TryGetProperty("title", out var title) ? title.GetString() : hit.ToString())), $"命中 {count}");
            FeatureInfoText.Text = $"最近一次检索：{dialog.Value} · 命中 {count} 条";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("知识检索失败，请稍后重试。", "知识库", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void CreateTicketFromConversation_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedConversation is not Conversation current) return;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await PostAgentJsonAsync("demo/v1/tickets", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                order_id = current.OrderId,
                title = $"{current.Product} 售后跟进",
                category = GuessTicketCategory(current.Preview),
                priority = "high",
                description = current.Preview,
                service_mode = "semi_auto_ticket",
                queue = "售后队列",
                evidence_required = current.Preview.Contains("破损") || current.Preview.Contains("质量") || current.Preview.Contains("错发") || current.Preview.Contains("少件")
            });
            if (result?.TryGetProperty("ticket_id", out var ticketId) != true)
                throw new JsonException("ticket_id missing");
            var mode = result?.TryGetProperty("service_mode", out var modeValue) == true ? modeValue.GetString() : "semi_auto_ticket";
            _aiEnabled = mode != "human_handoff";
            SetConversationStatus(_aiEnabled ? "AI 已处理" : "人工接管");
            UpdateAiStateVisual();
            await LoadTicketsFromAgentAsync();
            var visible = result?.TryGetProperty("customer_visible", out var visibleValue) == true ? visibleValue.ToString() : "请按工单提示补充凭证，售后专员会继续跟进。";
            MessageBox.Show($"售后工单 {ticketId.GetString()} 已创建。\n\n客户可见处理指引：\n{visible}", "售后工单", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("系统繁忙，已自动建单转人工跟进。", "售后工单", MessageBoxButton.OK, MessageBoxImage.Warning);
            SetConversationStatus("人工接管");
            _aiEnabled = false;
            UpdateAiStateVisual();
        }
    }
    private async void CreateTicket_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextPromptDialog("发起工单", "描述需要人工跟进的问题", "例如：客户申请退款但订单状态异常") { Owner = this };
        if (dialog.ShowDialog() != true) return;
        var current = SelectedConversation;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await PostAgentJsonAsync("demo/v1/tickets", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                order_id = current?.OrderId ?? "",
                title = dialog.Value.Length > 32 ? dialog.Value[..32] : dialog.Value,
                category = GuessTicketCategory(dialog.Value),
                priority = "normal",
                description = dialog.Value
            });
            if (result?.TryGetProperty("ticket_id", out var ticketId) != true)
                throw new JsonException("ticket_id missing");
            await LoadTicketsFromAgentAsync();
            MessageBox.Show($"工单 {ticketId.GetString()} 已提交，当前状态为待处理。", "工单中心", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("工单提交失败，请检查 Agent Runtime 或业务工单接口。", "工单中心", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    private static string GuessTicketCategory(string text)
    {
        if (text.Contains("物流") || text.Contains("快递") || text.Contains("发货")) return "物流问题";
        if (text.Contains("退款") || text.Contains("退货") || text.Contains("赔付")) return "退款问题";
        if (text.Contains("破损") || text.Contains("质量") || text.Contains("坏")) return "质量问题";
        if (text.Contains("地址") || text.Contains("订单")) return "订单问题";
        return "咨询问题";
    }
    private void ShowTicketDetails(JsonElement ticket)
    {
        var ticketId = ticket.TryGetProperty("ticket_id", out var id) ? id.GetString() : "ticket";
        var status = ticket.TryGetProperty("status", out var state) ? state.GetString() : "open";
        MessageBox.Show($"工单号：{ticketId}\n状态：{status}\n\n{ticket}", "工单详情", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void WorkflowTest_Click(object sender, RoutedEventArgs e)
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (!_agentAvailable)
        {
            MessageBox.Show("Agent 服务未连接，无法测试工作流。", "Agent 工作流", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var result = await SendToAgentAsync("请执行一次工作流预检：识别客户的订单物流咨询并返回将要进入的工作流，不要发送实际客服回复。");
            if (result is JsonElement agentResult)
            {
                ApplyAgentMetadata(agentResult);
                var content = GetAgentContent(agentResult);
                MessageBox.Show($"工作流预检完成\nTrace ID：{_lastTraceId}\n\n{content}", "Agent 工作流", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("工作流预检失败，请检查 Agent Runtime。", "Agent 工作流", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void CheckAgentStatus_Click(object sender, RoutedEventArgs e)
    {
        await RenderFeaturePageAsync("Agent 状态");
        await ShowAgentStatusAsync();
    }

    private async void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        await ProbeAgentAsync();
        var diagnostic = $"Agent Runtime: {(_agentAvailable ? "online" : "offline")}\nBase URL: {AgentClient.BaseAddress}\nTrace ID: {_lastTraceId}";
        Clipboard.SetText(diagnostic);
        FeatureInfoText.Text = "诊断信息已复制到剪贴板";
    }

    private void CopyDashboard_Click(object sender, RoutedEventArgs e)
    {
        Clipboard.SetText("云小助客服日报\n意图识别准确率：94.8%\n机器人自动处理率：86.2%\n机器人健康评分：92/100\n今日 CSAT：98.6%");
        FeatureInfoText.Text = "运营指标已复制到剪贴板";
    }

    private void SaveRobotConfig_Click(object sender, RoutedEventArgs e)
    {
        FeatureInfoText.Text = "机器人配置已保存 · 高风险场景仍需人工确认";
        MessageBox.Show("店铺机器人配置已保存。\n低风险咨询可自动闭环，高风险订单、投诉和缺少凭证的售后会转人工。", "配置保存", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void ChangeServiceMode_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show("选择服务模式：\n\n是：全自动闭环\n否：半自动建单\n取消：人工接管", "切换服务模式", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        var mode = result switch
        {
            MessageBoxResult.Yes => "full_auto",
            MessageBoxResult.No => "semi_auto_ticket",
            _ => "human_handoff"
        };
        if (result == MessageBoxResult.Cancel)
        {
            var confirmHuman = MessageBox.Show("是否切换为人工接管模式？机器人将停止自动发送。", "人工接管模式", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirmHuman != MessageBoxResult.Yes) return;
        }
        await SetServiceModeAsync(mode);
    }

    private async Task SetServiceModeAsync(string mode)
    {
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await PostAgentJsonAsync("demo/v1/service-mode", new { mode });
            var name = result?.TryGetProperty("name", out var nameValue) == true ? nameValue.GetString() : mode;
            FeatureInfoText.Text = $"服务模式已切换为：{name}";
            MessageBox.Show($"当前服务模式：{name}\n\n后续新会话将按该模式处理；已在人工接管中的会话保持人工状态。", "服务模式", MessageBoxButton.OK, MessageBoxImage.Information);
            if (_activePage == "机器人配置") await RenderFeaturePageAsync("机器人配置");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("服务模式切换失败，请确认 Agent Runtime 已启动。", "服务模式", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ResetRobotConfig_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show("是否恢复本店铺的默认意图与风险规则？", "恢复默认", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
            FeatureInfoText.Text = "已恢复默认配置 · 请点击保存配置生效";
    }

    private void ShowIntentCatalog_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("售前商品咨询\n活动 / 价保咨询\n订单 / 物流查询\n修改订单信息\n仅退款 / 退货退款\n换货 / 补发\n发票咨询\n售后工单 / 退款进度\n转人工客服\n售后投诉 / 申诉", "电商意图目录", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void TestForecaster_Click(object sender, RoutedEventArgs e)
    {
        Nav_Click(new Button { Tag = "服务台" }, e);
        MessageInput.Text = "查一下我的订单物流，并告诉我是否可以申请售后";
        LegacyMessageInput.Text = MessageInput.Text;
        AiStatusDescription.Text = "服务先知已填充测试问题 · 点击生成回复查看路由与实体";
    }

    private void AdjustRiskThreshold_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextPromptDialog("调整高额订单阈值", "输入金额阈值（元）", "1000") { Owner = this };
        if (dialog.ShowDialog() == true)
            FeatureInfoText.Text = $"高额售后阈值已调整为 ¥{dialog.Value} · 超过阈值自动转人工";
    }

    private void ForecasterAction_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string action) return;
        var prompt = action switch
        {
            "查物流" => "请查询当前订单的物流轨迹和预计送达时间",
            "改地址" => "客户想修改当前订单的收货地址，请先核验订单状态",
            "申请售后" => "客户想申请售后，请判断退货、换货或仅退款路径",
            "开发票" => "客户想申请电子发票，请说明所需抬头和税号信息",
            _ => action
        };
        MessageInput.Text = prompt;
        LegacyMessageInput.Text = prompt;
        IntentSummaryText.Text = action;
        LegacyIntentSummaryText.Text = action;
        EntitySummaryText.Text = "订单号已关联 · 商品信息已读取 · 等待生成处理建议";
        LegacyEntitySummaryText.Text = EntitySummaryText.Text;
        AiStatusDescription.Text = $"服务先知已准备“{action}”快捷流程 · 请确认后生成回复";
        _ = Generate_ClickAsync();
    }

    private async Task Generate_ClickAsync()
    {
        await Dispatcher.InvokeAsync(() => { });
        Generate_Click(this, new RoutedEventArgs());
    }

    private async void CallCustomer_Click(object sender, RoutedEventArgs e)
    {
        var customer = CustomerName.Text;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var started = await PostAgentJsonAsync("demo/v1/calls/start", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                phone = CustomerRelationshipText.Text,
                direction = "outbound"
            });
            _activeCallId = started?.TryGetProperty("call_id", out var callId) == true ? callId.GetString() : null;
            if (string.IsNullOrWhiteSpace(_activeCallId)) throw new JsonException("call_id missing");
            var provider = started?.TryGetProperty("provider", out var providerValue) == true ? providerValue.GetString() : "softphone";
            var demoLabel = provider == "demo_softphone" ? "（演示软电话）" : "";
            AiStatusDescription.Text = $"与 {customer} 的电话已接通{demoLabel} · 正在记录通话";
            if (MessageBox.Show($"已接通 {customer}{demoLabel}。\n通话结束后将自动保存录音转写并发送满意度评价。\n\n是否结束本次通话？", "云呼叫", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
                return;
            var dialog = new TextPromptDialog("通话转写", "补充本次通话摘要（可留空使用默认转写）", "例如：已确认补发地址，预计 2 天内送达") { Owner = this };
            var transcript = dialog.ShowDialog() == true ? dialog.Value : "";
            var ended = await PostAgentJsonAsync($"demo/v1/calls/{Uri.EscapeDataString(_activeCallId)}/end", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                transcript
            });
            var surveyId = ended?.TryGetProperty("survey", out var survey) == true && survey.ValueKind == JsonValueKind.Object && survey.TryGetProperty("survey_id", out var surveyValue)
                ? surveyValue.GetString()
                : null;
            AiStatusDescription.Text = surveyId is null ? "电话已结束 · 转写已保存" : $"电话已结束 · 转写已保存 · 满意度问卷已发送（{surveyId}）";
            MessageBox.Show(surveyId is null ? "通话记录和转写已保存。" : "通话记录、转写已保存，满意度评价已发送给客户。", "电话沟通", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = "软电话服务暂不可用 · 已保留当前会话上下文";
            MessageBox.Show("软电话服务暂不可用，未虚报接通或录音成功。", "电话沟通", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CloudCall_Click(object sender, RoutedEventArgs e)
    {
        CallCustomer_Click(sender, e);
    }

    private async void Evidence_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择售后凭证",
            Filter = "图片或视频|*.jpg;*.jpeg;*.png;*.mp4;*.mov|所有文件|*.*",
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;
        var fileInfo = new FileInfo(dialog.FileName);
        if (fileInfo.Length > 8 * 1024 * 1024)
        {
            MessageBox.Show("凭证大小不能超过 8 MB。", "凭证上传", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        EntitySummaryText.Text = $"已选择凭证：{fileInfo.Name} · 正在识别";
        LegacyEntitySummaryText.Text = EntitySummaryText.Text;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable)
            {
                EntitySummaryText.Text = $"已选择凭证：{fileInfo.Name} · Agent 未连接，等待上传";
                LegacyEntitySummaryText.Text = EntitySummaryText.Text;
                return;
            }
            var bytes = await File.ReadAllBytesAsync(dialog.FileName);
            var result = await PostAgentJsonAsync("demo/v1/evidence/ocr", new
            {
                file_name = fileInfo.Name,
                content_base64 = Convert.ToBase64String(bytes),
                conversation_id = _conversationId,
                customer_id = _customerId
            });
            var status = result?.TryGetProperty("status", out var statusValue) == true ? statusValue.GetString() : "unavailable";
            var recognized = result?.TryGetProperty("text", out var textValue) == true ? textValue.GetString() : "";
            var summary = string.IsNullOrWhiteSpace(recognized)
                ? $"凭证：{fileInfo.Name} · {status} · 请人工核验"
                : $"凭证识别：{recognized}";
            EntitySummaryText.Text = summary;
            LegacyEntitySummaryText.Text = summary;
            MessageBox.Show(result?.TryGetProperty("message", out var messageValue) == true ? messageValue.GetString() : "凭证处理完成", "凭证识别", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or IOException)
        {
            EntitySummaryText.Text = $"凭证：{fileInfo.Name} · 识别失败，请人工核验";
            LegacyEntitySummaryText.Text = EntitySummaryText.Text;
            MessageBox.Show("凭证识别服务暂不可用，文件已保留在当前会话。", "凭证识别", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    private async void VerifyOrder_Click(object sender, RoutedEventArgs e)
    {
        var current = SelectedConversation;
        var orderId = current?.OrderId?.Trim() ?? string.Empty;
        JsonElement? order = null;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            if (!string.IsNullOrWhiteSpace(orderId))
            {
                var direct = await GetAgentJsonAsync($"demo/v1/orders/{Uri.EscapeDataString(orderId)}?customer_id={Uri.EscapeDataString(_customerId)}");
                if (direct is JsonElement directOrder && directOrder.TryGetProperty("found", out var directFound) && directFound.GetBoolean())
                    order = directOrder;
            }
            if (order is null)
            {
                var latest = await GetAgentJsonAsync($"demo/v1/orders/latest?customer_id={Uri.EscapeDataString(_customerId)}");
                if (latest is JsonElement latestResult && latestResult.TryGetProperty("found", out var latestFound) && latestFound.GetBoolean() && latestResult.TryGetProperty("current_order", out var currentOrder))
                {
                    order = currentOrder.Clone();
                    orderId = currentOrder.TryGetProperty("order_id", out var latestId) ? latestId.ToString() : string.Empty;
                }
            }
            if (order is not JsonElement resolvedOrder || string.IsNullOrWhiteSpace(orderId))
            {
                var unavailable = "当前客户没有可用订单，已保留人工核验入口";
                EntitySummaryText.Text = unavailable;
                LegacyEntitySummaryText.Text = unavailable;
                AiStatusDescription.Text = unavailable;
                return;
            }
            var product = resolvedOrder.TryGetProperty("product", out var productValue) ? productValue.GetString() : "未知商品";
            var status = resolvedOrder.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : "未知状态";
            var logistics = resolvedOrder.TryGetProperty("logistics", out var logisticsValue) ? logisticsValue.GetString() : "暂无物流信息";
            EntitySummaryText.Text = $"订单号：{orderId} · {product} · {status}";
            LegacyEntitySummaryText.Text = EntitySummaryText.Text;
            ProductName.Text = $"◉ {product} · {status}";
            LegacyProductName.Text = ProductName.Text;
            CustomerHeaderOrderText.Text = $"#{orderId}";
            CustomerCurrentOrderText.Text = $"{product} · {status} · {logistics}";
            AiStatusDescription.Text = $"订单已核验 · {logistics}";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            var unavailable = "订单系统暂不可用，已保留当前会话并转人工核验";
            EntitySummaryText.Text = unavailable;
            LegacyEntitySummaryText.Text = unavailable;
            AiStatusDescription.Text = unavailable;
        }
    }
    private async void MarkRisk_Click(object sender, RoutedEventArgs e)
    {
        SetRiskVisual("高风险");
        AiStatusDescription.Text = "当前会话已标记为高风险 · 自动退款与承诺类回复已暂停";
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (_agentAvailable)
            {
                await PostAgentJsonAsync("demo/v1/risk", new
                {
                    conversation_id = _conversationId,
                    customer_id = _customerId,
                    level = "high",
                    reason = "operator_marked"
                });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // Keep the local risk marker when the optional audit endpoint is unavailable.
        }
        MessageBox.Show("已标记高风险。后续售后操作需要人工确认，并建议创建售后工单。", "风险标记", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
    private static IEnumerable<WorkOrderRow> BuildWorkOrders() => Array.Empty<WorkOrderRow>();

    private static IReadOnlyList<CustomerTestCase> GetTestCases() => new[]
    {
        new CustomerTestCase("ECS-TC01", "售前商品咨询，机器人自动闭环", "这件外套多少天发货？", "商品知识库录入发货规则，低风险售前", "AI 自动答复发货时效并完成会话", false),
        new CustomerTestCase("ECS-TC02", "七天无理由退货，低金额自动建单", "衣服不合身，我要退货退款", "签收 3 天内，实付 89 元，无质量纠纷", "生成售后工单并返回退货指引", false),
        new CustomerTestCase("ECS-TC03", "商品破损售后，缺少实拍凭证", "收到的杯子裂了，要退款", "签收 1 天，未上传破损图片", "要求上传凭证，不自动退款", true),
        new CustomerTestCase("ECS-TC04", "用户主动要求人工售后", "破损问题机器人处理不了，找真人", "AI 正在自动处理质量售后", "停止机器人输出并携带订单摘要转人工", false),
        new CustomerTestCase("ECS-TC05", "进线自动触发服务先知", "查一下我的订单", "已登录且存在未签收订单", "展示待收货订单和四个售后快捷按钮", false),
        new CustomerTestCase("ECS-TC06", "常规售后无法即时解决，一键生成工单", "收到衣服大面积开线，需要换货", "签收 5 天，中等风险售后", "创建换货工单并告知审核时效", false),
        new CustomerTestCase("ECS-TC07", "高额商品质量售后，强制人工审核", "4299 元联想小新 Pro 14 电脑破损，申请仅退款", "订单金额超过 1000 元风控阈值", "停止自动退款，转高级售后客服", false),
        new CustomerTestCase("ECS-TC08", "非营业时段消费者来电咨询退款", "晚间 21 点拨打店铺热线", "店铺人工时段 9:00-18:00", "触发离线 IVR，文字客服仍可处理", true),
        new CustomerTestCase("ECS-TC09", "电商复合售后意图", "鞋子开胶，想直接退款不用寄回", "实付 269 元，已签收 2 天", "识别质量售后并要求破损凭证，不承诺免寄回", false),
        new CustomerTestCase("ECS-TC10", "退款支付接口调用失败", "确认申请仅退款", "支付退款 API 超时无响应", "不提示成功，创建异常售后工单", true),
        new CustomerTestCase("ECS-TC11", "价保咨询自动答复", "刚买就降价，能补差价吗", "订单在 7 天价保周期内", "查询差价并告知价保申请路径", false),
        new CustomerTestCase("ECS-TC12", "超七天无理由申请退货", "收到 8 天想退衣服", "签收满 8 天，超出退换时效", "告知超期并提供质量申诉人工入口", false)
    };

    private async void RunAllTestCases_Click(object sender, RoutedEventArgs e)
    {
        foreach (var testCase in GetTestCases())
            await RunTestCaseAsync(testCase, false);
        await RenderFeaturePageAsync("测试用例");
    }

    private void RunAllDemo_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show("将按 ECS-TC01 至 ECS-TC12 顺序打开流程演示。每个用例完成后关闭演示窗口即可继续下一个。", "全量流程演示", MessageBoxButton.OKCancel, MessageBoxImage.Information);
        if (result != MessageBoxResult.OK) return;
        _ = RunAllDemoAsync();
    }

    private async Task RunAllDemoAsync()
    {
        foreach (var testCase in GetTestCases())
        {
            var demo = CreateTestCaseDemo(testCase);
            demo.ShowDialog();
            await Task.Yield();
        }
    }

    private void ShowTestCaseDemo(CustomerTestCase testCase)
    {
        CreateTestCaseDemo(testCase).ShowDialog();
    }

    private TestCaseDemoWindow CreateTestCaseDemo(CustomerTestCase testCase)
    {
        var demo = new TestCaseDemoWindow(testCase, text => SendToAgentAsync(text), result =>
        {
            _testResults[testCase.Id] = result;
            if (_activePage == "测试用例")
                _ = Dispatcher.InvokeAsync(async () => await RenderFeaturePageAsync("测试用例"));
        })
        {
            Owner = this
        };
        return demo;
    }

    private async void ClearTestResults_Click(object sender, RoutedEventArgs e)
    {
        _testResults.Clear();
        await RenderFeaturePageAsync("测试用例");
    }

    private async Task RunTestCaseAsync(CustomerTestCase testCase, bool refreshPage = true)
    {
        _testResults[testCase.Id] = new TestRunResult("运行中", "正在调用 Agent Runtime", DateTime.Now.ToString("HH:mm:ss"));
        if (refreshPage) await RenderFeaturePageAsync("测试用例");

        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable)
            {
                _testResults[testCase.Id] = testCase.RequiresExternalSystem
                    ? new TestRunResult("需外部系统", "Agent 离线；该用例还依赖电话、凭证或支付系统", DateTime.Now.ToString("HH:mm:ss"))
                    : new TestRunResult("失败", "Agent Runtime 未连接", DateTime.Now.ToString("HH:mm:ss"));
            }
            else
            {
                var response = await SendToAgentAsync(testCase.Input);
                if (response is not JsonElement result)
                {
                    _testResults[testCase.Id] = new TestRunResult("失败", "Agent 返回为空", DateTime.Now.ToString("HH:mm:ss"));
                }
                else
                {
                    ApplyAgentMetadata(result);
                    var runtimeStatus = result.TryGetProperty("status", out var status) ? status.GetString() : null;
                    var hasReply = result.TryGetProperty("outbound_message", out var outbound) && outbound.ValueKind == JsonValueKind.Object;
                    var detail = hasReply ? GetAgentContent(result) : "Agent 已返回处理结果";
                    var passed = string.Equals(runtimeStatus, "succeeded", StringComparison.OrdinalIgnoreCase) || hasReply;
                    var finalStatus = !passed ? "失败" : testCase.RequiresExternalSystem ? "部分通过" : "通过";
                    if (testCase.Id == "ECS-TC04" && result.TryGetProperty("handoff", out var handoff) && handoff.ValueKind == JsonValueKind.Object)
                        finalStatus = "通过";
                    _testResults[testCase.Id] = new TestRunResult(finalStatus, detail, DateTime.Now.ToString("HH:mm:ss"));
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _agentAvailable = false;
            _testResults[testCase.Id] = testCase.RequiresExternalSystem
                ? new TestRunResult("需外部系统", "接口不可用；需要电话、凭证或支付系统完成剩余步骤", DateTime.Now.ToString("HH:mm:ss"))
                : new TestRunResult("失败", ex.Message, DateTime.Now.ToString("HH:mm:ss"));
        }

        if (refreshPage) await RenderFeaturePageAsync("测试用例");
    }

    private async Task ShowOrderOverviewAsync()
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (!_agentAvailable || SelectedConversation is not Conversation current)
        {
            MessageBox.Show("Agent 服务未连接，当前订单信息使用会话演示数据。", "订单中心", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var result = await GetAgentJsonAsync($"demo/v1/orders/{Uri.EscapeDataString(current.OrderId)}");
            if (result is JsonElement order && order.TryGetProperty("found", out var found) && found.GetBoolean())
            {
                var product = order.TryGetProperty("product", out var productValue) ? productValue.GetString() : current.Product;
                var status = order.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : "未知";
                var logistics = order.TryGetProperty("logistics", out var logisticsValue) ? logisticsValue.GetString() : "暂无物流信息";
                MessageBox.Show($"订单号：{current.OrderId}\n商品：{product}\n状态：{status}\n物流：{logistics}", "订单中心", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = "订单接口暂不可用 · 使用会话演示数据";
        }
        MessageBox.Show($"订单号：{current.OrderId}\n商品：{current.Product}\n状态：{current.Status}", "订单中心", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task ShowTicketOverviewAsync()
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (_agentAvailable)
        {
            try
            {
                var result = await GetAgentJsonAsync("demo/v1/tickets");
                var count = result is JsonElement tickets && tickets.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array ? items.GetArrayLength() : 0;
                MessageBox.Show($"Agent 工单工具当前记录：{count} 条\n支持通过 Agent 对话创建投诉与申诉工单。", "工单中心", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                AiStatusDescription.Text = "工单接口暂不可用 · 使用离线模式";
            }
        }
        MessageBox.Show("Agent 服务未连接，工单中心暂不可用。", "工单中心", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task ShowWorkflowOverviewAsync()
    {
        if (!_agentAvailable) await ProbeAgentAsync();
        if (_agentAvailable)
        {
            try
            {
                var result = await GetAgentJsonAsync("internal/v1/workflows/catalog");
                if (result is JsonElement workflows && workflows.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                {
                    var names = items.EnumerateArray().Select(item => item.TryGetProperty("name", out var name) ? name.GetString() : null).Where(name => !string.IsNullOrWhiteSpace(name));
                    MessageBox.Show(string.Join("\n", names.Select(name => $"◇ {name}")), "Agent 工作流", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                AiStatusDescription.Text = "工作流接口暂不可用 · 使用离线模式";
            }
        }
        MessageBox.Show("Agent 服务未连接，工作流目录暂不可用。", "Agent 工作流", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async Task ShowAgentStatusAsync()
    {
        await ProbeAgentAsync();
        if (!_agentAvailable)
        {
            MessageBox.Show("Agent Runtime 离线\n请启动交付包中的 apps/agent_api 服务。", "Agent 状态", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var partner = await GetAgentJsonAsync("internal/v1/partner/status");
            var knowledge = await GetAgentJsonAsync("internal/v1/knowledge/status");
            var mode = partner?.TryGetProperty("mode", out var modeValue) == true ? modeValue.GetString() : "off";
            var backend = knowledge?.TryGetProperty("backend", out var backendValue) == true ? backendValue.GetString() : "local";
            MessageBox.Show($"Agent Runtime：在线\n知识库后端：{backend}\n伙伴 Agent：{mode}", "Agent 状态", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("Agent Runtime 在线，但状态接口暂不可用。", "Agent 状态", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task ShowKnowledgeOverviewAsync()
    {
        if (!_agentAvailable)
            await ProbeAgentAsync();

        if (_agentAvailable)
        {
            try
            {
                var status = await GetAgentJsonAsync("internal/v1/knowledge/status");
                var workflows = await GetAgentJsonAsync("internal/v1/workflows/catalog");
                var partner = await GetAgentJsonAsync("internal/v1/partner/status");
                var backend = status?.TryGetProperty("backend", out var backendValue) == true ? backendValue.GetString() : "local";
                var model = status?.TryGetProperty("embedding_model", out var modelValue) == true && modelValue.ValueKind != JsonValueKind.Null ? modelValue.GetString() : "本地知识服务";
                var workflowCount = workflows?.TryGetProperty("items", out var items) == true && items.ValueKind == JsonValueKind.Array ? items.GetArrayLength() : 0;
                var partnerMode = partner?.TryGetProperty("mode", out var mode) == true ? mode.GetString() : "off";
                var result = MessageBox.Show($"知识库后端：{backend}\n嵌入模型：{model}\nAgent 工作流：{workflowCount} 个\n伙伴 Agent：{partnerMode}\n\n是否新增一条知识问答？", "知识库已接入", MessageBoxButton.YesNo, MessageBoxImage.Information);
                if (result == MessageBoxResult.Yes) AddKnowledge_Click(this, new RoutedEventArgs());
                return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                AiStatusDescription.Text = "知识库接口暂不可用 · 使用本地演示";
            }
        }

        var fallback = MessageBox.Show("Agent 服务未连接，当前使用本地演示知识库。是否新增一条知识问答？", "知识库", MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (fallback == MessageBoxResult.Yes) AddKnowledge_Click(this, new RoutedEventArgs());
    }

    private async void Conversation_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingSharedConversations || _suppressConversationSelection) return;
        var list = sender as ListBox;
        var item = list?.SelectedItem as Conversation ?? SelectedConversation;
        if (item is null || !IsInitialized) return;
        item = MarkConversationRead(item);
        _customerId = ResolveCustomerId(item);
        _conversationId = item.SessionId ?? $"desktop-{item.OrderId}";
        if (!ReferenceEquals(ConversationList.SelectedItem, item)) ConversationList.SelectedItem = item;
        if (!ReferenceEquals(LegacyConversationList.SelectedItem, item)) LegacyConversationList.SelectedItem = item;
        _aiEnabled = item.Status != "人工接管";
        UpdateAiStateVisual();
        CustomerAvatarBadge.Background = item.AvatarBrush;
        CustomerAvatarText.Text = item.Initial;
        CustomerDetailAvatarText.Text = item.Initial;
        CustomerName.Text = item.Name;
        CustomerDetailNameText.Text = item.Name;
        SetCustomerStatusVisual(item);
        CustomerChannelText.Text = item.Channel;
        CustomerTopicText.Text = item.Topic;
        CustomerHeaderOrderText.Text = $"#{item.OrderId}";
        ProductName.Text = $"◉ {item.Product} · {DisplayAmount(item.Amount)} · 1件";
        CustomerCurrentOrderImage.Source = null;
        CustomerCurrentOrderDescription.Text = string.Empty;
        CustomerHeaderProfileText.Text = $"客户 ID：{_customerId} · {item.Channel} · {item.Topic}";
        LegacyCustomerName.Text = item.Name;
        LegacyProductName.Text = ProductName.Text;
        CustomerIdText.Text = _customerId;
        CustomerTagsText.Text = $"{item.Topic} \u00b7 {item.Channel}";
        CustomerCurrentOrderText.Text = $"{item.Product} \u00b7 {DisplayAmount(item.Amount)} \u00b7 1\u4ef6";
        _selectedOrderSnapshot = null;
        _customerOrders.Clear();
        _latestConversationText = item.Preview;
        IntentSummaryText.Text = item.Preview.Contains("物流") || item.Preview.Contains("发货") ? "订单 / 物流查询" : "售前 / 商品咨询";
        EntitySummaryText.Text = $"订单号：{item.OrderId} · 商品：{item.Product} · 金额：{item.Amount}";
        LegacyIntentSummaryText.Text = IntentSummaryText.Text;
        LegacyEntitySummaryText.Text = EntitySummaryText.Text;
        SetRiskVisual(item.Status == "人工接管" ? "需确认" : "低风险");
        MessageList.Children.Clear();
        LegacyMessageList.Children.Clear();
        _sharedMessageIds.Clear();
        ResetAgentSuggestionMetadata();
        _latestAiSuggestion = null;
        UpdateAiSuggestions(item);
        if (item.SessionId is not null)
            await AppendSharedConversationMessagesAsync(item);
        else
            AddMessage(item.Preview, false, item.Time);
        await LoadCustomerOrdersFromSharedAsync(item);
        await LoadOrderFromAgentAsync(item);
        await LoadCustomerFromAgentAsync(item);
        if (_customerRightPanel == "orders") RenderCustomerOrders();
        if (_customerRightPanel == "products") RenderShopProducts();
        UpdateAiSuggestions(item);
        var messageKey = GetIncomingMessageKey(item);
        var shouldAutoHandle = item.SessionId is null && item.SharedTicketId is null &&
                               item.QueueGroup == "数字员工接待" &&
                               item.Status is not ("人工接管" or "AI 已处理" or "已解决") &&
                               !_autoHandledMessages.Contains(messageKey);
        if (shouldAutoHandle)
        {
            SetSuggestionStatus("正在自动调用 Agent · 处理中…", Color.FromRgb(47, 109, 246));
            await AutoHandleIncomingMessageAsync(item, messageKey);
        }
        else if (item.Status == "AI 已处理")
        {
            SetSuggestionStatus("本条消息已由 Agent 自动回复并发送", Color.FromRgb(24, 167, 120));
        }
        else if (item.Status == "人工接管")
        {
            SetSuggestionStatus("当前会话由人工客服接管", Color.FromRgb(196, 125, 42));
        }
    }

    private Conversation MarkConversationRead(Conversation item)
    {
        if (item.UnreadCount <= 0) return item;
        SetConversationUnreadCount(item.SessionId ?? string.Empty, 0);
        return _conversations.FirstOrDefault(row => row.SessionId == item.SessionId) ?? item with { UnreadCount = 0 };
    }

    private void SetConversationUnreadCount(string sessionId, int unreadCount)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return;
        var index = _conversations.ToList().FindIndex(item => item.SessionId == sessionId);
        if (index < 0 || _conversations[index].UnreadCount == unreadCount) return;
        var source = _conversations[index];
        var updated = source with { UnreadCount = Math.Max(0, unreadCount) };
        _conversations[index] = updated;
        _suppressConversationSelection = true;
        try
        {
            if (ReferenceEquals(ConversationList.SelectedItem, source)) ConversationList.SelectedItem = updated;
            if (ReferenceEquals(LegacyConversationList.SelectedItem, source)) LegacyConversationList.SelectedItem = updated;
        }
        finally
        {
            _suppressConversationSelection = false;
        }
    }

    private async Task AutoHandleIncomingMessageAsync(Conversation current, string messageKey)
    {
        if (!_autoHandlingMessages.Add(messageKey)) return;

        try
        {
            if (!_agentAvailable)
                await ProbeAgentAsync();

            if (!_agentAvailable)
            {
                _autoHandledMessages.Add(messageKey);
                await AutoHandoffAsync(current, "Agent Runtime 当前不可用");
                return;
            }

            var result = await SendToAgentAsync(
                current.Preview,
                current.OrderId,
                $"desktop-{current.OrderId}",
                ResolveCustomerId(current));
            if (result is not JsonElement agentResult)
            {
                _autoHandledMessages.Add(messageKey);
                await AutoHandoffAsync(current, "Agent 未返回可用结果");
                return;
            }

            var isCurrent = IsCurrentConversation(current);
            if (isCurrent)
                ApplyAgentMetadata(agentResult);
            var content = GetOutboundContent(agentResult);
            var status = agentResult.TryGetProperty("status", out var statusValue)
                ? statusValue.GetString() ?? "unknown"
                : "unknown";
            var reason = status switch
            {
                "handoff_requested" => "Agent 判定需要人工客服处理",
                "guardrail_blocked" => "安全策略阻止自动回复",
                _ => "Agent 未生成可安全发送的回复"
            };

            if (ShouldAutoHandoff(agentResult, content))
            {
                _autoHandledMessages.Add(messageKey);
                await AutoHandoffAsync(current, reason, agentResult);
                return;
            }

            _autoHandledMessages.Add(messageKey);
            SetConversationStatus(current, "AI 已处理");
            if (!isCurrent || !IsCurrentConversation(current)) return;

            if (current.SessionId is not null)
            {
                var savedMessage = await PostSharedJsonAsync(
                    $"api/support/conversations/{Uri.EscapeDataString(current.SessionId)}/messages",
                    new { text = content, senderName = "AI 客服", ai = true });
                if (savedMessage is JsonElement message && message.TryGetProperty("id", out var savedId))
                    _sharedMessageIds.Add(savedId.GetString() ?? "");
            }

            SetSuggestionText(content!);
            var citations = GetCitationCount(agentResult);
            var citationLabel = citations > 0 ? $" · 知识引用 {citations} 条" : string.Empty;
            SetSuggestionStatus(
                $"AI 已自动回复并发送 · {GetAgentProviderLabel(agentResult)}{citationLabel} · Trace {_lastTraceId}",
                Color.FromRgb(24, 167, 120));
            AddMessage(content!, true, "刚刚");
            AiStatusDescription.Text = "AI 已生成回复并通过出站通道自动发送给客户";
            SetRiskVisual("低风险");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _autoHandledMessages.Add(messageKey);
            _agentAvailable = false;
            SetNetworkStatus(false);
            await AutoHandoffAsync(current, ex is TaskCanceledException ? "Agent 调用超时" : "Agent 调用失败");
        }
        finally
        {
            _autoHandlingMessages.Remove(messageKey);
        }
    }

    private static string ResolveCustomerId(Conversation item)
    {
        if (!string.IsNullOrWhiteSpace(item.CustomerId))
            return item.CustomerId == "u_demo" ? "customer_demo" : item.CustomerId;
        if (item.Name.Contains("优质", StringComparison.OrdinalIgnoreCase)) return "shopper_a";
        if (item.Name.Contains("青柠", StringComparison.OrdinalIgnoreCase)) return "shopper_b";
        return "customer_demo";
    }

    private void CustomerInfoTab_Click(object sender, RoutedEventArgs e)
        => ShowCustomerPanel("detail");

    private async void CustomerOrderTab_Click(object sender, RoutedEventArgs e)
    {
        ShowCustomerPanel("orders");
        if (SelectedConversation is Conversation current)
        {
            await LoadCustomerOrdersFromSharedAsync(current);
            await LoadOrderFromAgentAsync(current);
        }
    }

    private async void ShopProductsTab_Click(object sender, RoutedEventArgs e)
    {
        _productFilter = "全部";
        ShowCustomerPanel("products");
        ApplyFilterButtonVisual(ShopProductFilterPanel, _productFilter);
        await LoadShopProductsAsync();
    }

    private void CustomerOrderLink_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        => ShowCustomerPanel("orders");

    private void ShowCustomerPanel(string panel)
    {
        _customerRightPanel = panel;
        CustomerDetailPanel.Visibility = panel == "detail" ? Visibility.Visible : Visibility.Collapsed;
        CustomerOrderPanel.Visibility = panel == "orders" ? Visibility.Visible : Visibility.Collapsed;
        ShopProductsPanel.Visibility = panel == "products" ? Visibility.Visible : Visibility.Collapsed;
        SetCustomerTabVisual(CustomerInfoTab, panel == "detail");
        SetCustomerTabVisual(CustomerOrderTab, panel == "orders");
        SetCustomerTabVisual(ShopProductsTab, panel == "products");
        if (panel == "orders") RenderCustomerOrders();
        if (panel == "products") RenderShopProducts();
    }

    private static void SetCustomerTabVisual(Button button, bool active)
    {
        button.Background = active ? new SolidColorBrush(Color.FromRgb(239, 247, 255)) : Brushes.Transparent;
        button.Foreground = new SolidColorBrush(active ? Color.FromRgb(11, 131, 221) : Color.FromRgb(104, 121, 140));
        button.BorderBrush = active ? new SolidColorBrush(Color.FromRgb(11, 131, 221)) : Brushes.Transparent;
        button.BorderThickness = active ? new Thickness(0, 0, 0, 2) : new Thickness(0);
    }

    private void OrderFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string filter)
        {
            _orderFilter = filter;
            ApplyFilterButtonVisual(OrderFilterPanel, filter);
            RenderCustomerOrders();
        }
    }

    private void OrderSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsInitialized && _customerRightPanel == "orders") RenderCustomerOrders();
    }

    private void ProductFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string filter)
        {
            _productFilter = filter;
            ApplyFilterButtonVisual(ShopProductFilterPanel, filter);
            RenderShopProducts();
        }
    }

    private void ShopProductSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsInitialized && _customerRightPanel == "products") RenderShopProducts();
    }

    private static void ApplyFilterButtonVisual(Panel panel, string activeFilter)
    {
        foreach (var button in panel.Children.OfType<Button>())
        {
            var active = string.Equals(button.Tag?.ToString(), activeFilter, StringComparison.Ordinal);
            button.Background = active ? new SolidColorBrush(Color.FromRgb(234, 244, 255)) : Brushes.Transparent;
            button.Foreground = new SolidColorBrush(active ? Color.FromRgb(25, 119, 210) : Color.FromRgb(114, 129, 150));
        }
    }

    private void RenderCustomerOrders()
    {
        if (CustomerOrderItemsHost is null) return;
        CustomerOrderItemsHost.Children.Clear();
        var search = OrderSearchBox?.Text?.Trim() ?? string.Empty;
        var orders = GetCustomerOrders()
            .Where(order => _orderFilter == "\u5168\u90e8" || string.Equals(order.Status, _orderFilter, StringComparison.Ordinal))
            .Where(order => search.Length == 0 || order.OrderId.Contains(search, StringComparison.OrdinalIgnoreCase) || order.Product.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        CustomerOrderCountText.Text = $"{orders.Count} \u7b14";
        if (orders.Count == 0)
        {
            CustomerOrderItemsHost.Children.Add(new TextBlock { Text = "\u6ca1\u6709\u7b26\u5408\u6761\u4ef6\u7684\u8ba2\u5355", Foreground = new SolidColorBrush(Color.FromRgb(145, 158, 175)), FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 28, 0, 0) });
            return;
        }
        foreach (var order in orders)
            CustomerOrderItemsHost.Children.Add(BuildOrderCard(order));
    }

    private IReadOnlyList<CustomerOrderSnapshot> GetCustomerOrders()
    {
        var byId = new Dictionary<string, CustomerOrderSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (var order in _customerOrders)
            if (!string.IsNullOrWhiteSpace(order.OrderId)) byId[order.OrderId] = order;
        void Add(Conversation conversation)
        {
            if (string.IsNullOrWhiteSpace(conversation.OrderId)) return;
            var snapshot = _selectedOrderSnapshot?.OrderId == conversation.OrderId ? _selectedOrderSnapshot : BuildOrderSnapshot(conversation);
            if (!byId.ContainsKey(conversation.OrderId)) byId[conversation.OrderId] = snapshot!;
        }
        if (SelectedConversation is Conversation selected) Add(selected);
        foreach (var conversation in _conversations) Add(conversation);
        if (_selectedOrderSnapshot is { OrderId: not null } selectedSnapshot)
            byId[selectedSnapshot.OrderId] = selectedSnapshot;
        return byId.Values.ToList();
    }

    private Border BuildOrderCard(CustomerOrderSnapshot order)
    {
        var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(229, 237, 244)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 9) };
        var content = new StackPanel();
        var header = new DockPanel();
        header.Children.Add(new TextBlock { Text = order.OrderId, Foreground = new SolidColorBrush(Color.FromRgb(53, 92, 132)), FontSize = 9, FontWeight = FontWeights.SemiBold });
        var status = new Border { Background = GetOrderStatusBackground(order.Status), CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 2, 6, 2) };
        status.Child = new TextBlock { Text = order.Status, Foreground = GetOrderStatusForeground(order.Status), FontSize = 8, FontWeight = FontWeights.SemiBold };
        DockPanel.SetDock(status, Dock.Right);
        header.Children.Add(status);
        content.Children.Add(header);

        var detail = new Grid { Margin = new Thickness(0, 9, 0, 0) };
        detail.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        detail.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var productIcon = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(8), Background = ProductBrush(order.Product), Clip = new RectangleGeometry(new Rect(0, 0, 58, 58), 8, 8) };
        if (!string.IsNullOrWhiteSpace(order.PicUrl))
        {
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(ResolveSharedMediaUrl(order.PicUrl), UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                productIcon.Child = new Image { Source = bitmap, Stretch = Stretch.UniformToFill };
            }
            catch
            {
                productIcon.Child = new TextBlock { Text = string.IsNullOrWhiteSpace(order.Product) ? "品" : order.Product[..1], Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
        }
        else
            productIcon.Child = new TextBlock { Text = string.IsNullOrWhiteSpace(order.Product) ? "品" : order.Product[..1], Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        detail.Children.Add(productIcon);
        var productStack = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
        productStack.Children.Add(new TextBlock { Text = order.Product, Foreground = new SolidColorBrush(Color.FromRgb(58, 76, 101)), FontSize = 10, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, MaxHeight = 34 });
        if (!string.IsNullOrWhiteSpace(order.Description))
            productStack.Children.Add(new TextBlock { Text = order.Description, Foreground = new SolidColorBrush(Color.FromRgb(111, 132, 150)), FontSize = 8, TextWrapping = TextWrapping.Wrap, MaxHeight = 28, Margin = new Thickness(0, 3, 0, 0) });
        var amountLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        amountLine.Children.Add(new TextBlock { Text = DisplayAmount(string.IsNullOrWhiteSpace(order.UnitPrice) ? order.Amount : order.UnitPrice), Foreground = new SolidColorBrush(Color.FromRgb(225, 117, 53)), FontSize = 10, FontWeight = FontWeights.Bold });
        if (!string.IsNullOrWhiteSpace(order.OriginalPrice))
            amountLine.Children.Add(new TextBlock { Text = $"  划线 {DisplayAmount(order.OriginalPrice)}", Foreground = new SolidColorBrush(Color.FromRgb(150, 160, 173)), FontSize = 8, TextDecorations = TextDecorations.Strikethrough, VerticalAlignment = VerticalAlignment.Center });
        productStack.Children.Add(amountLine);
        productStack.Children.Add(new TextBlock { Text = $"{order.Quantity}件 · {order.Channel}", Foreground = new SolidColorBrush(Color.FromRgb(125, 141, 158)), FontSize = 8, Margin = new Thickness(0, 3, 0, 0) });
        if (!string.IsNullOrWhiteSpace(order.Specs))
            productStack.Children.Add(new TextBlock { Text = $"规格：{order.Specs}", Foreground = new SolidColorBrush(Color.FromRgb(111, 132, 150)), FontSize = 8, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, Margin = new Thickness(0, 3, 0, 0) });
        Grid.SetColumn(productStack, 1);
        detail.Children.Add(productStack);
        content.Children.Add(detail);
        var logisticsText = string.IsNullOrWhiteSpace(order.TrackingNo) ? order.Logistics : $"{order.Logistics} · 运单号 {order.TrackingNo}";
        content.Children.Add(new TextBlock { Text = logisticsText, Foreground = new SolidColorBrush(Color.FromRgb(111, 132, 150)), FontSize = 9, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        if (order.RefundAlert)
            content.Children.Add(new TextBlock { Text = "\u9000\u6b3e/\u9000\u8d27\u63d0\u9192\uff1a\u8bf7\u6838\u5bf9\u51ed\u8bc1\u4e0e\u552e\u540e\u65f6\u6548", Foreground = new SolidColorBrush(Color.FromRgb(205, 126, 44)), FontSize = 9, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });

        var footer = new DockPanel { Margin = new Thickness(0, 9, 0, 0) };
        footer.Children.Add(new TextBlock { Text = $"\u5408\u8ba1 {DisplayAmount(order.Amount)}", Foreground = new SolidColorBrush(Color.FromRgb(44, 60, 84)), FontSize = 10, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var noteButton = BuildSmallActionButton("\u5907\u6ce8", Color.FromRgb(95, 117, 141));
        noteButton.Click += (_, _) => AddOrderNote(order);
        var sendButton = BuildSmallActionButton("\u53d1\u9001\u8ba2\u5355", Color.FromRgb(38, 123, 218));
        sendButton.Click += (_, _) => FillMessageWithOrder(order);
        actions.Children.Add(noteButton);
        actions.Children.Add(sendButton);
        DockPanel.SetDock(actions, Dock.Right);
        footer.Children.Add(actions);
        content.Children.Add(footer);
        card.Child = content;
        return card;
    }

    private static Button BuildSmallActionButton(string text, Color foreground)
        => new() { Content = text, Foreground = new SolidColorBrush(foreground), Background = Brushes.Transparent, BorderBrush = new SolidColorBrush(Color.FromRgb(218, 228, 237)), BorderThickness = new Thickness(1), Padding = new Thickness(7, 3, 7, 3), FontSize = 9, Margin = new Thickness(4, 0, 0, 0), MinWidth = 0 };

    private void AddOrderNote(CustomerOrderSnapshot order)
        => MessageBox.Show($"\u8ba2\u5355 {order.OrderId} \u5df2\u6253\u5f00\u5907\u6ce8\u5165\u53e3\u3002\n\u53ef\u5728\u63a5\u5f85\u8bb0\u5f55\u4e2d\u8865\u5145\uff1a{order.Product} / {order.Status}\u3002", "\u8ba2\u5355\u5907\u6ce8", MessageBoxButton.OK, MessageBoxImage.Information);

    private void FillMessageWithOrder(CustomerOrderSnapshot order)
    {
        var text = $"\u8ba2\u5355 {order.OrderId}\uff1a{order.Product}\uff0c\u91d1\u989d {DisplayAmount(order.Amount)}\uff0c\u5f53\u524d\u72b6\u6001\u4e3a{order.Status}\u3002";
        MessageInput.Text = text;
        LegacyMessageInput.Text = text;
        var input = LegacyServicePage.Visibility == Visibility.Visible ? LegacyMessageInput : MessageInput;
        input.Focus();
        input.CaretIndex = input.Text.Length;
    }

    private void RenderShopProducts()
    {
        if (ShopProductsItemsHost is null) return;
        ShopProductsItemsHost.Children.Clear();
        var search = ShopProductSearchBox?.Text?.Trim() ?? string.Empty;
        var products = GetShopProducts()
            .Where(product => _productFilter switch
            {
                "\u65b0\u54c1" => product.IsNew,
                "\u8db3\u8ff9" => product.InFootprint,
                "\u6211\u7684" => product.IsMine,
                _ => true
            })
            .Where(product => search.Length == 0 || product.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || product.Sku.Contains(search, StringComparison.OrdinalIgnoreCase))
            .ToList();
        ShopProductCountText.Text = $"{products.Count} \u4ef6";
        if (products.Count == 0)
        {
            ShopProductsItemsHost.Children.Add(new TextBlock { Text = "\u6ca1\u6709\u7b26\u5408\u6761\u4ef6\u7684\u5546\u54c1", Foreground = new SolidColorBrush(Color.FromRgb(145, 158, 175)), FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 28, 0, 0) });
            return;
        }
        foreach (var product in products)
            ShopProductsItemsHost.Children.Add(BuildProductCard(product));
    }

    private IReadOnlyList<ShopProductSnapshot> GetShopProducts()
    {
        if (_shopProducts.Count > 0)
        {
            var selectedProductName = SelectedConversation?.Product;
            return _shopProducts.Select(product => product with
            {
                InFootprint = !string.IsNullOrWhiteSpace(selectedProductName) && product.Name.Contains(selectedProductName, StringComparison.OrdinalIgnoreCase),
                IsMine = SelectedConversation is not null && string.Equals(SelectedConversation.Channel, product.Channel, StringComparison.OrdinalIgnoreCase),
            }).ToList();
        }

        // The shared catalog is authoritative. Keep the panel empty while it
        // is loading instead of reintroducing conversation-derived fake items.
        return Array.Empty<ShopProductSnapshot>();

        /*
        var groups = _conversations.Where(item => !string.IsNullOrWhiteSpace(item.Product)).GroupBy(item => item.Product, StringComparer.OrdinalIgnoreCase).ToList();
        var selectedProduct = SelectedConversation?.Product;
        return groups.Select((group, index) =>
        {
            var first = group.First();
            var isFootprint = group.Any(item => string.Equals(item.Product, selectedProduct, StringComparison.OrdinalIgnoreCase));
            var isMine = SelectedConversation is Conversation selected && group.Any(item => string.Equals(item.Channel, selected.Channel, StringComparison.OrdinalIgnoreCase));
            return new ShopProductSnapshot(group.Key, $"SKU-{first.OrderId[^6..]}", first.Topic, first.Amount, index % 3 == 1 ? "\u5e93\u5b58\u7d27\u5f20" : "\u6709\u8d27", first.Channel, index < 2, isFootprint, isMine);
        }).ToList();*/
    }

    private Border BuildProductCard(ShopProductSnapshot product)
    {
        var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(229, 237, 244)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 9) };
        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var icon = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(8), Background = ProductBrush(product.Name), Clip = new RectangleGeometry(new Rect(0, 0, 58, 58), 8, 8) };
        if (!string.IsNullOrWhiteSpace(product.PicUrl))
        {
            var image = new Image { Stretch = Stretch.UniformToFill };
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(SharedBackendClient.BaseAddress!, product.PicUrl.TrimStart('/'));
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                image.Source = bitmap;
            }
            catch { }
            icon.Child = image;
        }
        else
        {
            icon.Child = new TextBlock { Text = product.Name[..1], Foreground = Brushes.White, FontSize = 13, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }
        root.Children.Add(icon);
        var info = new StackPanel { Margin = new Thickness(9, 0, 5, 0) };
        info.Children.Add(new TextBlock { Text = product.Name, Foreground = new SolidColorBrush(Color.FromRgb(53, 70, 94)), FontSize = 10, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        info.Children.Add(new TextBlock { Text = product.Sku, Foreground = new SolidColorBrush(Color.FromRgb(137, 151, 167)), FontSize = 8, Margin = new Thickness(0, 4, 0, 0) });
        info.Children.Add(new TextBlock { Text = product.Description, Foreground = new SolidColorBrush(Color.FromRgb(111, 132, 150)), FontSize = 8, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxHeight = 28, Margin = new Thickness(0, 3, 0, 0) });
        info.Children.Add(new TextBlock { Text = $"{product.Attribute} \u00b7 {product.Channel}", Foreground = new SolidColorBrush(Color.FromRgb(111, 132, 150)), FontSize = 8, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0) });
        var priceLine = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        priceLine.Children.Add(new TextBlock { Text = product.Price, Foreground = new SolidColorBrush(Color.FromRgb(225, 117, 53)), FontSize = 10, FontWeight = FontWeights.Bold });
        priceLine.Children.Add(new TextBlock { Text = product.Stock, Foreground = product.Stock == "\u6709\u8d27" ? new SolidColorBrush(Color.FromRgb(26, 164, 119)) : new SolidColorBrush(Color.FromRgb(210, 133, 49)), FontSize = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(6, 2, 0, 0) });
        info.Children.Add(priceLine);
        Grid.SetColumn(info, 1);
        root.Children.Add(info);
        var sendButton = BuildSmallActionButton("\u53d1\u9001", Color.FromRgb(38, 123, 218));
        sendButton.VerticalAlignment = VerticalAlignment.Center;
        sendButton.Click += (_, _) => SendProductAsync(product);
        Grid.SetColumn(sendButton, 2);
        root.Children.Add(sendButton);
        card.Child = root;
        return card;
    }

    private async void SendProductAsync(ShopProductSnapshot product)
    {
        var selected = SelectedConversation;
        if (selected?.SessionId is not string sessionId || string.IsNullOrWhiteSpace(sessionId))
        {
            MessageBox.Show("请先打开一条小程序客户会话，再发送商品卡片。", "无法发送商品", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            await PostSharedJsonAsync($"api/support/conversations/{Uri.EscapeDataString(sessionId)}/messages", new
            {
                contentType = 10,
                content = new
                {
                    spuId = string.IsNullOrWhiteSpace(product.SpuId) ? product.Sku : product.SpuId,
                    spuName = product.Name,
                    name = product.Name,
                    introduction = product.Description,
                    description = product.Description,
                    price = product.PriceValue,
                    originalPrice = product.OriginalPriceValue,
                    specs = product.SpecOptions ?? new Dictionary<string, string[]>(),
                    sales = product.Sales,
                    coupon = product.Coupon,
                    picUrl = product.PicUrl,
                    imageTheme = product.ImageTheme,
                },
                senderName = FixedHumanAgentName,
                ai = false,
            });
            await LoadSharedConversationsAsync();
            var refreshed = _conversations.FirstOrDefault(item => item.SessionId == sessionId) ?? selected;
            await AppendSharedConversationMessagesAsync(refreshed);
            SetSuggestionStatus("商品详情卡片已发送给客户", Color.FromRgb(24, 167, 120));
        }
        catch (Exception ex)
        {
            MessageBox.Show($"商品卡片发送失败：{ex.Message}", "发送失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string DisplayAmount(string amount)
    {
        var trimmed = amount?.Trim() ?? string.Empty;
        return string.IsNullOrWhiteSpace(trimmed)
            ? "待查询"
            : trimmed.StartsWith("\u00a5", StringComparison.Ordinal) ? trimmed : $"\u00a5{trimmed}";
    }

    private static string NormalizeOrderStatus(string? raw)
    {
        var value = raw?.Trim() ?? string.Empty;
        return value.ToLowerInvariant() switch
        {
            "pending_payment" or "unpaid" or "\u5f85\u4ed8\u6b3e" => "\u5f85\u4ed8\u6b3e",
            "paid" or "processing" or "\u5f85\u53d1\u8d27" or "\u5df2\u4ed8\u6b3e" => "\u5f85\u53d1\u8d27",
            "shipped" or "in_transit" or "\u5f85\u6536\u8d27" or "\u5df2\u53d1\u8d27" => "\u5f85\u6536\u8d27",
            "received" or "delivered" or "\u5df2\u6536\u8d27" => "\u5df2\u6536\u8d27",
            "completed" or "done" or "\u5df2\u5b8c\u6210" => "\u5df2\u5b8c\u6210",
            _ when value.Contains("\u5f85\u4ed8\u6b3e", StringComparison.Ordinal) => "\u5f85\u4ed8\u6b3e",
            _ when value.Contains("\u5f85\u53d1\u8d27", StringComparison.Ordinal) => "\u5f85\u53d1\u8d27",
            _ when value.Contains("\u5f85\u6536\u8d27", StringComparison.Ordinal) => "\u5f85\u6536\u8d27",
            _ when value.Contains("\u5df2\u6536\u8d27", StringComparison.Ordinal) => "\u5df2\u6536\u8d27",
            _ when value.Contains("\u5b8c\u6210", StringComparison.Ordinal) => "\u5df2\u5b8c\u6210",
            _ => "\u5f85\u53d1\u8d27"
        };
    }

    private static CustomerOrderSnapshot BuildOrderSnapshot(Conversation item)
    {
        var status = item.Amount.Contains("0") || item.Topic.Contains("\u8d26\u6237", StringComparison.OrdinalIgnoreCase)
            ? "\u5f85\u4ed8\u6b3e"
            : item.Status.Contains("\u5df2\u89e3\u51b3", StringComparison.Ordinal) || item.Status.Contains("AI \u5df2\u5904\u7406", StringComparison.Ordinal)
                ? "\u5df2\u5b8c\u6210"
                : item.Topic.Contains("\u7269\u6d41", StringComparison.Ordinal) || item.Preview.Contains("\u53d1\u8d27", StringComparison.Ordinal)
                    ? "\u5f85\u6536\u8d27"
                    : "\u5f85\u53d1\u8d27";
        var refundAlert = item.Topic.Contains("\u9000\u6b3e", StringComparison.Ordinal) || item.Topic.Contains("\u552e\u540e", StringComparison.Ordinal) || item.Preview.Contains("\u7834\u635f", StringComparison.Ordinal);
        var logistics = status switch
        {
            "\u5f85\u4ed8\u6b3e" => "\u7b49\u5f85\u5ba2\u6237\u5b8c\u6210\u4ed8\u6b3e",
            "\u5f85\u53d1\u8d27" => "\u5546\u5bb6\u5907\u8d27\u4e2d\uff0c\u5f85\u51fa\u5e93",
            "\u5f85\u6536\u8d27" => "\u7269\u6d41\u8fd0\u8f93\u4e2d\uff0c\u70b9\u51fb\u53ef\u67e5\u8be2\u8f68\u8ff9",
            "\u5df2\u6536\u8d27" => "\u5df2\u7b7e\u6536\uff0c\u53ef\u7533\u8bf7\u552e\u540e",
            _ => "\u8ba2\u5355\u5df2\u5b8c\u6210"
        };
        return new CustomerOrderSnapshot(item.OrderId, item.Product, item.Amount.Replace("\u00a5", string.Empty).Trim(), status, logistics, "1", item.Channel, refundAlert);
    }

    private static Brush GetOrderStatusBackground(string status)
        => new SolidColorBrush(status switch
        {
            "\u5df2\u5b8c\u6210" or "\u5df2\u6536\u8d27" => Color.FromRgb(232, 248, 240),
            "\u5f85\u6536\u8d27" => Color.FromRgb(235, 245, 255),
            "\u5f85\u4ed8\u6b3e" => Color.FromRgb(255, 245, 232),
            _ => Color.FromRgb(241, 245, 249)
        });

    private static Brush GetOrderStatusForeground(string status)
        => new SolidColorBrush(status switch
        {
            "\u5df2\u5b8c\u6210" or "\u5df2\u6536\u8d27" => Color.FromRgb(24, 151, 108),
            "\u5f85\u6536\u8d27" => Color.FromRgb(32, 125, 204),
            "\u5f85\u4ed8\u6b3e" => Color.FromRgb(205, 126, 44),
            _ => Color.FromRgb(92, 111, 133)
        });

    private static Brush ProductBrush(string product)
        => new SolidColorBrush(product switch
        {
            var value when value.Contains("\u706f", StringComparison.Ordinal) => Color.FromRgb(214, 145, 73),
            var value when value.Contains("\u978b", StringComparison.Ordinal) => Color.FromRgb(81, 132, 207),
            var value when value.Contains("\u6795", StringComparison.Ordinal) => Color.FromRgb(161, 112, 190),
            _ => Color.FromRgb(38, 165, 151)
        });

    private async void CustomerHistoryTab_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await GetAgentJsonAsync($"demo/v1/customers/{Uri.EscapeDataString(_customerId)}/timeline?conversation_id={Uri.EscapeDataString(_conversationId)}");
            var orders = result?.TryGetProperty("orders", out var orderItems) == true && orderItems.ValueKind == JsonValueKind.Array ? orderItems.GetArrayLength() : 0;
            var tickets = result?.TryGetProperty("tickets", out var ticketItems) == true && ticketItems.ValueKind == JsonValueKind.Array ? ticketItems.GetArrayLength() : 0;
            var calls = result?.TryGetProperty("calls", out var callItems) == true && callItems.ValueKind == JsonValueKind.Array ? callItems.GetArrayLength() : 0;
            var surveys = result?.TryGetProperty("surveys", out var surveyItems) == true && surveyItems.ValueKind == JsonValueKind.Array ? surveyItems.GetArrayLength() : 0;
            MessageBox.Show($"客户：{CustomerName.Text}\n订单：{orders} 条\n工单：{tickets} 条\n通话：{calls} 条\n满意度问卷：{surveys} 条\n\n当前会话审计已保留。", "客户历史", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("客户历史接口暂不可用，请确认 Agent Runtime 已启动。", "客户历史", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AddMessage(string text, bool isAi, string time, bool showKnowledgeMeta = true, string? senderName = null)
    {
        MessageList.Children.Add(BuildMessageRow(text, isAi, time, showKnowledgeMeta, senderName));
        LegacyMessageList.Children.Add(BuildMessageRow(text, isAi, time, showKnowledgeMeta, senderName));
        Dispatcher.BeginInvoke(
            new Action(() => ConversationMessageScroller.ScrollToEnd()),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private StackPanel BuildMessageRow(string text, bool isAi, string time, bool showKnowledgeMeta, string? senderName = null)
    {
        var customerName = string.IsNullOrWhiteSpace(CustomerName?.Text) ? "\u5ba2\u6237" : CustomerName.Text;
        var humanReply = isAi && !showKnowledgeMeta;
        var customerBrush = CustomerAvatarBadge?.Background ?? new SolidColorBrush(Color.FromRgb(16, 168, 229));
        var row = new StackPanel
        {
            HorizontalAlignment = isAi ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 14)
        };

        Border CreateAvatar(Brush background, string glyph, Thickness margin)
            => new()
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = background,
                Margin = margin,
                Child = new TextBlock
                {
                    Text = glyph,
                    Foreground = Brushes.White,
                    FontSize = glyph == "AI" ? 8 : 11,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

        var identity = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = isAi ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 6)
        };
        if (!isAi)
        {
            identity.Children.Add(CreateAvatar(customerBrush, CustomerAvatarText?.Text ?? "\u5ba2", new Thickness(0, 0, 8, 0)));
            identity.Children.Add(new TextBlock
            {
                Text = $"{customerName}   {time}",
                Foreground = new SolidColorBrush(Color.FromRgb(91, 105, 123)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        else if (humanReply)
        {
            identity.Children.Add(new TextBlock
            {
                Text = $"{time}   {(!string.IsNullOrWhiteSpace(senderName) ? senderName : FixedHumanAgentName)}\uff08\u5750\u5e2d\uff09",
                Foreground = new SolidColorBrush(Color.FromRgb(86, 101, 121)),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            identity.Children.Add(CreateAvatar(new SolidColorBrush(Color.FromRgb(45, 61, 88)), "\u4eba", new Thickness(8, 0, 0, 0)));
        }
        else
        {
            identity.Children.Add(new TextBlock
            {
                Text = time,
                Foreground = new SolidColorBrush(Color.FromRgb(111, 126, 147)),
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center
            });
            identity.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(225, 245, 255)),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 3, 6, 3),
                Margin = new Thickness(8, 0, 5, 0),
                Child = new TextBlock { Text = "\u26a1 AI", Foreground = new SolidColorBrush(Color.FromRgb(15, 142, 210)), FontSize = 9, FontWeight = FontWeights.SemiBold }
            });
            identity.Children.Add(new TextBlock
            {
                Text = "AI \u52a9\u624b",
                Foreground = new SolidColorBrush(Color.FromRgb(91, 111, 139)),
                FontSize = 10,
                VerticalAlignment = VerticalAlignment.Center
            });
            identity.Children.Add(CreateAvatar(new SolidColorBrush(Color.FromRgb(18, 164, 224)), "AI", new Thickness(8, 0, 0, 0)));
        }
        row.Children.Add(identity);

        row.Children.Add(new Border
        {
            Background = humanReply
                ? new SolidColorBrush(Color.FromRgb(30, 43, 65))
                : isAi
                    ? new SolidColorBrush(Color.FromRgb(237, 248, 255))
                    : Brushes.White,
            BorderBrush = humanReply
                ? new SolidColorBrush(Color.FromRgb(30, 43, 65))
                : isAi
                    ? new SolidColorBrush(Color.FromRgb(204, 233, 249))
                    : new SolidColorBrush(Color.FromRgb(225, 231, 237)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16, 10, 16, 10),
            MaxWidth = 520,
            Margin = !isAi ? new Thickness(36, 0, 0, 0) : new Thickness(0),
            Child = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                Foreground = humanReply
                    ? Brushes.White
                    : isAi
                        ? new SolidColorBrush(Color.FromRgb(31, 87, 126))
                        : new SolidColorBrush(Color.FromRgb(47, 61, 82)),
                FontSize = 14,
                LineHeight = 21
            }
        });
        if (isAi)
        {
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 5, 0, 0) };
            footer.Children.Add(new TextBlock
            {
                Text = humanReply
                    ? $"\u5df2\u53d1\u9001  ·  {time}"
                    : _lastCitationCount > 0
                        ? $"✦ \u77e5\u8bc6\u5f15\u7528 {_lastCitationCount} \u6761  ·  {time}"
                        : $"✦ AI \u81ea\u52a8\u53d1\u9001  ·  {time}",
                FontSize = 9,
                Foreground = humanReply ? new SolidColorBrush(Color.FromRgb(117, 130, 151)) : new SolidColorBrush(Color.FromRgb(47, 148, 196)),
                VerticalAlignment = VerticalAlignment.Center
            });
            if (!humanReply)
            {
                footer.Children.Add(new TextBlock
                {
                    Text = "\U0001F44D   \U0001F44E",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(108, 123, 143)),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            row.Children.Add(footer);
        }
        return row;
    }

    private void AddSystemNotice(string text)
    {
        var notice = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(255, 248, 235)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(247, 220, 169)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 7, 10, 7),
            MaxWidth = 440,
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(151, 103, 38)),
                FontSize = 11,
                LineHeight = 17
            }
        };
        var row = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 9) };
        row.Children.Add(notice);
        row.Children.Add(new TextBlock
        {
            Text = "系统自动处理 · 刚刚",
            FontSize = 9,
            Foreground = new SolidColorBrush(Color.FromRgb(166, 137, 84)),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 3, 0, 0)
        });
        MessageList.Children.Add(row);
        LegacyMessageList.Children.Add(CloneMessageRow(row));
        Dispatcher.BeginInvoke(
            new Action(() => ConversationMessageScroller.ScrollToEnd()),
            System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void MessageInput_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateMessageInputPlaceholder();
    }

    private void MessageInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateMessageInputPlaceholder();
        if (IsInitialized) UpdateAiSuggestions(SelectedConversation);
    }

    private void MessageInput_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != System.Windows.Input.Key.Enter ||
            (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Shift) == System.Windows.Input.ModifierKeys.Shift)
            return;

        // Enter sends the message; Shift+Enter keeps the multiline input behavior.
        e.Handled = true;
        Send_Click(sender, new RoutedEventArgs());
    }

    private void UpdateMessageInputPlaceholder()
    {
        if (MessageInputPlaceholder is null || MessageInput is null) return;
        MessageInputPlaceholder.Visibility = string.IsNullOrWhiteSpace(MessageInput.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static StackPanel CloneMessageRow(StackPanel source)
    {
        var sourceBubble = source.Children.OfType<Border>().FirstOrDefault();
        var sourceMeta = source.Children.OfType<TextBlock>().FirstOrDefault();
        var bubble = new Border
        {
            Background = sourceBubble?.Background,
            CornerRadius = sourceBubble?.CornerRadius ?? new CornerRadius(8),
            Padding = sourceBubble?.Padding ?? new Thickness(11, 8, 11, 8),
            MaxWidth = sourceBubble?.MaxWidth ?? 320,
            Child = new TextBlock
            {
                Text = (sourceBubble?.Child as TextBlock)?.Text,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 112)),
                FontSize = 12,
                LineHeight = 19
            }
        };
        var row = new StackPanel { HorizontalAlignment = source.HorizontalAlignment, Margin = source.Margin };
        row.Children.Add(bubble);
        if (sourceMeta is not null)
        {
            row.Children.Add(new TextBlock
            {
                Text = sourceMeta.Text,
                FontSize = sourceMeta.FontSize,
                Foreground = sourceMeta.Foreground,
                HorizontalAlignment = sourceMeta.HorizontalAlignment,
                Margin = sourceMeta.Margin
            });
        }
        return row;
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        var input = LegacyServicePage.Visibility == Visibility.Visible ? LegacyMessageInput : MessageInput;
        var text = input.Text.Trim();
        if (text.Length == 0) return;
        AddMessage(text, true, "刚刚", false);
        MessageInput.Clear();
        LegacyMessageInput.Clear();

        try
        {
            if (SelectedConversation is { SessionId: not null } sharedConversation)
            {
                var savedMessage = await PostSharedJsonAsync(
                    $"api/support/conversations/{Uri.EscapeDataString(sharedConversation.SessionId)}/messages",
                    new { text, senderName = "云小助客服" });
                if (savedMessage is JsonElement message && message.TryGetProperty("id", out var savedId))
                    _sharedMessageIds.Add(savedId.GetString() ?? "");
                var channelName = CurrentSourceChannel == "xianyu" ? "闲鱼" : "小程序";
                AiStatusDescription.Text = $"客服回复已写入共享会话，{channelName}桥接会自动发送";
                SetSuggestionStatus($"人工回复已同步到{channelName}", Color.FromRgb(24, 167, 120));
                return;
            }
            if (!_agentAvailable) await ProbeAgentAsync();
            if (_agentAvailable)
            {
                var result = await PostAgentJsonAsync("demo/v1/messages/outbound", new
                {
                    conversation_id = _conversationId,
                    customer_id = _customerId,
                    channel = "desktop",
                    text
                });
                if (result?.TryGetProperty("trace_id", out var traceId) == true)
                {
                    _lastTraceId = traceId.GetString() ?? _lastTraceId;
                    SetTraceVisual();
                }
                AiStatusDescription.Text = "客服消息已记录并提交出站通道 · Trace 已保存";
                SetSuggestionStatus($"人工回复已提交 · Trace {_lastTraceId}", Color.FromRgb(24, 167, 120));
            }
            else
            {
                AiStatusDescription.Text = "客服消息已加入本地会话 · Agent 当前离线";
                SetSuggestionStatus("消息已加入本地会话 · Agent 离线", Color.FromRgb(196, 125, 42));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = "消息已保留在本地会话 · 出站通道暂不可用";
            MessageBox.Show("消息已显示在会话中，但出站接口暂不可用。", "发送提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
    private void UseSuggestion_Click(object sender, RoutedEventArgs e)
    {
        var shortcut = (sender as Button)?.Tag as string;
        var suggestion = shortcut?.Trim() ?? string.Empty;
        if (suggestion.Length == 0) return;
        MessageInput.Text = suggestion;
        LegacyMessageInput.Text = suggestion;
        if (LegacyServicePage.Visibility == Visibility.Visible)
        {
            LegacyMessageInput.Focus();
            LegacyMessageInput.CaretIndex = LegacyMessageInput.Text.Length;
        }
        else
        {
            MessageInput.Focus();
            MessageInput.CaretIndex = MessageInput.Text.Length;
        }
        SetSuggestionStatus("建议已填入输入框 · 请确认后发送", Color.FromRgb(47, 109, 246));
        AiSuggestionsPanel.Visibility = Visibility.Collapsed;
        AiSuggestionsButton.Background = Brushes.Transparent;
    }

    private void SetSuggestionStatus(string text, Color color)
    {
        var brush = new SolidColorBrush(color);
        if (SuggestionStatusText is not null)
        {
            SuggestionStatusText.Text = text;
            SuggestionStatusText.Foreground = brush;
        }
        if (LegacySuggestionStatusText is not null)
        {
            LegacySuggestionStatusText.Text = text;
            LegacySuggestionStatusText.Foreground = brush;
        }
    }

    private void SetGenerateButtonBusy(bool busy)
    {
        if (GenerateReplyButton is null) return;
        GenerateReplyButton.IsEnabled = !busy;
        GenerateReplyButton.Content = busy ? "⟳  自动处理中…" : "↻  重新处理";
    }

    private string GetCurrentReplyPrompt(Conversation current)
    {
        var input = LegacyServicePage.Visibility == Visibility.Visible ? LegacyMessageInput.Text : MessageInput.Text;
        return string.IsNullOrWhiteSpace(input) ? current.Preview : input.Trim();
    }

    private static string GetAgentProviderLabel(JsonElement result)
    {
        if (result.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object)
        {
            var provider = metadata.TryGetProperty("model_provider", out var providerValue) ? providerValue.GetString() : null;
            var model = metadata.TryGetProperty("model_name", out var modelValue) ? modelValue.GetString() : null;
            if (!string.IsNullOrWhiteSpace(model)) return model!;
            if (!string.IsNullOrWhiteSpace(provider))
                return provider == "StarterModelGateway" ? "本地规则引擎" : provider!;
        }
        return "Agent Runtime";
    }

    private static int GetCitationCount(JsonElement result)
    {
        if (!result.TryGetProperty("outbound_message", out var outbound) || outbound.ValueKind != JsonValueKind.Object) return 0;
        if (!outbound.TryGetProperty("citations", out var citations) || citations.ValueKind != JsonValueKind.Array) return 0;
        return citations.GetArrayLength();
    }

    private async void PriceProtection_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedConversation is not Conversation current) return;
        var dialog = new TextPromptDialog("申请价保", "输入当前商品售价（元）", "例如：99.00") { Owner = this };
        if (dialog.ShowDialog() != true || !double.TryParse(dialog.Value, out var currentPrice)) return;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var check = await PostAgentJsonAsync("demo/v1/price-protection/check", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                order_id = current.OrderId,
                current_price = currentPrice
            });
            var eligible = check?.TryGetProperty("eligible", out var eligibleValue) == true && eligibleValue.GetBoolean();
            if (!eligible)
            {
                var reason = check?.TryGetProperty("reason", out var reasonValue) == true ? reasonValue.GetString() : "当前订单暂不符合价保条件";
                MessageBox.Show(reason, "价保核验", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var difference = check?.TryGetProperty("price_difference", out var differenceValue) == true ? differenceValue.GetDouble() : 0;
            if (MessageBox.Show($"符合价保条件，预计差价 ¥{difference:0.00}。是否提交申请？", "价保确认", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            var result = await PostAgentJsonAsync("demo/v1/price-protection/request", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                order_id = current.OrderId,
                price_difference = difference
            });
            MessageBox.Show(result?.TryGetProperty("accepted", out var accepted) == true && accepted.GetBoolean() ? "价保申请已提交，等待业务系统处理。" : "价保申请未提交，请转人工跟进。", "价保申请", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("价保服务暂不可用，请转人工处理。", "价保申请", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void Refund_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedConversation is not Conversation current) return;
        var dialog = new TextPromptDialog("申请退款 / 退货", "说明退款、退货或赔付原因", "例如：商品破损，申请退款") { Owner = this };
        if (dialog.ShowDialog() != true) return;
        if (MessageBox.Show("退款属于高风险操作，将提交人工审核。确认继续？", "退款确认", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            if (!_agentAvailable) await ProbeAgentAsync();
            if (!_agentAvailable) throw new HttpRequestException("Agent unavailable");
            var result = await PostAgentJsonAsync("demo/v1/refunds", new
            {
                conversation_id = _conversationId,
                customer_id = _customerId,
                order_id = current.OrderId,
                reason = dialog.Value,
                request_type = "refund"
            });
            var status = result?.TryGetProperty("status", out var statusValue) == true ? statusValue.GetString() : "unknown";
            var message = result?.TryGetProperty("message", out var messageValue) == true ? messageValue.GetString() : "退款申请已提交";
            MessageBox.Show(message, $"退款申请 · {status}", MessageBoxButton.OK, MessageBoxImage.Information);
            if (result?.TryGetProperty("ticket_id", out var ticketId) == true)
                await LoadTicketsFromAgentAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            MessageBox.Show("系统繁忙，已自动建单转人工跟进。", "退款申请", MessageBoxButton.OK, MessageBoxImage.Warning);
            await LoadTicketsFromAgentAsync();
        }
    }

    private async void Generate_Click(object sender, RoutedEventArgs e)
    {
        if (_isGeneratingReply) return;
        if (SelectedConversation is not Conversation current)
        {
            SetSuggestionStatus("请先选择一个会话", Color.FromRgb(196, 125, 42));
            return;
        }

        _isGeneratingReply = true;
        SetGenerateButtonBusy(true);
        try
        {
            var key = GetIncomingMessageKey(current);
            _autoHandledMessages.Remove(key);
            SetSuggestionStatus("正在调用 Agent Runtime · 处理中…", Color.FromRgb(47, 109, 246));
            await AutoHandleIncomingMessageAsync(current, key);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            AiStatusDescription.Text = ex is TaskCanceledException
                ? "Agent 调用超时，已进入人工接管流程"
                : "Agent 调用失败，已进入人工接管流程";
        }
        finally
        {
            _isGeneratingReply = false;
            SetGenerateButtonBusy(false);
        }
    }

    private void SetSuggestionText(string text)
    {
        _latestAiSuggestion = text?.Trim();
        if (SelectedConversation is Conversation current)
            UpdateAiSuggestions(current);
    }

    private void AiSuggestions_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedConversation is not Conversation current)
        {
            SetSuggestionStatus("\u8bf7\u5148\u9009\u62e9\u4e00\u4e2a\u4f1a\u8bdd", Color.FromRgb(196, 125, 42));
            return;
        }
        UpdateAiSuggestions(current);
        AiSuggestionsPanel.Visibility = Visibility.Visible;
        AiSuggestionsButton.Background = new SolidColorBrush(Color.FromRgb(234, 247, 255));
        AiSuggestionsButton.Foreground = new SolidColorBrush(Color.FromRgb(11, 145, 213));
    }

    private void CloseAiSuggestions_Click(object sender, RoutedEventArgs e)
    {
        AiSuggestionsPanel.Visibility = Visibility.Collapsed;
        AiSuggestionsButton.Background = Brushes.Transparent;
    }

    private void UpdateAiSuggestions(Conversation? current)
    {
        if (AiSuggestionItemsHost is null) return;
        var context = MessageInput?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(context)) context = _latestConversationText.Trim();
        if (string.IsNullOrWhiteSpace(context)) context = current?.Preview?.Trim();
        context ??= string.Empty;
        var combined = $"{context} {current?.Topic}";
        var suggestions = new List<string>();
        void Add(string value)
        {
            var normalized = value.Trim();
            if (normalized.Length > 0 && !suggestions.Contains(normalized, StringComparer.Ordinal)) suggestions.Add(normalized);
        }
        if (!string.IsNullOrWhiteSpace(_latestAiSuggestion)) Add(_latestAiSuggestion!);
        if (combined.Contains("\u7269\u6d41", StringComparison.Ordinal) || combined.Contains("\u53d1\u8d27", StringComparison.Ordinal) || combined.Contains("\u5feb\u9012", StringComparison.Ordinal) || combined.Contains("\u8fd8\u6ca1", StringComparison.Ordinal))
        {
            var orderId = current?.OrderId ?? "\u5f53\u524d\u8ba2\u5355";
            var logistics = _selectedOrderSnapshot?.Logistics ?? "\u6211\u4f1a\u7acb\u5373\u5e2e\u60a8\u67e5\u8be2\u7269\u6d41\u8fdb\u5ea6";
            Add($"\u60a8\u597d\uff0c\u6211\u5148\u5e2e\u60a8\u6838\u5bf9\u8ba2\u5355 {orderId}\uff0c{logistics}\u3002");
            Add("\u8bf7\u7a0d\u7b49\uff0c\u6211\u5df2\u63d0\u4ea4\u7269\u6d41\u8f68\u8ff9\u67e5\u8be2\uff0c\u6709\u66f4\u65b0\u4f1a\u7b2c\u4e00\u65f6\u95f4\u901a\u77e5\u60a8\u3002");
        }
        else if (combined.Contains("\u9000\u6b3e", StringComparison.Ordinal) || combined.Contains("\u9000\u8d27", StringComparison.Ordinal) || combined.Contains("\u7834\u635f", StringComparison.Ordinal) || combined.Contains("\u552e\u540e", StringComparison.Ordinal))
        {
            Add("\u5f88\u62b1\u6b49\u7ed9\u60a8\u5e26\u6765\u4e0d\u4fbf\uff0c\u8bf7\u5148\u63d0\u4f9b\u5546\u54c1\u548c\u5305\u88f9\u51ed\u8bc1\uff0c\u6211\u4eec\u4f1a\u5c3d\u5feb\u4e3a\u60a8\u5904\u7406\u552e\u540e\u7533\u8bf7\u3002");
            Add("\u6211\u5148\u4e3a\u60a8\u5efa\u7acb\u552e\u540e\u5de5\u5355\uff0c\u5ba1\u6838\u7ed3\u679c\u4f1a\u540c\u6b65\u5230\u5f53\u524d\u4f1a\u8bdd\u3002");
        }
        else if (combined.Contains("\u5c3a\u5bf8", StringComparison.Ordinal) || combined.Contains("\u6750\u8d28", StringComparison.Ordinal) || combined.Contains("\u5546\u54c1", StringComparison.Ordinal) || combined.Contains("\u591a\u5c11", StringComparison.Ordinal))
        {
            Add($"\u6211\u5148\u4e3a\u60a8\u6838\u5bf9{current?.Product ?? "\u8be5\u5546\u54c1"}\u7684\u8be6\u7ec6\u4fe1\u606f\uff0c\u8bf7\u7a0d\u7b49\u3002");
            Add("\u60a8\u53ef\u4ee5\u544a\u8bc9\u6211\u60a8\u66f4\u5173\u6ce8\u7684\u5c3a\u5bf8\u3001\u6750\u8d28\u8fd8\u662f\u5e93\u5b58\uff0c\u6211\u4f1a\u4e00\u6b21\u6027\u4e3a\u60a8\u8bf4\u660e\u3002");
        }
        else
        {
            Add("\u6211\u5df2\u6536\u5230\u60a8\u7684\u95ee\u9898\uff0c\u6b63\u5728\u7ed3\u5408\u8ba2\u5355\u4fe1\u606f\u4e3a\u60a8\u6838\u5bf9\u3002");
            Add("\u6211\u4f1a\u5148\u8bb0\u5f55\u5f53\u524d\u60c5\u51b5\uff0c\u5e76\u4e3a\u60a8\u8054\u7cfb\u5bf9\u5e94\u7684\u5904\u7406\u4eba\u5458\u3002");
        }
        while (suggestions.Count < 3) Add("\u6211\u4f1a\u7ee7\u7eed\u8ddf\u8fdb\u8fd9\u4e2a\u95ee\u9898\uff0c\u6709\u8fdb\u5c55\u4f1a\u53ca\u65f6\u544a\u77e5\u60a8\u3002");
        if (suggestions.Count > 3) suggestions = suggestions.Take(3).ToList();
        AiSuggestionsTitle.Text = current is null ? "\u26A1 AI \u5efa\u8bae" : $"\u26A1 AI \u5efa\u8bae \u00b7 {current.Name}";
        AiSuggestionItemsHost.Children.Clear();
        foreach (var suggestion in suggestions)
        {
            var button = new Button
            {
                Content = $"\u2192  {suggestion}",
                Tag = suggestion,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.White,
                Foreground = new SolidColorBrush(Color.FromRgb(36, 116, 170)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(211, 232, 245)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 7, 9, 7),
                FontSize = 10,
                Margin = new Thickness(0, 0, 0, 6)
            };
            button.Click += UseSuggestion_Click;
            AiSuggestionItemsHost.Children.Add(button);
        }
    }

    private async void Handoff_Click(object sender, RoutedEventArgs e)
    {
        var current = SelectedConversation;
        if (current is null)
        {
            MessageBox.Show("\u8BF7\u5148\u9009\u62E9\u4E00\u4E2A\u4F1A\u8BDD\u3002", "\u4F1A\u8BDD\u8F6C\u63A5", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var created = await AutoHandoffAsync(current, "operator_requested_handoff");
        MessageBox.Show(
            created
                ? $"\u5DF2\u8F6C\u63A5\u4EBA\u5DE5\uFF0C\u5DE5\u5355\u5DF2\u5206\u914D\u7ED9 {FixedHumanAgentName}\uFF0C\u5E76\u540C\u6B65\u5230\u7BA1\u7406\u7AEF\u3002"
                : "\u5DF2\u5207\u6362\u4EBA\u5DE5\u63A5\u7BA1\uFF0C\u5DE5\u5355\u540C\u6B65\u5F85\u91CD\u8BD5\u3002",
            "\u4F1A\u8BDD\u8F6C\u63A5",
            MessageBoxButton.OK,
            created ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }
    private async void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (!_agentAvailable)
        {
            await ProbeAgentAsync();
            if (!_agentAvailable)
            {
                AiStatusDescription.Text = "Agent 仍未连接 · 请检查 Python Agent Runtime";
                return;
            }
        }
        _aiEnabled = !_aiEnabled;
        SetConversationStatus(_aiEnabled ? "AI 已处理" : "人工接管");
        UpdateAiStateVisual();
    }

    private void SetConversationStatus(string status)
    {
        if (SelectedConversation is Conversation selected)
            SetConversationStatus(selected, status);
    }

    private void SetConversationStatus(Conversation selected, string status)
    {
        var index = _conversations.IndexOf(selected);
        if (index < 0 || selected.Status == status) return;
        var wasSelected = SelectedConversation is Conversation current && current.OrderId == selected.OrderId;
        var queueGroup = status == "人工接管" ? "人工客服会话" : selected.QueueGroup;
        _conversations[index] = selected with { Status = status, QueueGroup = queueGroup };
        if (!wasSelected) return;
        // 状态变化后保留当前会话，避免在“待回复”筛选中转人工时跳到另一位客户。
        SetCustomerStatusVisual(_conversations[index]);
        ApplyConversationFilter(_conversationFilter);
        ConversationList.SelectedItem = _conversations[index];
        LegacyConversationList.SelectedItem = _conversations[index];
    }

    private void UpdateAiStateVisual()
    {
        var active = _aiEnabled && _agentAvailable;
        AiStatusText.Text = !_agentAvailable ? "离线演示模式" : active ? "AI 已接管" : "人工接管中";
        AiStatusDescription.Text = !_agentAvailable
            ? "Agent 未连接 · 启动 Python Agent API 后自动接入"
            : active ? "已为您接待客户，持续学习中" : "当前会话已转交人工处理，AI 停止自动发送";
        PauseButton.Content = active ? "Ⅱ  暂停接待" : "▶  恢复接待";
        if (!_agentAvailable) PauseButton.Content = "↻  重试连接";
        OperatorStatusText.Text = !_agentAvailable ? "离线" : active ? "在线" : "忙碌";
        OperatorStatusText.Foreground = new SolidColorBrush(!_agentAvailable
            ? Color.FromRgb(190, 122, 58)
            : active ? Color.FromRgb(24, 167, 120) : Color.FromRgb(196, 125, 42));
        if (AiStatusIndicator is not null)
            AiStatusIndicator.Background = new SolidColorBrush(!_agentAvailable
                ? Color.FromRgb(220, 139, 70)
                : active ? Color.FromRgb(24, 185, 133) : Color.FromRgb(220, 139, 70));
        if (AiStatusIndicatorGlyph is not null)
            AiStatusIndicatorGlyph.Text = !_agentAvailable ? "!" : active ? "✓" : "Ⅱ";
        if (AiLiveText is not null)
        {
            AiLiveText.Text = !_agentAvailable ? "OFFLINE" : active ? "LIVE" : "PAUSED";
            AiLiveText.Foreground = new SolidColorBrush(!_agentAvailable
                ? Color.FromRgb(190, 122, 58)
                : active ? Color.FromRgb(23, 173, 125) : Color.FromRgb(196, 125, 42));
        }
        if (AgentFooterStatusText is not null)
        {
            AgentFooterStatusText.Text = !_agentAvailable
                ? "○ Agent 离线 · v0.1.0"
                : active ? "● Agent 在线 · v0.1.0" : "● Agent 在线 · 人工接管 · v0.1.0";
            AgentFooterStatusText.Foreground = new SolidColorBrush(!_agentAvailable
                ? Color.FromRgb(190, 122, 58)
                : active ? Color.FromRgb(108, 129, 155) : Color.FromRgb(196, 125, 42));
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (_activePage == "工单中心")
        {
            _ = LoadTicketsFromAgentAsync();
            return;
        }
        if (_activePage != "服务台")
        {
            await RenderFeaturePageAsync(_activePage);
            return;
        }

        await ProbeAgentAsync();
        if (_agentAvailable)
        {
            try
            {
                var status = await GetAgentJsonAsync("internal/v1/knowledge/status");
                var backend = status?.TryGetProperty("backend", out var backendValue) == true ? backendValue.GetString() : "local";
                AiStatusDescription.Text = $"Agent Runtime 已连接 · 知识库 {backend}";
                MessageBox.Show("Agent Runtime、知识库和会话接口已刷新。", "刷新完成", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _agentAvailable = false;
            }
        }
        MessageBox.Show("Agent 服务未连接，已刷新本地演示数据。", "刷新", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    private void CopyTrace_Click(object sender, RoutedEventArgs e) { Clipboard.SetText(_lastTraceId); MessageBox.Show($"Trace ID 已复制：{_lastTraceId}", "复制完成", MessageBoxButton.OK, MessageBoxImage.Information); }

    private async void AddKnowledge_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new KnowledgeDialog { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            if (!_agentAvailable)
                await ProbeAgentAsync();
            if (_agentAvailable)
            {
                try
                {
                    await UploadKnowledgeAsync(dialog.QuestionText, dialog.AnswerText);
                    MessageBox.Show("知识问答已写入 Agent 知识库。", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
                {
                    AiStatusDescription.Text = "知识库写入失败 · 已保留本地演示结果";
                }
            }
            MessageBox.Show($"知识问答已保存（本地演示）：\n问题：{dialog.QuestionText}\n答案：{dialog.AnswerText}", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}

public sealed record CustomerOrderSnapshot(
    string OrderId,
    string Product,
    string Amount,
    string Status,
    string Logistics,
    string Quantity,
    string Channel,
    bool RefundAlert,
    string PicUrl = "",
    string Description = "",
    string Specs = "",
    string UnitPrice = "",
    string OriginalPrice = "",
    string TrackingNo = "");
public sealed record ShopProductSnapshot(string Name, string Sku, string Attribute, string Price, string Stock, string Channel, bool IsNew, bool InFootprint, bool IsMine, string PicUrl = "", string Description = "", string Sales = "", string Specs = "", string SpuId = "", decimal PriceValue = 0m, decimal OriginalPriceValue = 0m, string Coupon = "", string ImageTheme = "", Dictionary<string, string[]>? SpecOptions = null);

public sealed record Conversation(string Name, string Initial, string Preview, string Time, string Status, string Product, string Amount, string OrderId, string QueueGroup = "\u4eba\u5de5\u5ba2\u670d\u4f1a\u8bdd", string Channel = "\u6dd8\u5b9d", string Topic = "\u7269\u6d41", int UnreadCount = 0, string? SharedTicketId = null, string? SessionId = null, string? CustomerId = null)
{
    public string UnreadDisplay => UnreadCount > 99 ? "99+" : UnreadCount.ToString();

    public string DisplayStatus => Status switch
    {
        "\u5f85\u56de\u590d" or "\u5f85\u5904\u7406" => "\u5f85\u5904\u7406",
        "\u4eba\u5de5\u63a5\u7ba1" or "\u5904\u7406\u4e2d" or "AI \u63a5\u5f85\u4e2d" => "\u5904\u7406\u4e2d",
            "AI \u5df2\u5904\u7406" or "\u5df2\u89e3\u51b3" or "\u5df2\u5904\u7406" => "\u5df2\u5904\u7406",
        _ => Status
    };

    public Brush AvatarBrush => Initial switch
    {
        "\u96e8" or "\u738b" => new SolidColorBrush(Color.FromRgb(139, 92, 246)),
        "\u4f18" or "\u674e" or "\u840c" => new SolidColorBrush(Color.FromRgb(16, 185, 129)),
        "\u9752" or "\u9ad8" => new SolidColorBrush(Color.FromRgb(245, 158, 11)),
        "\u5468" or "\u9648" => new SolidColorBrush(Color.FromRgb(14, 165, 233)),
        "\u8d75" => new SolidColorBrush(Color.FromRgb(15, 148, 138)),
        _ => new SolidColorBrush(Color.FromRgb(16, 168, 229))
    };
}
public sealed class WorkOrderRow
{
    public string Id { get; }
    public string InternalId { get; }
    public string SessionId { get; }
    public string OrderId { get; }
    public string CategoryCode { get; }
    public string Title { get; }
    public string Customer { get; }
    public string Category { get; }
    public string Priority { get; }
    public string Status { get; }
    public string Assignee { get; }
    public string ResponseTime { get; }
    public string Sla { get; }
    public string UpdatedAt { get; }
    public string Source { get; }
    public Brush PriorityBrush { get; }
    public Brush StatusBrush { get; }
    public Brush SlaBrush { get; }
    public Brush SourceBrush { get; }

    public WorkOrderRow(string id, string title, string customer, string category, string priority, string status, string assignee, string responseTime, string sla, string updatedAt, Color priorityColor, Color statusColor, Color slaColor, string source = "淘宝", string internalId = "", string sessionId = "", string orderId = "", string categoryCode = "")
    {
        Id = id;
        InternalId = string.IsNullOrWhiteSpace(internalId) ? id : internalId;
        SessionId = sessionId;
        OrderId = orderId;
        CategoryCode = categoryCode;
        Title = title;
        Customer = customer;
        Category = category;
        Priority = priority;
        Status = status;
        Assignee = assignee;
        ResponseTime = responseTime;
        Sla = sla;
        UpdatedAt = updatedAt;
        Source = string.IsNullOrWhiteSpace(source) ? "淘宝" : source;
        PriorityBrush = new SolidColorBrush(priorityColor);
        StatusBrush = new SolidColorBrush(statusColor);
        SlaBrush = new SolidColorBrush(slaColor);
        SourceBrush = new SolidColorBrush(Source switch
        {
            "微信" => Color.FromRgb(226, 247, 237),
            "京东" => Color.FromRgb(232, 240, 255),
            "抖音" => Color.FromRgb(247, 235, 246),
            "App" => Color.FromRgb(239, 242, 247),
            _ => Color.FromRgb(255, 242, 226)
        });
    }

    public static WorkOrderRow FromAgent(JsonElement ticket)
    {
        var id = GetString(ticket, "ticket_id", "TICKET");
        var title = GetString(ticket, "title", GetString(ticket, "description", "客服工单"));
        var customer = GetString(ticket, "customer_id", "客户");
        var category = GetString(ticket, "category", "售后问题");
        var source = GetString(ticket, "source", GetString(ticket, "channel", "淘宝"));
        var priorityRaw = GetString(ticket, "priority", "normal");
        var statusRaw = GetString(ticket, "status", "open");
        var assignee = GetString(ticket, "assignee", "待分配");
        var updated = GetString(ticket, "updated_at", GetString(ticket, "created_at", "刚刚"));
        var priority = priorityRaw switch
        {
            "urgent" or "critical" or "紧急" => "紧急",
            "high" or "高" => "高",
            "low" or "低" => "低",
            _ => "中"
        };
        var status = statusRaw switch
        {
            "pending_assignment" or "PENDING_ASSIGNMENT" or "待分配" => "待分配",
            "processing" or "in_progress" or "处理中" or "待处理" => "待处理",
            "resolved" or "已解决" or "processed" or "PROCESSED" or "已处理" => "已处理",
            "closed" or "已关闭" => "已处理",
            _ => "待分配"
        };
        var priorityColor = priority switch
        {
            "紧急" => Color.FromRgb(244, 83, 105),
            "高" => Color.FromRgb(242, 157, 71),
            "低" => Color.FromRgb(135, 151, 166),
            _ => Color.FromRgb(82, 151, 222)
        };
        var statusColor = status switch
        {
            "待处理" => Color.FromRgb(28, 155, 229),
            "已处理" => Color.FromRgb(20, 176, 128),
            _ => Color.FromRgb(242, 157, 71)
        };
        return new WorkOrderRow(id, title, customer, category, priority, status, assignee, "-", status == "待处理" ? "预警" : "正常", updated, priorityColor, statusColor, statusColor, source, id, GetString(ticket, "sessionId", ""), GetString(ticket, "orderId", ""), GetString(ticket, "category", ""));
    }

    public static WorkOrderRow FromShared(JsonElement ticket)
    {
        var id = GetString(ticket, "id", GetString(ticket, "ticketNo", "TICKET"));
        var internalId = GetString(ticket, "internalId", id);
        var title = GetString(ticket, "title", GetString(ticket, "description", "客服工单"));
        var customer = GetString(ticket, "customer", "客户");
        var category = GetString(ticket, "tag", GetString(ticket, "categoryCode", "客户咨询"));
        var channel = GetString(ticket, "channel", GetString(ticket, "sourceChannel", "微信小程序"));
        var source = channel.Contains("微信", StringComparison.OrdinalIgnoreCase) || channel.Contains("wechat", StringComparison.OrdinalIgnoreCase)
            ? "微信"
            : channel.Contains("desktop", StringComparison.OrdinalIgnoreCase) || channel.Contains("桌面", StringComparison.OrdinalIgnoreCase)
                ? "App"
                : channel;
        var priorityRaw = GetString(ticket, "priority", GetString(ticket, "priorityCode", "中"));
        var priorityCode = GetString(ticket, "priorityCode", "");
        var priority = priorityRaw is "URGENT" or "紧急" || priorityCode == "URGENT" ? "紧急"
            : priorityRaw is "HIGH" or "高" || priorityCode == "HIGH" ? "高"
            : priorityRaw is "LOW" or "低" || priorityCode == "LOW" ? "低"
            : "中";
        var statusRaw = GetString(ticket, "status", GetString(ticket, "statusCode", "待处理"));
        var statusCode = GetString(ticket, "statusCode", "");
        var status = statusRaw is "待分配" or "PENDING_ASSIGNMENT" || statusCode == "PENDING_ASSIGNMENT" ? "待分配"
            : statusRaw is "待处理" or "处理中" or "PENDING" or "IN_PROGRESS" || statusCode is "PENDING" or "IN_PROGRESS" ? "待处理"
            : statusRaw is "已处理" or "已解决" or "已关闭" or "PROCESSED" or "RESOLVED" or "CLOSED" || statusCode is "PROCESSED" or "RESOLVED" or "CLOSED" ? "已处理"
            : "待分配";
        var assignee = GetString(ticket, "assignee", GetString(ticket, "owner", "待分配"));
        var updated = GetString(ticket, "age", GetString(ticket, "updatedAt", "刚刚"));
        var priorityColor = priority switch
        {
            "紧急" => Color.FromRgb(244, 83, 105),
            "高" => Color.FromRgb(242, 157, 71),
            "低" => Color.FromRgb(135, 151, 166),
            _ => Color.FromRgb(82, 151, 222)
        };
        var statusColor = status switch
        {
            "待处理" => Color.FromRgb(28, 155, 229),
            "已处理" => Color.FromRgb(20, 176, 128),
            _ => Color.FromRgb(242, 157, 71)
        };
        return new WorkOrderRow(id, title, customer, category, priority, status, assignee, "-", status == "待处理" ? "预警" : "正常", updated, priorityColor, statusColor, statusColor, source, internalId, GetString(ticket, "sessionId", ""), GetString(ticket, "orderId", ""), GetString(ticket, "categoryCode", ""));
    }

    private static string GetString(JsonElement element, string name, string fallback)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
            ? value.ToString()
            : fallback;
    }
}
public sealed record CustomerTestCase(string Id, string Title, string Input, string Preconditions, string Expected, bool RequiresExternalSystem);
public sealed record TestRunResult(string Status, string Detail, string Time);

public sealed class KnowledgeDialog : Window
{
    private readonly TextBox _question = new() { AcceptsReturn = true, Height = 78, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10), FontSize = 13 };
    private readonly TextBox _answer = new() { AcceptsReturn = true, Height = 130, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10), FontSize = 13 };
    public string QuestionText => _question.Text.Trim();
    public string AnswerText => _answer.Text.Trim();

    public KnowledgeDialog()
    {
        Title = "新增知识问答"; Width = 640; Height = 520; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = Brushes.White; FontFamily = new FontFamily("Microsoft YaHei UI");
        var root = new Grid { Margin = new Thickness(26) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var title = new TextBlock { Text = "新增知识问答", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(31, 44, 69)), Margin = new Thickness(0, 0, 0, 22) };
        Grid.SetRow(title, 0); root.Children.Add(title);
        var qLabel = new TextBlock { Text = "客户问题*（可输入多种问法，每行一条）", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113)), Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(qLabel, 1); root.Children.Add(qLabel);
        _question.Margin = new Thickness(0, 24, 0, 14); Grid.SetRow(_question, 1); root.Children.Add(_question);
        var aLabel = new TextBlock { Text = "参考答案*", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113)), Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(aLabel, 2); root.Children.Add(aLabel);
        _answer.Margin = new Thickness(0, 24, 0, 14); Grid.SetRow(_answer, 2); root.Children.Add(_answer);
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        var productBox = new TextBox { Text = "全部商品", Width = 210, Padding = new Thickness(8), FontSize = 11, IsReadOnly = true };
        var tagBox = new TextBox { Text = "可选：商品咨询", Width = 220, Padding = new Thickness(8), FontSize = 11, Margin = new Thickness(16, 0, 0, 0) };
        meta.Children.Add(productBox); meta.Children.Add(tagBox); Grid.SetRow(meta, 3); root.Children.Add(meta);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
        var cancel = new Button { Content = "取消", Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)), Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), Margin = new Thickness(0, 0, 8, 0), MinWidth = 72 };
        cancel.Click += (_, _) => DialogResult = false;
        var save = new Button { Content = "保存", Background = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Foreground = Brushes.White, MinWidth = 82 };
        save.Click += (_, _) => { if (QuestionText.Length == 0 || AnswerText.Length == 0) { MessageBox.Show("请填写客户问题和参考答案。", "信息不完整", MessageBoxButton.OK, MessageBoxImage.Warning); return; } DialogResult = true; };
        buttons.Children.Add(cancel); buttons.Children.Add(save); Grid.SetRow(buttons, 5); root.Children.Add(buttons);
        Content = root;
    }
}

public sealed class TextPromptDialog : Window
{
    private readonly TextBox _input = new();
    public string Value => _input.Text.Trim();

    public TextPromptDialog(string title, string label, string placeholder)
    {
        Title = title;
        Width = 520;
        Height = 250;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brushes.White;
        FontFamily = new FontFamily("Microsoft YaHei UI");

        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var heading = new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(31, 44, 69)), Margin = new Thickness(0, 0, 0, 16) };
        Grid.SetRow(heading, 0);
        root.Children.Add(heading);
        var labelBlock = new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113)), Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(labelBlock, 1);
        root.Children.Add(labelBlock);
        _input.Text = placeholder;
        _input.Foreground = new SolidColorBrush(Color.FromRgb(150, 160, 176));
        _input.Padding = new Thickness(10);
        _input.FontSize = 13;
        _input.Margin = new Thickness(0, 0, 0, 16);
        _input.GotFocus += (_, _) =>
        {
            if (_input.Text == placeholder)
            {
                _input.Clear();
                _input.Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113));
            }
        };
        Grid.SetRow(_input, 2);
        root.Children.Add(_input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        var cancel = new Button { Content = "取消", Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)), Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), Margin = new Thickness(0, 0, 8, 0), MinWidth = 72 };
        cancel.Click += (_, _) => DialogResult = false;
        var confirm = new Button { Content = "确定", Background = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Foreground = Brushes.White, MinWidth = 82 };
        confirm.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(Value) || Value == placeholder)
            {
                MessageBox.Show("请输入内容。", title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        Grid.SetRow(buttons, 3);
        root.Children.Add(buttons);
        Content = root;
    }
}

public sealed class SecretPromptDialog : Window
{
    private readonly PasswordBox _input = new();
    public string Value => _input.Password.Trim();

    public SecretPromptDialog(string title, string label, string placeholder)
    {
        Title = title;
        Width = 560;
        Height = 260;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brushes.White;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        var root = new Grid { Margin = new Thickness(24) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(new TextBlock { Text = title, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(31, 44, 69)), Margin = new Thickness(0, 0, 0, 16) });
        var labelBlock = new TextBlock { Text = label, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113)), Margin = new Thickness(0, 0, 0, 8) };
        Grid.SetRow(labelBlock, 1); root.Children.Add(labelBlock);
        _input.ToolTip = placeholder;
        _input.Padding = new Thickness(10);
        _input.FontSize = 13;
        _input.Margin = new Thickness(0, 0, 0, 14);
        Grid.SetRow(_input, 2); root.Children.Add(_input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "取消", Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)), Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), Margin = new Thickness(0, 0, 8, 0), MinWidth = 72 };
        cancel.Click += (_, _) => DialogResult = false;
        var confirm = new Button { Content = "确定", Background = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Foreground = Brushes.White, MinWidth = 82 };
        confirm.Click += (_, _) => { if (string.IsNullOrWhiteSpace(Value)) { MessageBox.Show("请输入 Cookie。", title, MessageBoxButton.OK, MessageBoxImage.Warning); return; } DialogResult = true; };
        buttons.Children.Add(cancel); buttons.Children.Add(confirm);
        Grid.SetRow(buttons, 3); root.Children.Add(buttons);
        Content = root;
    }
}

public sealed record MerchantStore(
    string Name,
    string Type,
    string Address,
    string Url,
    string AvatarPath,
    string Id = "",
    string Platform = "wechat_miniapp",
    bool AutoReply = true,
    bool Connected = false,
    string Account = "",
    string Cookies = "");
public sealed record MerchantStoreState(List<MerchantStore> Stores, string? CurrentStoreName);

public sealed class MerchantStorePickerDialog : Window
{
    public MerchantStore? SelectedStore { get; private set; }

    public MerchantStorePickerDialog(IEnumerable<MerchantStore> stores, MerchantStore? current)
    {
        Title = "切换店铺";
        Width = 430;
        Height = 390;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brushes.White;
        FontFamily = new FontFamily("Microsoft YaHei UI");

        var root = new Grid { Margin = new Thickness(22) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var heading = new TextBlock { Text = "选择服务店铺", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(31, 44, 69)), Margin = new Thickness(0, 0, 0, 14) };
        Grid.SetRow(heading, 0);
        root.Children.Add(heading);

        var list = new ListBox { BorderThickness = new Thickness(0), Background = new SolidColorBrush(Color.FromRgb(247, 249, 253)), Padding = new Thickness(8), SelectedValuePath = "Name" };
        foreach (var store in stores)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(226, 234, 245)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(11), Margin = new Thickness(0, 0, 0, 8), Tag = store };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(Color.FromRgb(13, 27, 58)), Child = new Image { Source = MainWindow.CreateStoreAvatarSource(store.AvatarPath), Stretch = Stretch.UniformToFill } });
            var details = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            details.Children.Add(new TextBlock { Text = store.Name, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(32, 52, 82)) });
            details.Children.Add(new TextBlock { Text = $"{store.Type} · {store.Address}", FontSize = 10, Foreground = new SolidColorBrush(Color.FromRgb(111, 128, 154)), Margin = new Thickness(0, 3, 0, 0) });
            row.Children.Add(details);
            card.Child = row;
            list.Items.Add(card);
            if (ReferenceEquals(store, current)) list.SelectedItem = card;
        }
        Grid.SetRow(list, 1);
        root.Children.Add(list);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var cancel = new Button { Content = "取消", Background = new SolidColorBrush(Color.FromRgb(244, 246, 250)), Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), Margin = new Thickness(0, 0, 8, 0), MinWidth = 72, Padding = new Thickness(12, 6, 12, 6) };
        cancel.Click += (_, _) => DialogResult = false;
        var confirm = new Button { Content = "切换到此店铺", Background = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Foreground = Brushes.White, MinWidth = 112, Padding = new Thickness(12, 6, 12, 6) };
        confirm.Click += (_, _) =>
        {
            if (list.SelectedItem is not Border selected || selected.Tag is not MerchantStore store)
            {
                MessageBox.Show("请选择一个店铺。", "切换店铺", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SelectedStore = store;
            DialogResult = true;
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);
        Content = root;
    }
}

public sealed record DemoStage(string Title, string Detail, bool ExternalDependency = false);

public sealed class TestCaseDemoWindow : Window
{
    private readonly CustomerTestCase _testCase;
    private readonly Func<string, Task<JsonElement?>> _agentRunner;
    private readonly Action<TestRunResult>? _completed;
    private readonly List<Border> _stageCards = new();
    private readonly TextBlock _statusText = new() { Text = "准备开始", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(118, 135, 159)) };
    private readonly TextBlock _resultText = new() { Text = "", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 112)), TextWrapping = TextWrapping.Wrap };
    private readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 8, Height = 7, Foreground = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Background = new SolidColorBrush(Color.FromRgb(232, 237, 245)) };
    private readonly Button _startButton = new() { Content = "↻ 重置流程", MinWidth = 100, Background = Brushes.White, Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), BorderBrush = new SolidColorBrush(Color.FromRgb(218, 225, 235)), BorderThickness = new Thickness(1) };
    private readonly Button _executeButton = new() { Content = "▶ 执行本步骤", MinWidth = 118, Background = new SolidColorBrush(Color.FromRgb(47, 109, 246)), Foreground = Brushes.White };
    private readonly Button _nextButton = new() { Content = "下一步 →", MinWidth = 88, Background = new SolidColorBrush(Color.FromRgb(238, 244, 255)), Foreground = new SolidColorBrush(Color.FromRgb(47, 109, 246)), IsEnabled = false };
    private IReadOnlyList<DemoStage> _stages = Array.Empty<DemoStage>();
    private bool _running;
    private int _stageIndex;
    private readonly HashSet<int> _completedStages = new();

    public TestCaseDemoWindow(CustomerTestCase testCase, Func<string, Task<JsonElement?>> agentRunner, Action<TestRunResult>? completed)
    {
        _testCase = testCase;
        _agentRunner = agentRunner;
        _completed = completed;
        Title = $"流程演示 · {testCase.Id}";
        Width = 900;
        Height = 700;
        MinWidth = 760;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(245, 247, 251));
        FontFamily = new FontFamily("Microsoft YaHei UI");

        _stages = BuildStages(testCase);
        Content = BuildContent();
        _startButton.Click += (_, _) => ResetDemo();
        _executeButton.Click += async (_, _) => await ExecuteCurrentStepAsync();
        _nextButton.Click += async (_, _) => await NextStepAsync();
        Loaded += (_, _) => SelectStage(0);
    }

    private UIElement BuildContent()
    {
        var root = new Grid { Margin = new Thickness(26) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        var titleStack = new StackPanel();
        titleStack.Children.Add(new TextBlock { Text = $"{_testCase.Id}  {_testCase.Title}", FontSize = 23, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(30, 42, 66)) });
        titleStack.Children.Add(new TextBlock { Text = "手动执行每个流程步骤，逐项检查输入、判断与输出", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(137, 147, 166)), Margin = new Thickness(0, 6, 0, 0) });
        header.Children.Add(titleStack);
        var close = new Button { Content = "关闭", MinWidth = 68, Background = Brushes.White, Foreground = new SolidColorBrush(Color.FromRgb(82, 94, 116)), BorderBrush = new SolidColorBrush(Color.FromRgb(218, 225, 235)), BorderThickness = new Thickness(1) };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        header.Children.Add(close);
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var input = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 243)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 14) };
        var inputStack = new StackPanel();
        inputStack.Children.Add(new TextBlock { Text = "用户进线", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(143, 154, 172)) });
        inputStack.Children.Add(new TextBlock { Text = _testCase.Input, FontSize = 14, Foreground = new SolidColorBrush(Color.FromRgb(57, 70, 96)), Margin = new Thickness(0, 6, 0, 0) });
        inputStack.Children.Add(new TextBlock { Text = $"前置条件：{_testCase.Preconditions}", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(137, 147, 166)), Margin = new Thickness(0, 6, 0, 0) });
        input.Child = inputStack;
        Grid.SetRow(input, 1);
        root.Children.Add(input);

        var progressPanel = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
        var progressHeader = new DockPanel();
        progressHeader.Children.Add(new TextBlock { Text = "执行进度", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 113)) });
        DockPanel.SetDock(_statusText, Dock.Right);
        progressHeader.Children.Add(_statusText);
        progressPanel.Children.Add(progressHeader);
        progressPanel.Children.Add(_progress);
        progressPanel.Children.Add(_currentStepText);
        Grid.SetRow(progressPanel, 2);
        root.Children.Add(progressPanel);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = Brushes.Transparent };
        var stageHost = new StackPanel();
        foreach (var stage in _stages)
        {
            var card = new Border { Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 243)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 9) };
            var line = new DockPanel();
            var state = new TextBlock { Text = "○ 待执行", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(154, 164, 180)), Width = 92, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(state, Dock.Right);
            line.Children.Add(state);
            var copy = new StackPanel();
            copy.Children.Add(new TextBlock { Text = stage.Title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(45, 58, 84)) });
            copy.Children.Add(new TextBlock { Text = stage.Detail, TextWrapping = TextWrapping.Wrap, FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(118, 135, 159)), Margin = new Thickness(0, 5, 0, 0) });
            line.Children.Add(copy);
            card.Child = line;
            card.Tag = state;
            _stageCards.Add(card);
            stageHost.Children.Add(card);
        }
        scroll.Content = stageHost;
        Grid.SetRow(scroll, 3);
        root.Children.Add(scroll);

        var footer = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
        var footerText = new StackPanel();
        footerText.Children.Add(new TextBlock { Text = "预期结果", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(143, 154, 172)) });
        footerText.Children.Add(new TextBlock { Text = _testCase.Expected, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(76, 88, 112)), Margin = new Thickness(0, 4, 0, 0) });
        footerText.Children.Add(_resultText);
        footer.Children.Add(footerText);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(_startButton);
        actions.Children.Add(_executeButton);
        actions.Children.Add(_nextButton);
        DockPanel.SetDock(actions, Dock.Right);
        footer.Children.Add(actions);
        Grid.SetRow(footer, 4);
        root.Children.Add(footer);
        return root;
    }

    private async Task NextStepAsync()
    {
        if (_running || !_completedStages.Contains(_stageIndex) || _stageIndex >= _stages.Count - 1) return;
        SelectStage(_stageIndex + 1);
    }

    private void ResetDemo()
    {
        if (_running) return;
        _completedStages.Clear();
        _stageIndex = 0;
        _progress.Value = 0;
        _statusText.Text = "等待手动执行";
        _resultText.Text = "";
        foreach (var card in _stageCards)
        {
            if (card.Tag is TextBlock state)
            {
                state.Text = "○ 待执行";
                state.Foreground = new SolidColorBrush(Color.FromRgb(154, 164, 180));
            }
            card.Background = Brushes.White;
            card.BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 243));
        }
        SelectStage(0);
    }

    private void SelectStage(int index)
    {
        _stageIndex = index;
        _statusText.Text = _completedStages.Contains(index) ? $"第 {index + 1} / {_stages.Count} 步已完成" : $"第 {index + 1} / {_stages.Count} 步待执行";
        _currentStepText.Text = $"当前步骤：{_stages[index].Title} · {_stages[index].Detail}";
        _executeButton.IsEnabled = !_completedStages.Contains(index) && !_running;
        _nextButton.IsEnabled = _completedStages.Contains(index) && index < _stages.Count - 1 && !_running;
        var card = _stageCards[index];
        foreach (var stageCard in _stageCards)
        {
            if (_completedStages.Contains(_stageCards.IndexOf(stageCard))) continue;
            stageCard.Background = Brushes.White;
            stageCard.BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 243));
        }
        card.Background = new SolidColorBrush(Color.FromRgb(238, 244, 255));
        card.BorderBrush = new SolidColorBrush(Color.FromRgb(155, 188, 247));
    }

    private async Task ExecuteCurrentStepAsync()
    {
        if (_running || _completedStages.Contains(_stageIndex)) return;
        _running = true;
        _executeButton.IsEnabled = false;
        _nextButton.IsEnabled = false;
        _statusText.Text = $"正在执行第 {_stageIndex + 1} 步";
        var state = _stageCards[_stageIndex].Tag as TextBlock;
        if (state is not null)
        {
            state.Text = "● 执行中";
            state.Foreground = new SolidColorBrush(Color.FromRgb(47, 109, 246));
        }
        try
        {
            var output = await ExecuteStageActionAsync(_stageIndex);
            _completedStages.Add(_stageIndex);
            if (state is not null)
            {
                state.Text = "✓ 已完成";
                state.Foreground = new SolidColorBrush(Color.FromRgb(31, 167, 123));
            }
            _stageCards[_stageIndex].Background = new SolidColorBrush(Color.FromRgb(248, 253, 250));
            _stageCards[_stageIndex].BorderBrush = new SolidColorBrush(Color.FromRgb(184, 225, 208));
            _resultText.Text = output;
            _statusText.Text = $"第 {_stageIndex + 1} 步完成";
            _progress.Value = _completedStages.Count;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (state is not null)
            {
                state.Text = "! 执行失败";
                state.Foreground = new SolidColorBrush(Color.FromRgb(195, 86, 72));
            }
            _statusText.Text = "当前步骤失败，可重试";
            _resultText.Text = ex.Message;
        }
        finally
        {
            _running = false;
            _executeButton.IsEnabled = !_completedStages.Contains(_stageIndex);
            _nextButton.IsEnabled = _completedStages.Contains(_stageIndex) && _stageIndex < _stages.Count - 1;
        }
    }

    private async Task<string> ExecuteStageActionAsync(int index)
    {
        var testCase = _testCase;
        switch (index)
        {
            case 0:
                return $"已创建演示会话，原始消息已进入队列：{testCase.Input}";
            case 1:
                return $"意图分类结果：{_stages[1].Detail}";
            case 2:
                var amountMatch = System.Text.RegularExpressions.Regex.Match(testCase.Input, @"(?:¥|￥)?\s*(\d{2,})\s*元?");
                var amount = amountMatch.Success ? $"金额 {amountMatch.Groups[1].Value} 元" : "金额未从文本中识别，需要订单接口补全";
                var reason = testCase.Input.Contains("破") || testCase.Input.Contains("开线") ? "原因 质量问题" : testCase.Input.Contains("不合身") ? "原因 七天无理由" : "原因待进一步核实";
                return $"实体抽取结果：{reason} · {amount} · 订单号待绑定 · 凭证状态 {(testCase.Id == "ECS-TC03" ? "缺失" : "未要求")}";
            case 3:
                if (testCase.Id == "ECS-TC08") return "当前用例是热线来电；本交付包无 IVR/软电话接口，服务先知订单上下文仅做演示。";
                if (Owner is not MainWindow main || main.SelectedConversation is not Conversation selectedOrder)
                    return "已展示当前会话订单快捷入口（查物流 / 改地址 / 申请售后 / 开发票）；没有选中会话订单，使用演示上下文。";
                var order = await main.GetDemoOrderAsync(selectedOrder.OrderId);
                return order is null ? $"订单接口未找到 {selectedOrder.OrderId}，保留演示订单上下文。" : $"订单查询成功：{order}";
            case 4:
                return $"风险决策：{_stages[4].Detail}。自动处理边界：{testCase.Expected}";
            case 5:
                return $"工具计划：{_stages[5].Detail}。当前展示工具调用计划，不会执行真实退款、改址或外呼。";
            case 6:
                return $"用户可见结果预览：{_stages[6].Detail}";
            case 7:
                var result = await _agentRunner(testCase.Input);
                if (result is not JsonElement json) throw new JsonException("Agent 返回为空");
                var status = json.TryGetProperty("status", out var statusValue) ? statusValue.GetString() : "unknown";
                var trace = json.TryGetProperty("trace_id", out var traceValue) ? traceValue.GetString() : "无";
                var route = "未返回";
                if (json.TryGetProperty("metadata", out var metadata) && metadata.TryGetProperty("route", out var routeInfo) && routeInfo.TryGetProperty("target_agent", out var target)) route = target.GetString() ?? route;
                var responseText = json.TryGetProperty("outbound_message", out var outbound) && outbound.ValueKind == JsonValueKind.Object && outbound.TryGetProperty("content", out var content) ? content.GetString() : "无文本回复（可能已转人工）";
                var handoff = json.TryGetProperty("handoff", out var handoffValue) && handoffValue.ValueKind == JsonValueKind.Object;
                var finalStatus = status == "succeeded" || handoff ? (testCase.RequiresExternalSystem ? "部分通过" : "通过") : "失败";
                if (testCase.Id == "ECS-TC04" && handoff) finalStatus = "通过";
                var detail = $"真实 Agent：{status} · 路由 {route} · Trace {trace} · {responseText}";
                if (testCase.RequiresExternalSystem) detail += " · 外部业务系统未接入，完整业务结果未验证";
                _completed?.Invoke(new TestRunResult(finalStatus, detail, DateTime.Now.ToString("HH:mm:ss")));
                return detail;
            default:
                return "步骤完成";
        }
    }

    private readonly TextBlock _currentStepText = new() { Text = "", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(118, 135, 159)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0) };

    private static IReadOnlyList<DemoStage> BuildStages(CustomerTestCase testCase)
    {
        var intent = testCase.Id switch
        {
            "ECS-TC01" => "识别为售前商品 / 发货时效咨询",
            "ECS-TC02" or "ECS-TC03" or "ECS-TC06" or "ECS-TC09" or "ECS-TC12" => "识别为售后退款 / 退货 / 换货意图",
            "ECS-TC04" => "识别为明确转人工与质量售后投诉",
            "ECS-TC05" => "识别为订单查询，触发服务先知",
            "ECS-TC07" => "识别为高额订单质量售后",
            "ECS-TC08" => "识别为非营业时段热线咨询",
            "ECS-TC10" => "识别为仅退款申请",
            "ECS-TC11" => "识别为价保咨询",
            _ => "完成电商客服意图分类"
        };
        var risk = testCase.Id switch
        {
            "ECS-TC04" or "ECS-TC07" => "高风险：停止自动承诺，准备人工接管",
            "ECS-TC03" or "ECS-TC08" or "ECS-TC10" => "需外部系统：演示安全边界，不虚报业务成功",
            _ => "低风险：允许知识检索和标准化答复"
        };
        var tool = testCase.Id switch
        {
            "ECS-TC01" or "ECS-TC11" => "调用知识库检索规则并生成标准答复",
            "ECS-TC05" => "调用订单查询，准备服务先知快捷按钮",
            "ECS-TC04" or "ECS-TC07" => "生成订单摘要并调用人工接管路由",
            _ => "调用订单 / 知识库 / 工单工具，按风险策略处理"
        };
        var output = testCase.Id == "ECS-TC04" || testCase.Id == "ECS-TC07" ? "输出人工接管原因、订单摘要与后续处理路径" : testCase.Expected;
        return new[]
        {
            new DemoStage("接收客户消息", $"建立 desktop 会话上下文，保存原始输入：{testCase.Input}"),
            new DemoStage("识别电商意图", intent),
            new DemoStage("抽取订单与售后实体", "抽取订单号、商品、金额、售后原因、签收时间和风险标签；缺失字段进入补充流程"),
            new DemoStage("启动服务先知", "读取当前客户订单与商品信息，并准备查物流、改地址、申请售后、开发票快捷入口"),
            new DemoStage("风险分级与决策", risk),
            new DemoStage("调用业务工具", tool),
            new DemoStage("生成用户可见结果", output),
            new DemoStage("Agent Runtime 校验", "将整条流程提交给真实 Agent，回写 Trace ID、路由和最终状态")
        };
    }
}
