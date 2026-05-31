using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace DesktopPet
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 全局未处理异常捕获
            this.DispatcherUnhandledException += (s, args) =>
            {
                MessageBox.Show(
                    $"程序发生未处理异常:\n\n{args.Exception.Message}\n\n{args.Exception.StackTrace}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (s, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                MessageBox.Show(
                    $"程序发生严重错误:\n\n{ex?.Message}\n\n{ex?.StackTrace}",
                    "严重错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            };

            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                args.SetObserved();
            };
        }
    }
}
