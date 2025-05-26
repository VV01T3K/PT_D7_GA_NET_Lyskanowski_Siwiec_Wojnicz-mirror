using System.IO;
using System.Net.Sockets;
using ClientProject.Comunication;
using Serilog;

namespace ClientProject;

public class Client : ClientBase
{
    private string? serverIp;
    private int? serverPort;
    private string clientName = "DefaultClient";
    private Timer _connectionCheckTimer;

    public delegate void OnConnectionClosed();

    private OnConnectionClosed? _onConnectionClosed;

    public Client SetConnectionClosedHandler(OnConnectionClosed handler)
    {
        _onConnectionClosed = handler;
        return this;
    }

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

    public Client SetClientName(string name)
    {
        clientName = name;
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
        for (var tries = 1; tries <= 5; tries++)
            try
            {
                client = new TcpClient();
                await client.ConnectAsync(serverIp, serverPort.Value);
                stream = new NetworkStreamAdapter(client);
                if (await AwaitResponseAsync() is not Response.CONNECTION_ACCEPTED)
                {
                    log?.Error("Connection refused by server.");
                    throw new IOException("Connection refused by server.");
                }

                if (await SendAsync(new Message(Message.Command.NAME, clientName)) is not Response.OK)
                {
                    log?.Error("Failed to send name to server.");
                    throw new IOException("Failed to send name to server.");
                }

                StartConnectionChecker();

                log?.Information(
                    "Connected to server at {@ServerIp}:{@ServerPort} as {@ClientName}",
                    serverIp,
                    serverPort,
                    clientName
                );
                break;
            }
            catch (SocketException ex)
            {
                log?.Error(
                    ex,
                    "Socket error while connecting to server at {@ServerIp}:{@ServerPort}, try number {@tries}",
                    serverIp,
                    serverPort,
                    tries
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
                client?.Close();
                client = null;
                stream = null!;
            }

        if (client?.Connected != true) log?.Information("Failed to connect to the server :(");

        return this;
    }

    private void ConnectionCheck(object? ctx)
    {
        if (client == null || !client.Connected) return;
        try
        {
            var socket = client.Client;
            var isDisconnected = socket.Poll(100, SelectMode.SelectRead) && socket.Available == 0;
            if (isDisconnected)
            {
                _connectionCheckTimer.Dispose();
                client.Close();
                log?.Information("Connection to the server has been closed!");
                if (_onConnectionClosed != null) _onConnectionClosed();
                _connectionCheckTimer.Dispose();
            }
        }
        catch (ObjectDisposedException)
        {
            _connectionCheckTimer.Dispose();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error in connection check");
        }
    }

    private void StartConnectionChecker()
    {
        _connectionCheckTimer = new Timer(ConnectionCheck, null, TimeSpan.Zero, TimeSpan.FromSeconds(2));
    }
}