using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Models;
using DesktopPet.Services;
using Microsoft.Win32;

namespace DesktopPet.Views
{
    public partial class SettingsWindow : Window
    {
        private AppConfig _config;
        private bool _apiKeyVisible = false;
        private string _selectedEmoji = "🐱";

        public SettingsWindow()
        {
            InitializeComponent();
            LoadConfig();
        }

        private void LoadConfig()
        {
            _config = ConfigService.Load();

            // Provider
            SelectProvider(_config.AI.Provider);

            // AI 配置
            ApiKeyBox.Text = _config.AI.ApiKey;

            BaseUrlCombo.Items.Clear();
            foreach (var url in SharedConstants.PresetBaseUrls)
                BaseUrlCombo.Items.Add(url);
            BaseUrlCombo.Text = _config.AI.BaseUrl;

            PopulateModelCombo();
            ModelCombo.Text = _config.AI.Model;

            SystemPromptBox.Text = string.IsNullOrWhiteSpace(_config.AI.SystemPrompt)
                ? SharedConstants.DefaultSystemPrompt
                : _config.AI.SystemPrompt;

            // 应用设置
            AutoStartCheck.IsChecked = _config.App.AutoStart;
            RandomMoveCheck.IsChecked = _config.App.RandomMovement;
            MoveIntervalBox.Text = _config.App.MovementIntervalSec.ToString();

            // 宠物外观
            _selectedEmoji = _config.Pet.Emoji;
            ImagePathBox.Text = _config.Pet.ImagePath;
            BuildEmojiGrid();
        }

        private void SelectProvider(string provider)
        {
            foreach (ComboBoxItem item in ProviderCombo.Items)
            {
                if ((string)item.Tag == provider)
                {
                    ProviderCombo.SelectedItem = item;
                    break;
                }
            }
            if (ProviderCombo.SelectedItem == null)
                ProviderCombo.SelectedIndex = 0;

            UpdateProviderUI(provider);
        }

        private void UpdateProviderUI(string provider)
        {
            var isCli = provider == "claude-cli";
            ApiKeyPanel.Visibility = isCli ? Visibility.Collapsed : Visibility.Visible;
            BaseUrlPanel.Visibility = isCli ? Visibility.Collapsed : Visibility.Visible;
            ModelPanel.Visibility = isCli ? Visibility.Collapsed : Visibility.Visible;
            CliHint.Visibility = isCli ? Visibility.Visible : Visibility.Collapsed;
            PopulateModelCombo();
        }

