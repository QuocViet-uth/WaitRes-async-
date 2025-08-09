using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static void Main(string[] args)
    {
        RunServerAsync().GetAwaiter().GetResult();
    }

    static async Task RunServerAsync()
    {
        int port = 9000;
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"Server started on port {port}");

        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            #pragma warning disable CS4014
            Task.Run(() => HandleClientAsync(client)); // Không await -> xử lý song song nhiều client
        }
    }

    static async Task HandleClientAsync(TcpClient tcpClient)
    {
        var endpoint = tcpClient.Client.RemoteEndPoint;
        Console.WriteLine($"Client connected: {endpoint}");

        using (var ns = tcpClient.GetStream())
        using (var reader = new StreamReader(ns, Encoding.UTF8))
        using (var writer = new StreamWriter(ns, Encoding.UTF8) { NewLine = "\n" })
        {
            var writeLock = new SemaphoreSlim(1, 1);

            try
            {
                while (true)
                {
                    var line = await reader.ReadLineAsync();
                    if (line == null) break;
                    line = line.Trim();

                    int seconds;
                    if (!int.TryParse(line, out seconds) || seconds < 0)
                    {
                        await writeLock.WaitAsync();
                        try { await writer.WriteLineAsync("ERR"); await writer.FlushAsync(); }
                        finally { writeLock.Release(); }
                        continue;
                    }

                    Console.WriteLine($"Received {seconds} from {endpoint} — scheduling reply after {seconds}s");

                    // Task xử lý bất đồng bộ
                    Task.Run(async () =>
                    {
                        await Task.Delay(seconds * 1000);
                        await writeLock.WaitAsync();
                        try
                        {
                            await writer.WriteLineAsync($"Done after {seconds}s");
                            await writer.FlushAsync();
                        }
                        finally { writeLock.Release(); }
                        Console.WriteLine($"Replied {seconds} to {endpoint}");
                    });
                }
            }
            catch (IOException) { }
            finally
            {
                tcpClient.Close();
                Console.WriteLine($"Client disconnected: {endpoint}");
            }
        }
    }
}
