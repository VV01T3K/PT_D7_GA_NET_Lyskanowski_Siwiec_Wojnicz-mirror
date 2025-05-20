using System.Net.Sockets;
using System.Text;

namespace ClientProject;

public class SimpleClient
{
    private string serverIpAddress;
    private int serverPort;

    public SimpleClient(string ipAddress, int port)
    {
        serverIpAddress = ipAddress;
        serverPort = port;
    }

    public async Task ConnectAndSendAsync(string message)
    {
        using (TcpClient client = new TcpClient())
        {
            try
            {
                Console.WriteLine($"Attempting to connect to {serverIpAddress}:{serverPort}...");
                await client.ConnectAsync(serverIpAddress, serverPort);
                Console.WriteLine($"Connected to {serverIpAddress}:{serverPort}");

                using (NetworkStream stream = client.GetStream())
                {
                    byte[] messageBytes = Encoding.ASCII.GetBytes(message);
                    await stream.WriteAsync(messageBytes, 0, messageBytes.Length);
                    Console.WriteLine($"Sent: {message}");

                    byte[] buffer = new byte[1024];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);

                    if (bytesRead > 0)
                    {
                        string response = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                        Console.WriteLine($"Received: {response}");
                    }
                    else
                    {
                        Console.WriteLine("Received no data from server.");
                    }
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"Socket Error: {ex.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
            }
            finally
            {
                Console.WriteLine("Client disconnecting.");
            }
        }
    }
}