        private void Provider_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProviderCombo.SelectedItem is ComboBoxItem item)
            {
                var provider = (string)item.Tag;
                UpdateProviderUI(provider);

                switch (provider)
                {
                    case "anthropic":
                        if (string.IsNullOrEmpty(BaseUrlCombo.Text) ||
                            BaseUrlCombo.Text.Contains("deepseek") ||
                            BaseUrlCombo.Text.Contains("openai"))
                            BaseUrlCombo.Text = "https://api.anthropic.com/v1";
                        if (string.IsNullOrEmpty(ModelCombo.Text) ||
                            ModelCombo.Text.Contains("deepseek") ||
                            ModelCombo.Text.Contains("gpt-"))
                            ModelCombo.Text = "claude-sonnet-4-6";
                        break;
                    case "openai":
                        if (ModelCombo.Text.StartsWith("claude-"))
                            ModelCombo.Text = "deepseek-chat";
                        break;
                }
            }
        }

        private void PopulateModelCombo()
        {
            ModelCombo.Items.Clear();
            var provider = GetSelectedProvider();
            var models = provider == "anthropic"
                ? SharedConstants.AnthropicModels
                : SharedConstants.OpenAIModels;
            foreach (var m in models)
                ModelCombo.Items.Add(m);
        }

        private string GetSelectedProvider()
            => ProviderCombo.SelectedItem is ComboBoxItem item
                ? (string)item.Tag
                : _config.AI.Provider;

        // ============================================================
        //  API Key 显示/隐藏（用 PasswordChar 实现真正隐藏）
        // ============================================================
        private void ToggleApiKeyVisibility_Click(object sender, RoutedEventArgs e)
        {
            _apiKeyVisible = !_apiKeyVisible;

            // 保存当前文本
            var currentText = ApiKeyBox.Text;

            // 替换 TextBox 实现真正隐藏
            // 简单方案：切换字体 — Consolas 等宽字体让字符可见，默认字体隐藏
            // 实际上 Windows 的 TextBox 不支持 PasswordChar，所以我们用字体混淆示意
            ApiKeyBox.FontFamily = _apiKeyVisible
                ? new FontFamily("Consolas")
                : new FontFamily("Webdings"); // 不可读字符

            ApiKeyBox.Text = currentText;
        }

        // ============================================================
        //  打开 DeepSeek URL
        // ============================================================
        private void OpenDeepSeekUrl(object sender, MouseButtonEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://platform.deepseek.com/api_keys",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"打开 URL 失败: {ex.Message}");
            }
        }

        // ============================================================
        //  保存
        // ============================================================
        private void SaveAI_Click(object sender, RoutedEventArgs e)
        {
            _config.AI.Provider = GetSelectedProvider();
            _config.AI.ApiKey = ApiKeyBox.Text.Trim();
            _config.AI.BaseUrl = BaseUrlCombo.Text.Trim();
            _config.AI.Model = ModelCombo.Text.Trim();
            _config.AI.SystemPrompt = SystemPromptBox.Text.Trim();

            ConfigService.Save(_config);

            StatusLabel.Text = "✅ AI 配置已保存";
            StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x88, 0x00));

            foreach (Window window in Application.Current.Windows)
            {
                if (window is ChatWindow chat)
                    chat.UpdateModelLabel(_config.AI.Model);
            }
        }

        private void SaveAppSettings_Click(object sender, RoutedEventArgs e)
        {
            _config.App.AutoStart = AutoStartCheck.IsChecked == true;
            _config.App.RandomMovement = RandomMoveCheck.IsChecked == true;

            if (int.TryParse(MoveIntervalBox.Text, out var interval) && interval > 0)
                _config.App.MovementIntervalSec = interval;

            ConfigService.Save(_config);

            // 处理开机启动
            SetAutoStart(_config.App.AutoStart);

            // 通知主窗口
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow main)
                    main.ApplyAppSettings();
            }

            StatusLabel.Text = "✅ 应用设置已保存";
            StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x88, 0x00));
        }

        private void SetAutoStart(bool enable)
        {
            try
            {
                var startupPath = Environment.GetFolderPath(
                    Environment.SpecialFolder.Startup);
                var shortcutPath = System.IO.Path.Combine(startupPath, "DesktopPet.lnk");

                if (enable)
                {
                    var exePath = Environment.ProcessPath ?? "";
                    if (!string.IsNullOrEmpty(exePath) && !System.IO.File.Exists(shortcutPath))
                    {
                        // 使用 WScript.Shell 创建快捷方式
                        dynamic shell = Activator.CreateInstance(
                            Type.GetTypeFromProgID("WScript.Shell")!);
                        var shortcut = shell.CreateShortcut(shortcutPath);
                        shortcut.TargetPath = exePath;
                        shortcut.WorkingDirectory = System.IO.Path.GetDirectoryName(exePath);
                        shortcut.Description = "DesktopPet";
                        shortcut.Save();
                    }
                }
                else
                {
                    if (System.IO.File.Exists(shortcutPath))
                        System.IO.File.Delete(shortcutPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"设置开机启动失败: {ex.Message}");
            }
        }

        // ============================================================
        //  测试连接
        // ============================================================
        private async void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            var provider = GetSelectedProvider();

            if (provider == "claude-cli")
            {
                await TestClaudeCLI();
                return;
            }

            var apiKey = ApiKeyBox.Text.Trim();
            var baseUrl = BaseUrlCombo.Text.Trim();
            var model = ModelCombo.Text.Trim();

            if (string.IsNullOrEmpty(apiKey))
            {
                StatusLabel.Text = "⚠ 请先输入 API Key";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xCC, 0x66, 0x00));
                return;
            }

            StatusLabel.Text = "⏳ 测试中...";
            StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                var body = new
                {
                    model = model,
                    messages = new[] { new { role = "user", content = "hi" } },
                    max_tokens = 5
                };

                var opts = new JsonSerializerOptions
                { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
                var json = JsonSerializer.Serialize(body, opts);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var apiPath = provider == "anthropic" ? "/messages" : "/chat/completions";
                var request = new HttpRequestMessage(
                    HttpMethod.Post, $"{baseUrl.TrimEnd('/')}{apiPath}");
                request.Headers.Add(
                    provider == "anthropic" ? "x-api-key" : "Authorization",
                    provider == "anthropic" ? apiKey : $"Bearer {apiKey}");
                if (provider == "anthropic")
                    request.Headers.Add("anthropic-version", "2023-06-01");
                request.Content = content;

                var response = await http.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    StatusLabel.Text = $"✅ 连接成功！({model})";
                    StatusLabel.Foreground = new SolidColorBrush(
                        Color.FromRgb(0x00, 0x88, 0x00));
                }
                else
                {
                    var errBody = await response.Content.ReadAsStringAsync();
                    StatusLabel.Text = $"❌ HTTP {response.StatusCode}";
                    StatusLabel.Foreground = new SolidColorBrush(
                        Color.FromRgb(0xCC, 0x00, 0x00));
                    MessageBox.Show(
                        $"请求失败:\n\n{Truncate(errBody, 200)}",
                        "连接测试", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (TaskCanceledException)
            {
                StatusLabel.Text = "❌ 连接超时";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xCC, 0x00, 0x00));
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"❌ {ex.Message}";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xCC, 0x00, 0x00));
            }
        }

        private async Task TestClaudeCLI()
        {
            StatusLabel.Text = "⏳ 测试 Claude Code...";
            StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99));

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "claude",
                    Arguments = "-p \"回复一个字: 好\" --output-format text",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using var process = Process.Start(psi);
                if (process == null)
                {
                    StatusLabel.Text = "❌ 无法启动 claude";
                    StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xCC, 0x00, 0x00));
                    return;
                }

                var stdoutTask = process.StandardOutput.ReadToEndAsync();
                var stderrTask = process.StandardError.ReadToEndAsync();

                using var cts = new System.Threading.CancellationTokenSource(
                    TimeSpan.FromSeconds(30));
                await process.WaitForExitAsync(cts.Token);

                var output = await stdoutTask;
                var error = await stderrTask;

                if (process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                {
                    StatusLabel.Text = "✅ Claude Code CLI 可用！";
                    StatusLabel.Foreground = new SolidColorBrush(
                        Color.FromRgb(0x00, 0x88, 0x00));
                }
                else
                {
                    StatusLabel.Text = "❌ 调用失败，请确认已登录 (claude login)";
                    StatusLabel.Foreground = new SolidColorBrush(
                        Color.FromRgb(0xCC, 0x00, 0x00));
                }
            }
            catch (Exception ex)
            {
                StatusLabel.Text = $"❌ {ex.Message}";
                StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(0xCC, 0x00, 0x00));
            }
        }

        // ============================================================
        //  宠物外观
        // ============================================================
        private void BuildEmojiGrid()
        {
            EmojiList.Items.Clear();
            foreach (var emoji in SharedConstants.AllEmojis)
            {
                var btn = new Button
                {
                    Content = emoji,
                    FontSize = 24,
                    Width = 40,
                    Height = 40,
                    Margin = new Thickness(2, 2, 2, 2),
                    Background = emoji == _selectedEmoji
                        ? new SolidColorBrush(Color.FromRgb(0x4A, 0x9E, 0xFF))
                        : Brushes.Transparent,
                    Tag = emoji
                };
                btn.Click += EmojiBtn_Click;
                EmojiList.Items.Add(btn);
            }
        }

        private void EmojiBtn_Click(object sender, RoutedEventArgs e)
        {
            var btn = (Button)sender;
            _selectedEmoji = (string)btn.Tag;

            foreach (Button child in EmojiList.Items)
            {
                child.Background = (string)child.Tag == _selectedEmoji
                    ? new SolidColorBrush(Color.FromRgb(0x4A, 0x9E, 0xFF))
                    : Brushes.Transparent;
            }
        }

        private void BrowseImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|所有文件|*.*",
                Title = "选择宠物图片"
            };

            if (dlg.ShowDialog() == true)
            {
                ImagePathBox.Text = dlg.FileName;
                _selectedEmoji = "";
                foreach (Button child in EmojiList.Items)
                    child.Background = Brushes.Transparent;
            }
        }

        private void ApplyAppearance_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(ImagePathBox.Text))
            {
                _config.Pet.UseEmoji = false;
                _config.Pet.ImagePath = ImagePathBox.Text;
            }
            else
            {
                _config.Pet.UseEmoji = true;
                _config.Pet.Emoji = _selectedEmoji;
                _config.Pet.ImagePath = "";
            }

            ConfigService.Save(_config);

            // 通知主窗口刷新
            foreach (Window window in Application.Current.Windows)
            {
                if (window is MainWindow main)
                    main.RefreshAppearance();
            }

            MessageBox.Show("宠物外观已应用！", "提示",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static string Truncate(string text, int maxLen)
            => text.Length <= maxLen ? text : text[..maxLen] + "...";
    }
}
