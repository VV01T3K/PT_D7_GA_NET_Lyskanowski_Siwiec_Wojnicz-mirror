using System.IO;
using System.Net.Sockets;
using ClientProject.Comunication;
using Serilog;

namespace ClientProject;

public class Client : ClientBase
{
    private string? serverIp;
    private int? serverPort;

    public Client SetLogger(ILogger? logger)
    {
        log = logger;
        return this;
    }

    public Client SetHost(string ipAddress)
    {
        serverIp = ipAddress;
        return this;
    }

    public Client SetPort(string port)
    {
        serverPort = int.Parse(port);
        return this;
    }

    public async Task<Client> ConnectAsync()
    {
        if (serverIp == null || serverPort == null)
        {
            log?.Error("Server IP or port not set.");
            return this;
        }

        if (IsConnected())
        {
            log?.Information("Already connected to server.");
            return this;
        }

        log?.Information("Connecting to server at {@ServerIp}:{@ServerPort}", serverIp, serverPort);

        try
        {
            client = new TcpClient();
            await client.ConnectAsync(serverIp, serverPort.Value);
            stream = new NetworkStreamAdapter(client);
            if (await AwaitResponseAsync() is not Response.CONNECTION_ACCEPTED)
            {
                log?.Error("Connection refused by server.");
                client.Close();
                client = null;
                stream = null!;
                throw new IOException("Connection refused by server.");
            }

            log?.Information(
                "Connected to server at {@ServerIp}:{@ServerPort}",
                serverIp,
                serverPort
            );
        }
        catch (SocketException ex)
        {
            log?.Error(
                ex,
                "Socket error while connecting to server at {@ServerIp}:{@ServerPort}",
                serverIp,
                serverPort
            );
            client = null;
            stream = null!;
        }
        catch (Exception ex)
        {
            log?.Error(
                ex,
                "An error occurred while connecting to server at {@ServerIp}:{@ServerPort}",
                serverIp,
                serverPort
            );
            client = null;
            stream = null!;
        }

        return this;
    }
}
