using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

class Client
{
    static void Main(string[] args)
    {
        RunClientAsync().GetAwaiter().GetResult();
    }

    static async Task RunClientAsync()
    {
        string host = "127.0.0.1";
        int port = 9000;

        using (var tcp = new TcpClient())
        {
            await tcp.ConnectAsync(host, port);
            using (var ns = tcp.GetStream())
            using (var reader = new StreamReader(ns, Encoding.UTF8))
            using (var writer = new StreamWriter(ns, Encoding.UTF8) { NewLine = "\n" })
            {
                Console.WriteLine("Connected to server. You can only enter 2 requests.");

                // Task đọc trả lời từ server
                var readTask = Task.Run(async () =>
                {
                    try
                    {
                        while (true)
                        {
                            var resp = await reader.ReadLineAsync();
                            if (resp == null) break;
                            Console.WriteLine($"Server -> {resp}");
                        }
                    }
                    catch { }
                });

                // Giới hạn nhập 2 lần
                for (int i = 1; i <= 2; i++)
                {
                    Console.Write($"Enter seconds ({i}/2): ");
                    string input = Console.ReadLine();
                    if (string.IsNullOrEmpty(input))
                    {
                        i--; // không tính lần nhập trống
                        continue;
                    }
                    await writer.WriteLineAsync(input);
                    await writer.FlushAsync();
                }

                Console.WriteLine("Waiting for server replies...");
                await Task.Delay(15000); // chờ đủ lâu để nhận kết quả (15 giây)
                tcp.Close();
                await readTask;
            }
        }
    }
}
