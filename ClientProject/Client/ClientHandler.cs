using System.Net.Sockets;
using Serilog;

namespace ClientProject;

public class ClientHandler : ClientBase
{
    private CancellationToken? cancellationToken;

    public ClientHandler SetLogger(ILogger? logger)
    {
        log = logger;
        return this;
    }

    public ClientHandler SetCancellationToken(CancellationToken token)
    {
        cancellationToken = token;
        return this;
    }

    public ClientHandler Connect(TcpClient client)
    {
        if (client == null)
        {
            log?.Error("Client is null.");
            return this;
        }

        if (IsConnected())
        {
            log?.Information("Already connected to server.");
            return this;
        }

        log?.Information("Connecting to server...");

        try
        {
            this.client = client;
            stream = new NetworkStreamAdapter(client, cancellationToken);
            log?.Information("Connected to server.");
        }
        catch (SocketException ex)
        {
            log?.Error(ex, "Socket error while connecting to server.");
            return this;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while connecting to server.");
            return this;
        }

        return this;
    }
}
