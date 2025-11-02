using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;


namespace TaskManagerServer
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            string ipAddress = "127.0.0.1"; // IP адрес для сервера
            int port = 12345;               // Порт для сервера

            TcpListener server = new TcpListener(IPAddress.Parse(ipAddress), port);
            server.Start();
            Console.WriteLine("Сервер запущен, ожидаю подключения...");

            while (true)
            {
                TcpClient client = await server.AcceptTcpClientAsync();
                Console.WriteLine("Клиент подключен.");

                // Обрабатываем клиента в отдельной задаче
                _ = Task.Run(() => HandleClient(client));
            }
        }

        private static async Task HandleClient(TcpClient client)
        {
            NetworkStream stream = client.GetStream();
            StreamReader reader = new StreamReader(stream);
            StreamWriter writer = new StreamWriter(stream) { AutoFlush = true };

            try
            {
                while (true)
                {
                    string command = await reader.ReadLineAsync();

                    if (command == null)
                        break;

                    Console.WriteLine($"Получена команда: {command}");

                    if (command.StartsWith("LIST"))
                    {
                        string processList = GetProcessList();
                        await writer.WriteLineAsync(processList);
                    }
                    else if (command.StartsWith("KILL"))
                    {
                        int pid = int.Parse(command.Split(' ')[1]);
                        bool success = KillProcess(pid);
                        await writer.WriteLineAsync(success ? "OK" : "FAILED");
                    }
                    else if (command.StartsWith("START"))
                    {
                        string path = command.Split(' ')[1];
                        bool success = StartProcess(path);
                        await writer.WriteLineAsync(success ? "OK" : "FAILED");
                    }
                    else
                    {
                        await writer.WriteLineAsync("UNKNOWN COMMAND");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обработке запроса: {ex.Message}");
            }
            finally
            {
                client.Close();
            }
        }

        private static string GetProcessList()
        {
            StringWriter sb = new StringWriter();
            foreach (Process proc in Process.GetProcesses())
            {
                sb.WriteLine($"{proc.Id}; {proc.ProcessName}");
            }
            return sb.ToString();
        }

        private static bool KillProcess(int pid)
        {
            try
            {
                Process.GetProcessById(pid).Kill();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool StartProcess(string path)
        {
            try
            {
                Process.Start(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
