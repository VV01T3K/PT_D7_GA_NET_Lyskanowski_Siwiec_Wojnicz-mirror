using System.Net;
using System.Net.Sockets;
using ClientProject;
using Serilog;

namespace ServerProject;

public class ClientHandler : ClientBase
{
    public ClientHandler SetLogger(ILogger? logger)
    {
        log = logger;
        return this;
    }

    public ClientHandler Connect(TcpClient tcpClient, CancellationTokenSource cts)
    {
        client = tcpClient;
        stream = new NetworkStreamAdapter(client, cts);
        log?.Information("Client connected: {ClientEndpoint}", client.Client.RemoteEndPoint);
        return this;
    }
}

public class ThreadPoolServer
{
    private readonly TcpListener tcpListener;
    private readonly SemaphoreSlim clientHandlerSemaphore;
    private readonly CancellationTokenSource cancellationTokenSource;
    private ILogger? log;

    public ThreadPoolServer(int port, int maxConcurrentHandlers, ILogger? logger = null)
    {
        log = logger;
        tcpListener = new TcpListener(IPAddress.Any, port);
        clientHandlerSemaphore = new SemaphoreSlim(maxConcurrentHandlers, maxConcurrentHandlers);
        cancellationTokenSource = new CancellationTokenSource();
        log?.Information(
            "ThreadPoolServer initialized on port {Port} with max concurrent handlers {MaxConcurrentHandlers}",
            port,
            maxConcurrentHandlers
        );
    }

    ~ThreadPoolServer()
    {
        cancellationTokenSource.Cancel();
        tcpListener.Stop();
        clientHandlerSemaphore.Dispose();
        cancellationTokenSource.Dispose();
        log?.Information("ThreadPoolServer disposed.");
    }

    public ThreadPoolServer setLogger(ILogger logger)
    {
        log = logger;
        return this;
    }

    public void Start()
    {
        tcpListener.Start();
        log?.Information("Server started, waiting for clients...");

        Task.Run(
            async () =>
            {
                while (!cancellationTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var client = await tcpListener.AcceptTcpClientAsync(
                            cancellationTokenSource.Token
                        );
                        log?.Information(
                            "Client connected: {ClientEndpoint}",
                            client.Client.RemoteEndPoint
                        );
                        await clientHandlerSemaphore.WaitAsync(cancellationTokenSource.Token);
                        Task.Run(() => HandleClient(client), cancellationTokenSource.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            },
            cancellationTokenSource.Token
        );
    }

    private async Task HandleClient(TcpClient client)
    {
        try
        {
            using (client)
            {
                var clientHandler = new ClientHandler().SetLogger(log);
                clientHandler.Connect(client, cancellationTokenSource);
                while (!cancellationTokenSource.Token.IsCancellationRequested)
                {
                    var message = clientHandler.AwaitMessage();
                    if (message == null)
                    {
                        log?.Information(
                            "Client disconnected: {ClientEndpoint}",
                            client.Client.RemoteEndPoint
                        );
                        break;
                    }

                    log?.Information("Received message: {Message}", message);
                    // Handle the message here

                    if (message.CommandType == Message.Command.PING)
                    {
                        log?.Information("Sending PONG response to client.");
                        clientHandler.Send(Response.PONG);
                    }
                    else
                    {
                        log?.Warning("Unknown command received: {Command}", message.CommandType);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error handling client: {Message}", ex.Message);
        }
        finally
        {
            clientHandlerSemaphore.Release();
            log?.Information("Client disconnected.");
        }
    }

    public void Stop()
    {
        cancellationTokenSource.Cancel();
        tcpListener.Stop();
        log?.Information("Server stop requested.");
    }
}
