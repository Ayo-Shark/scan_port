using System.Collections.Concurrent;
using System.Threading.Tasks;
using System.Threading;
using System;
using Avalonia.Controls;
using Avalonia.Threading;
using System.Net.Sockets;

namespace port
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
        private async void Start_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            string host = HostBox.Text;
            Progress.IsVisible = true;
            GreenProgressBorder.IsVisible = true;
            StatusTextScan.IsVisible = true;
            StatusText.IsVisible = false;

            if (!int.TryParse(FromPortBox.Text, out int fromPort) ||
                !int.TryParse(ToPortBox.Text, out int toPort) ||
                !int.TryParse(ThreadsBox.Text, out int threadCount))
            {
                StatusText.Text = "Ошибка ввода";
                return;
            }

            ResultList.Items.Clear();

            int totalPorts = toPort - fromPort + 1;
            int checkedPorts = 0;
            int openPorts = 0;

            Progress.Minimum = 0;
            Progress.Maximum = totalPorts;
            Progress.Value = 0;

            //StatusText.Text = "Сканирование...";

            var portQueue = new ConcurrentQueue<int>();

            for (int i = fromPort; i <= toPort; i++)
                portQueue.Enqueue(i);

            var tasks = new Task[threadCount];

            for (int i = 0; i < threadCount; i++)
            {
                tasks[i] = Task.Run(async () =>
                {
                    while (portQueue.TryDequeue(out int port))
                    {
                        bool isOpen = await CheckPort(host, port);

                        if (isOpen)
                        {
                            Interlocked.Increment(ref openPorts);

                            Dispatcher.UIThread.Post(() =>
                            {
                                ResultList.Items.Add($"Порт {port} открыт");
                            });
                        }

                        int done = Interlocked.Increment(ref checkedPorts);

                        Dispatcher.UIThread.Post(() =>
                        {
                            Progress.Value = done;
                            StatusTextScan.Text = $"Сканирование... Найдено: {openPorts}";
                        });
                    }
                });
            }

            await Task.WhenAll(tasks);
            Progress.IsVisible = false;
            GreenProgressBorder.IsVisible = false;
            StatusTextScan.IsVisible = false;
            StatusText.IsVisible = true;
            StatusText.Text = $"Завершено. Найдено открытых: {openPorts}";
        }
        private async Task<bool> CheckPort(string host, int port)
        {
            try
            {
                using var client = new TcpClient();

                var connectTask = client.ConnectAsync(host, port);

                var timeoutTask = Task.Delay(200);

                var completed = await Task.WhenAny(connectTask, timeoutTask);

                if (completed == timeoutTask)
                    return false;

                return client.Connected;
            }
            catch
            {
                return false;
            }
        }
    }
}