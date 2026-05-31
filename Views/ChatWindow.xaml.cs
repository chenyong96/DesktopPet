using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.Views
{
    public partial class ChatWindow : Window
    {
        private readonly AIService _ai = new();
        private CancellationTokenSource? _cts;
        private bool _isReallyClosing = false;
        private bool _loaded = false;

        public ChatWindow()
        {
            InitializeComponent();
            var config = ConfigService.Load();
            ModelNameLabel.Text = config.AI.Model;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;

            // 恢复历史记录
            var config = ConfigService.Load();
            if (config.ChatHistory != null && config.ChatHistory.Count > 0)
            {
                foreach (var msg in config.ChatHistory)
                    AddBubble(msg.Role, msg.Content, msg.IsUser, msg.Timestamp);

                AddBubble("系统", "--- 以上是上次的聊天记录 ---", false, DateTime.Now.ToString("HH:mm"));
            }
            else
            {
                AddBubble("宠物", "你好！我是你的桌面宠物助手 🐱\n有什么想聊的？", false, DateTime.Now.ToString("HH:mm"));
            }

            MessageInput.Focus();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isReallyClosing || Application.Current == null)
            {
                // 取消进行中的请求
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;

                // 保存聊天记录
                SaveHistory();
                return;
            }
            e.Cancel = true;
            this.Hide();
        }

        public void ForceClose()
        {
            _isReallyClosing = true;
            this.Close();
        }

        public void UpdateModelLabel(string modelName)
        {
            ModelNameLabel.Text = modelName;
        }

        // ============================================================
        //  输入处理
        // ============================================================
        private async void MessageInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (Keyboard.IsKeyDown(Key.LeftShift) ||
                    Keyboard.IsKeyDown(Key.RightShift))
                    return;

                e.Handled = true;
                await SendMessage();
            }
        }

        private async void SendBtn_Click(object sender, RoutedEventArgs e)
        {
            await SendMessage();
        }

        // ============================================================
        //  发送消息
        // ============================================================
        private async Task SendMessage()
        {
            var msg = MessageInput.Text.Trim();
            if (string.IsNullOrEmpty(msg)) return;

            AddBubble("我", msg, true, DateTime.Now.ToString("HH:mm"));
            MessageInput.Clear();
            SendBtn.IsEnabled = false;
            SendBtn.Content = "...";

            // 占位
            var placeholder = CreateBubble("宠物", "正在思考...", false, "HH:mm");
            var placeholderIdx = MessagePanel.Children.Count;
            MessagePanel.Children.Add(placeholder);
            ScrollToEnd();

            // 创建取消令牌
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            try
            {
                _ai.ReloadConfig();
                var reply = await _ai.ChatAsync(msg, null, ct);

                if (ct.IsCancellationRequested) return;

                ReplaceBubble(placeholderIdx,
                    CreateBubble("宠物", reply, false, "HH:mm"));
            }
            catch (OperationCanceledException)
            {
                ReplaceBubble(placeholderIdx,
                    CreateBubble("系统", "⏸ 已取消", false, "HH:mm"));
            }
            catch (Exception ex)
            {
                ReplaceBubble(placeholderIdx,
                    CreateBubble("系统", $"❌ {ex.Message}", false, "HH:mm"));
            }
            finally
            {
                if (!ct.IsCancellationRequested)
                {
                    SendBtn.IsEnabled = true;
                    SendBtn.Content = "发送";
                    MessageInput.Focus();
                }
                ScrollToEnd();
                SaveHistory();
            }
        }

        // ============================================================
        //  聊天气泡
        // ============================================================
        private void AddBubble(string role, string text, bool isUser, string timestamp)
        {
            MessagePanel.Children.Add(CreateBubble(role, text, isUser, timestamp));
        }

        private void ReplaceBubble(int index, FrameworkElement bubble)
        {
            if (index < 0 || index >= MessagePanel.Children.Count) return;
            try
            {
                MessagePanel.Children.RemoveAt(index);
                MessagePanel.Children.Insert(index, bubble);
            }
            catch { /* UI 可能已释放 */ }
        }

        private static FrameworkElement CreateBubble(
            string role, string text, bool isUser, string timestamp)
        {
            var nameBlock = new TextBlock
            {
                Text = role,
                FontSize = 10,
                Foreground = new SolidColorBrush(Color.FromRgb(0x99, 0x99, 0x99)),
                Margin = new Thickness(isUser ? 0 : 16, 0, isUser ? 16 : 0, 0),
                HorizontalAlignment = isUser ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            var textBlock = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                LineHeight = 22,
                Foreground = isUser
                    ? Brushes.White
                    : new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33))
            };

            var bubble = new Border
            {
                Background = isUser
                    ? new SolidColorBrush(Color.FromRgb(0x4A, 0x9E, 0xFF))
                    : new SolidColorBrush(Color.FromRgb(0xF0, 0xF0, 0xF0)),
                CornerRadius = isUser
                    ? new CornerRadius(14, 4, 14, 14)
                    : new CornerRadius(4, 14, 14, 14),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(
                    isUser ? 60 : 8, 2, isUser ? 8 : 60, 2),
                HorizontalAlignment = isUser
                    ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                MaxWidth = SharedConstants.ChatBubbleMaxWidth,
                Child = textBlock
            };

            var timeBlock = new TextBlock
            {
                Text = timestamp,
                FontSize = 9,
                Foreground = new SolidColorBrush(Color.FromRgb(0xBB, 0xBB, 0xBB)),
                Margin = new Thickness(isUser ? 0 : 16, 0, isUser ? 16 : 0, 4),
                HorizontalAlignment = isUser
                    ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };

            var container = new StackPanel
            { Margin = new Thickness(0, 2, 0, 2) };
            container.Children.Add(nameBlock);
            container.Children.Add(bubble);
            container.Children.Add(timeBlock);

            return container;
        }

        // ============================================================
        //  聊天记录持久化
        // ============================================================
        private void SaveHistory()
        {
            try
            {
                var config = ConfigService.Load();
                var history = new List<ChatMessage>();

                foreach (FrameworkElement child in MessagePanel.Children)
                {
                    if (child is StackPanel sp && sp.Children.Count >= 3)
                    {
                        var nameBlock = sp.Children[0] as TextBlock;
                        var contentBlock = (sp.Children[1] as Border)?.Child as TextBlock;
                        var timeBlock = sp.Children[2] as TextBlock;

                        if (nameBlock != null && contentBlock != null)
                        {
                            var role = nameBlock.Text;
                            if (role == "系统" || role == "宠物") continue;

                            history.Add(new ChatMessage
                            {
                                Role = role,
                                Content = contentBlock.Text,
                                Timestamp = timeBlock?.Text ?? "",
                                IsUser = role == "我"
                            });

                            // 只保留最近50条
                            if (history.Count > 50)
                                history.RemoveAt(0);
                        }
                    }
                }

                config.ChatHistory = history;
                ConfigService.Save(config);
            }
            catch { /* 不阻止正常操作 */ }
        }

        // ============================================================
        //  辅助
        // ============================================================
        private void ScrollToEnd()
        {
            try
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        if (this.IsVisible)
                            MessageScroller?.ScrollToEnd();
                    }
                    catch { }
                }), System.Windows.Threading.DispatcherPriority.Background);
            }
            catch { }
        }
    }
}
