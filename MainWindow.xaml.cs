using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using DesktopPet.Models;
using DesktopPet.Services;
using DesktopPet.Views;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace DesktopPet
{
    public partial class MainWindow : Window
    {
        private ChatWindow? _chatWindow;
        private SettingsWindow? _settingsWindow;
        private AppConfig _config;
        private WinForms.NotifyIcon? _trayIcon;
        private System.Windows.Threading.DispatcherTimer? _clickTimer;
        private bool _waitingForDoubleClick = false;

        // 定时器
        private System.Windows.Threading.DispatcherTimer? _moveTimer;
        private System.Windows.Threading.DispatcherTimer? _mouseAttractTimer;
        private System.Windows.Threading.DispatcherTimer? _idleTimer;
        private readonly Random _rng = new();

        // 动画状态
        private DoubleAnimation? _activeScaleAnimX, _activeScaleAnimY;
        private bool _isSleeping = false;
        private System.Windows.Threading.DispatcherTimer? _rainbowTimer;
        private DateTime _lastInteraction;
        private bool _isFlipped = false;

        // 彩虹颜色
        private static readonly System.Windows.Media.Color[] RainbowColors = {
            Color.FromRgb(0xFF,0x00,0x00), Color.FromRgb(0xFF,0x7F,0x00),
            Color.FromRgb(0xFF,0xFF,0x00), Color.FromRgb(0x00,0xFF,0x00),
            Color.FromRgb(0x00,0x00,0xFF), Color.FromRgb(0x4B,0x00,0x82),
            Color.FromRgb(0x94,0x00,0xD3)
        };

        public MainWindow()
        {
            InitializeComponent();
            _config = ConfigService.Load();
            PositionAtBottomRight();
            LoadPetAppearance();
            StartIdleAnimation();
            BuildEmojiGrid();
            SetupSystemTray();
            ApplyAppSettings();
            _lastInteraction = DateTime.Now;
        }

        // ============================================================
        //  系统托盘
        // ============================================================
        private void SetupSystemTray()
        {
            _trayIcon = new WinForms.NotifyIcon { Text = "DesktopPet", Visible = true };
            try
            {
                var iconPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, "Assets", "pet.ico");
                _trayIcon.Icon = System.IO.File.Exists(iconPath)
                    ? new System.Drawing.Icon(iconPath)
                    : System.Drawing.SystemIcons.Application;
            }
            catch { _trayIcon.Icon = System.Drawing.SystemIcons.Application; }

            var trayMenu = new WinForms.ContextMenuStrip();
            trayMenu.Items.Add("显示宠物", null, (s, e) => { Show(); Activate(); });
            trayMenu.Items.Add("AI 聊天", null, (s, e) => OpenChat());
            trayMenu.Items.Add("设置", null, (s, e) => OpenSettings());
            trayMenu.Items.Add(new WinForms.ToolStripSeparator());
            trayMenu.Items.Add("退出", null, (s, e) => Shutdown());
            _trayIcon.ContextMenuStrip = trayMenu;
            _trayIcon.DoubleClick += (s, e) => { Show(); Activate(); };
        }

        private void Shutdown()
        {
            _chatWindow?.ForceClose(); _chatWindow = null;
            _settingsWindow?.Close(); _settingsWindow = null;
            _trayIcon?.Dispose();
            Application.Current.Shutdown();
        }

        // ============================================================
        //  位置 & 移动
        // ============================================================
        private void PositionAtBottomRight()
        {
            var wa = SystemParameters.WorkArea;
            Left = wa.Right - Width - SharedConstants.WindowMargin;
            Top = wa.Bottom - Height - SharedConstants.WindowMargin;
        }

        public void ApplyAppSettings()
        {
            _config = ConfigService.Load();

            // 随机移动
            if (_config.App.RandomMovement)
            {
                _moveTimer ??= new System.Windows.Threading.DispatcherTimer();
                _moveTimer.Interval = TimeSpan.FromSeconds(Math.Max(3, _config.App.MovementIntervalSec));
                _moveTimer.Tick -= MoveTimer_Tick;
                _moveTimer.Tick += MoveTimer_Tick;
                _moveTimer.Start();
            }
            else { _moveTimer?.Stop(); _moveTimer = null; }

            // 鼠标吸引
            if (_config.App.MouseAttraction)
            {
                _mouseAttractTimer ??= new System.Windows.Threading.DispatcherTimer();
                _mouseAttractTimer.Interval = TimeSpan.FromMilliseconds(200);
                _mouseAttractTimer.Tick -= MouseAttract_Tick;
                _mouseAttractTimer.Tick += MouseAttract_Tick;
                _mouseAttractTimer.Start();
            }
            else { _mouseAttractTimer?.Stop(); _mouseAttractTimer = null; }

            // 自动睡觉检测
            if (_config.App.AutoSleep)
            {
                _idleTimer ??= new System.Windows.Threading.DispatcherTimer();
                _idleTimer.Interval = TimeSpan.FromSeconds(30);
                _idleTimer.Tick -= IdleTimer_Tick;
                _idleTimer.Tick += IdleTimer_Tick;
                _idleTimer.Start();
            }
            else
            {
                _idleTimer?.Stop(); _idleTimer = null;
                if (_isSleeping) WakeUp();
            }
        }

        public void RefreshAppearance()
        {
            _config = ConfigService.Load();
            LoadPetAppearance();
            AnimateBounce();
        }

        // ============================================================
        //  随机移动（带边缘弹跳）
        // ============================================================
        private void MoveTimer_Tick(object? s, EventArgs e)
        {
            if (_isSleeping) return;
            MoveToRandomPosition();
        }

        private void MoveToRandomPosition()
        {
            var wa = SystemParameters.WorkArea;
            var margin = SharedConstants.WindowMargin;

            // 边缘弹跳：如果当前在边缘，向反方向移动
            var currentX = (int)Left;
            var currentY = (int)Top;
            var targetX = _rng.Next(margin, Math.Max(margin + 1, (int)(wa.Width - Width - margin)));
            var targetY = _rng.Next(margin, Math.Max(margin + 1, (int)(wa.Height - Height - margin)));

            if (_config.App.EdgeBounce)
            {
                if (currentX <= margin + 5) targetX = _rng.Next(100, Math.Max(101, (int)(wa.Width - Width - margin)));
                if (currentX >= wa.Width - Width - margin - 5) targetX = _rng.Next(margin, Math.Max(margin + 1, (int)(wa.Width - Width - margin - 100)));
                if (currentY <= margin + 5) targetY = _rng.Next(100, Math.Max(101, (int)(wa.Height - Height - margin)));
                if (currentY >= wa.Height - Height - margin - 5) targetY = _rng.Next(margin, Math.Max(margin + 1, (int)(wa.Height - Height - margin - 100)));
            }

            var dur = 800 + _rng.Next(400);
            var eaX = new DoubleAnimation
            {
                To = targetX, Duration = TimeSpan.FromMilliseconds(dur),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            var eaY = new DoubleAnimation
            {
                To = targetY, Duration = TimeSpan.FromMilliseconds(dur),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };

            BeginAnimation(LeftProperty, eaX);
            BeginAnimation(TopProperty, eaY);
        }

        // ============================================================
        //  鼠标吸引
        // ============================================================
        private void MouseAttract_Tick(object? s, EventArgs e)
        {
            if (_isSleeping) return;

            System.Drawing.Point mousePos = default;
            try { Win32.GetCursorPos(out mousePos); }
            catch { return; }

            var petCenterX = Left + Width / 2;
            var petCenterY = Top + Height / 2;
            var dx = mousePos.X - petCenterX;
            var dy = mousePos.Y - petCenterY;
            var dist = Math.Sqrt(dx * dx + dy * dy);

            const int attractRadius = 250;
            const int repelRadius = 50;
            const double moveStep = 6;

            if (dist < attractRadius)
            {
                if (dist < repelRadius)
                {
                    // 太近了，后退
                    var normX = dx / dist;
                    var normY = dy / dist;
                    AnimateMove(Left - normX * moveStep * 3, Top - normY * moveStep * 3, 150);
                }
                else
                {
                    // 吸引靠近
                    var normX = dx / dist;
                    var normY = dy / dist;
                    AnimateMove(Left + normX * moveStep, Top + normY * moveStep, 150);
                }
            }
        }

        private void AnimateMove(double toX, double toY, int durationMs)
        {
            var wa = SystemParameters.WorkArea;
            toX = Math.Max(0, Math.Min(toX, wa.Width - Width));
            toY = Math.Max(0, Math.Min(toY, wa.Height - Height));

            var ax = new DoubleAnimation
            {
                To = toX, Duration = TimeSpan.FromMilliseconds(durationMs),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            var ay = new DoubleAnimation
            {
                To = toY, Duration = TimeSpan.FromMilliseconds(durationMs),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };

            BeginAnimation(LeftProperty, ax);
            BeginAnimation(TopProperty, ay);
        }

        // ============================================================
        //  自动睡觉
        // ============================================================
        private void IdleTimer_Tick(object? s, EventArgs e)
        {
            if (_isSleeping) return;
            var idleSec = (DateTime.Now - _lastInteraction).TotalSeconds;
            if (idleSec >= 120) // 2分钟无操作
                GoToSleep();
        }

        private void GoToSleep()
        {
            if (_isSleeping) return;
            _isSleeping = true;
            _moveTimer?.Stop();

            var element = GetActiveElement();
            var fadeAnim = new DoubleAnimation
            {
                To = 0.4, Duration = TimeSpan.FromSeconds(2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            element.BeginAnimation(OpacityProperty, fadeAnim);

            var sg = GetScaleTransform(element);
            var scaleAnim = new DoubleAnimation
            {
                To = 0.7, Duration = TimeSpan.FromSeconds(2),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            sg.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
        }

        private void WakeUp()
        {
            _isSleeping = false;
            _lastInteraction = DateTime.Now;

            var element = GetActiveElement();
            element.BeginAnimation(OpacityProperty, null);
            element.Opacity = 1.0;

            var sg = GetScaleTransform(element);
            sg.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            sg.ScaleX = 1;
            sg.ScaleY = 1;

            _moveTimer?.Start();
            AnimateBounce();
        }

        // ============================================================
        //  鼠标事件
        // ============================================================
        private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _lastInteraction = DateTime.Now;
            if (_isSleeping) { WakeUp(); return; }

            if (e.ClickCount == 2)
            {
                _waitingForDoubleClick = false;
                _clickTimer?.Stop();
                StartleThenChat();
                e.Handled = true;
                return;
            }

            if (_waitingForDoubleClick) return;
            _waitingForDoubleClick = true;

            _clickTimer = new System.Windows.Threading.DispatcherTimer
            { Interval = TimeSpan.FromMilliseconds(SharedConstants.DoubleClickDelayMs) };
            _clickTimer.Tick += (s, args) =>
            {
                _clickTimer.Stop();
                if (_waitingForDoubleClick)
                {
                    _waitingForDoubleClick = false;
                    _moveTimer?.Stop();
                    try { DragMove(); } catch { }
                    _moveTimer?.Start();
                }
            };
            _clickTimer.Start();
        }

        private void Grid_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            _lastInteraction = DateTime.Now;
            if (_isSleeping) WakeUp();
        }

        private void Grid_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (PetContextMenu.IsOpen) PetContextMenu.IsOpen = false;
        }

        private void ContextMenu_Closed(object sender, RoutedEventArgs e) { }

        // ============================================================
        //  右键菜单 — 交互设置子菜单
        // ============================================================
        private void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            _lastInteraction = DateTime.Now;
            if (_isSleeping) WakeUp();

            var config = ConfigService.Load();

            // 模型子菜单
            ModelSubMenu.Items.Clear();
            foreach (var model in SharedConstants.RightClickModels)
            {
                var item = new MenuItem
                {
                    Header = model == config.AI.Model ? $"✔ {model}" : $"    {model}",
                    Tag = model
                };
                item.Click += SwitchModel_Click;
                ModelSubMenu.Items.Add(item);
            }
            if (Array.IndexOf(SharedConstants.RightClickModels, config.AI.Model) < 0
                && !string.IsNullOrEmpty(config.AI.Model))
            {
                ModelSubMenu.Items.Add(new Separator());
                var ci = new MenuItem { Header = $"✔ {config.AI.Model}（当前）", Tag = config.AI.Model };
                ci.Click += SwitchModel_Click;
                ModelSubMenu.Items.Add(ci);
            }
            ModelSubMenu.Items.Add(new Separator());
            var setItem = new MenuItem { Header = "⚙️ 自定义更多..." };
            setItem.Click += (s, args) => OpenSettings();
            ModelSubMenu.Items.Add(setItem);

            // 交互设置子菜单
            BuildInteractionMenu();
        }

        private void BuildInteractionMenu()
        {
            var config = ConfigService.Load();
            InteractionMenu.Items.Clear();

            // -- 开关类 --
            var randomMoveItem = new MenuItem
            {
                Header = config.App.RandomMovement ? "✔ 🚶 随机移动" : "    🚶 随机移动",
                Tag = "random"
            };
            randomMoveItem.Click += ToggleAnim_Click;
            InteractionMenu.Items.Add(randomMoveItem);

            var attractItem = new MenuItem
            {
                Header = config.App.MouseAttraction ? "✔ 🧲 鼠标吸引" : "    🧲 鼠标吸引",
                Tag = "attract"
            };
            attractItem.Click += ToggleAnim_Click;
            InteractionMenu.Items.Add(attractItem);

            var edgeBounceItem = new MenuItem
            {
                Header = config.App.EdgeBounce ? "✔ 🏓 边缘弹跳" : "    🏓 边缘弹跳",
                Tag = "edge"
            };
            edgeBounceItem.Click += ToggleAnim_Click;
            InteractionMenu.Items.Add(edgeBounceItem);

            var autoSleepItem = new MenuItem
            {
                Header = config.App.AutoSleep ? "✔ 😴 自动睡觉" : "    😴 自动睡觉",
                Tag = "sleep"
            };
            autoSleepItem.Click += ToggleAnim_Click;
            InteractionMenu.Items.Add(autoSleepItem);

            InteractionMenu.Items.Add(new Separator());

            // -- 一次性触发 --
            AddTriggerItem("🤸 跳跃", DoJump);
            AddTriggerItem("🤪 摇晃脑袋", DoShake);
            AddTriggerItem("🔄 旋转一圈", DoSpin);
            AddTriggerItem("💀 装死", DoPlayDead);
            AddTriggerItem("🪞 镜像翻转", DoMirrorFlip);
            AddTriggerItem("🌈 彩虹变色", DoRainbow);
        }

        private void AddTriggerItem(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (s, e) =>
            {
                PetContextMenu.IsOpen = false;
                if (_isSleeping) WakeUp();
                action();
            };
            InteractionMenu.Items.Add(item);
        }

        private void ToggleAnim_Click(object sender, RoutedEventArgs e)
        {
            var tag = (string)((MenuItem)sender).Tag;
            var config = ConfigService.Load();

            switch (tag)
            {
                case "random":
                    config.App.RandomMovement = !config.App.RandomMovement;
                    break;
                case "attract":
                    config.App.MouseAttraction = !config.App.MouseAttraction;
                    break;
                case "edge":
                    config.App.EdgeBounce = !config.App.EdgeBounce;
                    break;
                case "sleep":
                    config.App.AutoSleep = !config.App.AutoSleep;
                    break;
            }

            ConfigService.Save(config);
            _config = config;
            ApplyAppSettings();
            PetContextMenu.IsOpen = false;
        }

        private void SwitchModel_Click(object sender, RoutedEventArgs e)
        {
            var model = (string)((MenuItem)sender).Tag;
            var config = ConfigService.Load();
            config.AI.Model = model;
            ConfigService.Save(config);
            foreach (Window w in Application.Current.Windows)
                if (w is ChatWindow chat) chat.UpdateModelLabel(model);
            PetContextMenu.IsOpen = false;
        }

        // ============================================================
        //  右键菜单 — 其他
        // ============================================================
        private void ChangePet_Click(object sender, RoutedEventArgs e)
        {
            PetSelectPopup.PlacementTarget = this;
            PetSelectPopup.Placement = PlacementMode.Right;
            PetSelectPopup.HorizontalOffset = 10;
            PetSelectPopup.IsOpen = true;
        }

        private void ChangeAgent_Click(object sender, RoutedEventArgs e) => OpenSettings();
        private void HidePet_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            var t = new System.Windows.Threading.DispatcherTimer
            { Interval = TimeSpan.FromSeconds(SharedConstants.HideRestoreDelaySec) };
            t.Tick += (s, args) => { t.Stop(); Show(); };
            t.Start();
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "DesktopPet v2.0\n\n" +
                "一个可爱的桌面宠物，支持多种 AI 后端聊天。\n" +
                "基于 .NET WPF 开发。\n\n" +
                "✨ 特性:\n" +
                "  • 多 AI 提供商\n" +
                "  • 自定义外观 & 个性\n" +
                "  • 丰富交互动画\n" +
                "  • 系统托盘 & 鼠标吸引\n\n" +
                "─── 开发者信息 ───\n" +
                "本软件为研发经营管理部-陈勇开发，\n" +
                "如使用中遇到问题，请与本人反馈。\n\n🐱🐶🐰🐼🐨",
                "关于 DesktopPet", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Help_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "🖱 左键单击  → 拖拽移动\n" +
                "🖱 左键双击  → AI 聊天（惊吓动画）\n" +
                "🖱 右键单击  → 功能菜单\n" +
                "🔔 系统托盘  → 隐藏后可找回\n\n" +
                "💬 聊天: Enter=发送 Shift+Enter=换行\n\n" +
                "🎮 交互设置 → 所有动画效果都在这里",
                "帮助", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Exit_Click(object sender, RoutedEventArgs e) => Shutdown();

        // ============================================================
        //  🎮 动画效果库
        // ============================================================

        // 1. 跳跃 + 落地压扁
        private void DoJump()
        {
            _lastInteraction = DateTime.Now;
            var element = GetActiveElement();
            var sg = GetScaleTransform(element);

            // 先向上跳
            var jumpY = new DoubleAnimation
            {
                From = Top, To = Top - 80,
                Duration = TimeSpan.FromMilliseconds(250),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            jumpY.Completed += (s, e) =>
            {
                // 落地
                var fallY = new DoubleAnimation
                {
                    To = jumpY.From ?? Top,
                    Duration = TimeSpan.FromMilliseconds(200),
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
                };
                fallY.Completed += (s2, e2) =>
                {
                    // 压扁弹回
                    var squashX = new DoubleAnimation
                    {
                        To = 1.4, Duration = TimeSpan.FromMilliseconds(100),
                        AutoReverse = true,
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    var squashY = new DoubleAnimation
                    {
                        To = 0.6, Duration = TimeSpan.FromMilliseconds(100),
                        AutoReverse = true,
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    squashX.Completed += (s3, e3) => { sg.ScaleX = 1; sg.ScaleY = 1; };
                    sg.BeginAnimation(ScaleTransform.ScaleXProperty, squashX);
                    sg.BeginAnimation(ScaleTransform.ScaleYProperty, squashY);
                };
                BeginAnimation(TopProperty, fallY);
            };
            BeginAnimation(TopProperty, jumpY);
        }

        // 2. 摇晃脑袋
        private void DoShake()
        {
            _lastInteraction = DateTime.Now;
            var rt = GetRotateTransform(GetActiveElement());
            var anim = new DoubleAnimation
            {
                From = -15, To = 15,
                Duration = TimeSpan.FromMilliseconds(80),
                AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(5)
            };
            anim.Completed += (s, e) => rt.Angle = 0;
            rt.BeginAnimation(RotateTransform.AngleProperty, anim);
        }

        // 3. 旋转一圈
        private void DoSpin()
        {
            _lastInteraction = DateTime.Now;
            var rt = GetRotateTransform(GetActiveElement());
            var anim = new DoubleAnimation
            {
                From = 0, To = 360,
                Duration = TimeSpan.FromMilliseconds(500),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            anim.Completed += (s, e) => rt.Angle = 0;
            rt.BeginAnimation(RotateTransform.AngleProperty, anim);
        }

        // 4. 装死
        private void DoPlayDead()
        {
            _lastInteraction = DateTime.Now;
            var rt = GetRotateTransform(GetActiveElement());
            var anim = new DoubleAnimation
            {
                To = 90, Duration = TimeSpan.FromMilliseconds(400),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            anim.Completed += (s, e) =>
            {
                // 2 秒后起来
                var timer = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromSeconds(2) };
                timer.Tick += (s2, e2) =>
                {
                    timer.Stop();
                    var rise = new DoubleAnimation
                    {
                        To = 0, Duration = TimeSpan.FromMilliseconds(400),
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                    };
                    rt.BeginAnimation(RotateTransform.AngleProperty, rise);
                };
                timer.Start();
            };
            rt.BeginAnimation(RotateTransform.AngleProperty, anim);
        }

        // 5. 镜像翻转
        private void DoMirrorFlip()
        {
            _lastInteraction = DateTime.Now;
            _isFlipped = !_isFlipped;
            var element = GetActiveElement();
            var sg = GetScaleTransform(element);
            var anim = new DoubleAnimation
            {
                To = _isFlipped ? -1 : 1,
                Duration = TimeSpan.FromMilliseconds(300),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
            };
            sg.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        }

        // 6. 彩虹变色
        private void DoRainbow()
        {
            _lastInteraction = DateTime.Now;
            var element = GetActiveElement();
            if (element is not TextBlock tb) return;

            // 停止之前的彩虹
            _rainbowTimer?.Stop();
            _rainbowTimer = null;

            int colorIdx = 0;
            _rainbowTimer = new System.Windows.Threading.DispatcherTimer
            { Interval = TimeSpan.FromMilliseconds(200) };
            _rainbowTimer.Tick += (s, e) =>
            {
                tb.Foreground = new SolidColorBrush(RainbowColors[colorIdx]);
                colorIdx++;
                if (colorIdx >= RainbowColors.Length)
                {
                    _rainbowTimer?.Stop();
                    _rainbowTimer = null;
                    tb.Foreground = new SolidColorBrush(Colors.Black);
                }
            };
            _rainbowTimer.Start();
        }

        // 7. 惊吓（双击聊天前）
        private void StartleThenChat()
        {
            var element = GetActiveElement();
            var sg = GetScaleTransform(element);

            var startle = new DoubleAnimation
            {
                To = 1.4, Duration = TimeSpan.FromMilliseconds(100),
                AutoReverse = true,
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            startle.Completed += (s, e) =>
            {
                sg.ScaleX = 1; sg.ScaleY = 1;
                OpenChat();
            };
            sg.BeginAnimation(ScaleTransform.ScaleXProperty, startle);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, startle);
        }

        // ============================================================
        //  形象面板
        // ============================================================
        private void BuildEmojiGrid()
        {
            EmojiGrid.Items.Clear();
            foreach (var emoji in SharedConstants.AllEmojis)
            {
                var btn = new Button
                {
                    Content = emoji, FontSize = 28, Width = 48, Height = 48,
                    Margin = new Thickness(3, 3, 3, 3),
                    Background = System.Windows.Media.Brushes.Transparent,
                    Cursor = Cursors.Hand, Tag = emoji,
                    ToolTip = $"选择 {emoji}"
                };
                btn.Click += EmojiSelect_Click;
                EmojiGrid.Items.Add(btn);
            }
        }

        private void EmojiSelect_Click(object sender, RoutedEventArgs e)
        {
            var emoji = (string)((Button)sender).Tag;
            var config = ConfigService.Load();
            config.Pet.UseEmoji = true; config.Pet.Emoji = emoji;
            config.Pet.ImagePath = "";
            ConfigService.Save(config);
            PetEmoji.Text = emoji;
            PetEmoji.Visibility = Visibility.Visible;
            PetImage.Visibility = Visibility.Collapsed;
            PetSelectPopup.IsOpen = false;
            AnimateBounce();
        }

        private void PickCustomImageBtn_Click(object sender, RoutedEventArgs e)
        {
            PetSelectPopup.IsOpen = false;
            PickCustomImage();
        }

        private void Popup_Closed(object? sender, EventArgs e) { }

        // ============================================================
        //  窗口管理
        // ============================================================
        private void OpenChat()
        {
            if (_chatWindow == null)
            {
                _chatWindow = new ChatWindow();
                _chatWindow.Closed += (s, e) => _chatWindow = null;
            }
            _chatWindow.Show(); _chatWindow.Activate();
        }

        private void OpenSettings()
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow();
                _settingsWindow.Closed += (s, e) => _settingsWindow = null;
            }
            _settingsWindow.Show(); _settingsWindow.Activate();
        }

        // ============================================================
        //  自定义图片
        // ============================================================
        private void PickCustomImage()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|所有文件|*.*",
                Title = "选择宠物图片"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var config = ConfigService.Load();
                    config.Pet.UseEmoji = false; config.Pet.ImagePath = dlg.FileName;
                    ConfigService.Save(config);
                    LoadPetAppearance(); AnimateBounce();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图片失败: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadPetAppearance()
        {
            _config = ConfigService.Load();
            if (_config.Pet.UseEmoji || string.IsNullOrEmpty(_config.Pet.ImagePath))
            {
                PetEmoji.Visibility = Visibility.Visible;
                PetImage.Visibility = Visibility.Collapsed;
                PetEmoji.Text = string.IsNullOrEmpty(_config.Pet.Emoji) ? "🐱" : _config.Pet.Emoji;
            }
            else
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(_config.Pet.ImagePath);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit(); bmp.Freeze();
                    PetImage.Source = bmp;
                    PetEmoji.Visibility = Visibility.Collapsed;
                    PetImage.Visibility = Visibility.Visible;
                }
                catch
                {
                    PetEmoji.Visibility = Visibility.Visible;
                    PetImage.Visibility = Visibility.Collapsed;
                    PetEmoji.Text = "🐱";
                }
            }
        }

        // ============================================================
        //  动画辅助
        // ============================================================
        private FrameworkElement GetActiveElement()
            => PetEmoji.Visibility == Visibility.Visible
                ? (FrameworkElement)PetEmoji : PetImage;

        private ScaleTransform GetScaleTransform(FrameworkElement element)
        {
            if (element.RenderTransform is TransformGroup tg)
                return (ScaleTransform)tg.Children[0];
            if (element.RenderTransform is ScaleTransform st)
                return st;
            var newSt = new ScaleTransform(1, 1);
            element.RenderTransform = newSt;
            return newSt;
        }

        private RotateTransform GetRotateTransform(FrameworkElement element)
        {
            if (element.RenderTransform is TransformGroup tg)
                return (RotateTransform)tg.Children[1];
            var rt = new RotateTransform(0);
            element.RenderTransform = rt;
            return rt;
        }

        private void StartIdleAnimation()
        {
            var element = GetActiveElement();
            var sg = GetScaleTransform(element);

            sg.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, null);

            _activeScaleAnimX = new DoubleAnimation
            {
                From = 1.0, To = 1.05,
                Duration = TimeSpan.FromSeconds(SharedConstants.IdleAnimDurationSec),
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever
            };
            _activeScaleAnimY = new DoubleAnimation
            {
                From = 1.0, To = 1.05,
                Duration = TimeSpan.FromSeconds(SharedConstants.IdleAnimDurationSec),
                AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever
            };
            sg.BeginAnimation(ScaleTransform.ScaleXProperty, _activeScaleAnimX);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, _activeScaleAnimY);
        }

        private void AnimateBounce()
        {
            var element = GetActiveElement();
            var sg = GetScaleTransform(element);

            sg.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, null);

            var bx = new DoubleAnimation
            {
                From = 1.0, To = 1.3,
                Duration = TimeSpan.FromMilliseconds(SharedConstants.BounceDurationMs),
                AutoReverse = true, RepeatBehavior = new RepeatBehavior(2)
            };
            var by = new DoubleAnimation
            {
                From = 1.0, To = 1.3,
                Duration = TimeSpan.FromMilliseconds(SharedConstants.BounceDurationMs),
                AutoReverse = true, RepeatBehavior = new RepeatBehavior(2)
            };
            by.Completed += (s, e) => Dispatcher.BeginInvoke(
                new Action(StartIdleAnimation),
                System.Windows.Threading.DispatcherPriority.Normal);

            sg.BeginAnimation(ScaleTransform.ScaleXProperty, bx);
            sg.BeginAnimation(ScaleTransform.ScaleYProperty, by);
        }
    }

    // Win32 API for GetCursorPos
    internal static class Win32
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        internal static extern bool GetCursorPos(out System.Drawing.Point lpPoint);
    }
}
