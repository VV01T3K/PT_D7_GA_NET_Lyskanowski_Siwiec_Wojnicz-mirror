using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Serilog;
using ServerProject.Communication;

namespace ServerProject;

public class ClientHandler : IMessenger
{
    private readonly TcpClient client;
    private readonly NetworkStreamAdapter stream;
    private readonly ILogger? log;

    public ClientHandler(
        TcpClient client,
        CancellationTokenSource? cancellationTokenSource = null,
        ILogger? logger = null
    )
    {
        this.client = client;
        this.stream = new NetworkStreamAdapter(client, cancellationTokenSource);
        log = logger;
        log?.Information(
            "ClientHandler created for client {ClientEndpoint}",
            client.Client.RemoteEndPoint
        );
    }

    public bool IsConnected => client.Connected;

    public Response AwaitResponse()
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to await response but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = stream.read().Result;
            Response response = Response.Decode(payload);
            log?.Information("Received response: {Response}", response);
            return response;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting response from client.");
            throw;
        }
    }

    public void Send(Response response)
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to send response but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = response.Encode();
            stream.write(payload).Wait();
            log?.Information("Sent response: {Response}", response);
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending response to client.");
            throw;
        }
    }

    public void Send(Response.Type response) => Send(new Response(response));

    public Response Send(Message message)
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to send message but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = message.Encode();
            stream.write(payload).Wait();
            log?.Information("Sent message: {Message}", message);
            return AwaitResponse();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message to client.");
            throw;
        }
    }

    public Response Send(Message.Command message) => Send(new Message(message));

    public Message ReceiveMessage()
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to receive message but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = stream.read().Result;
            Message message = Message.Decode(payload);
            log?.Information("Received message: {Message}", message);
            return message;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while receiving message from client.");
            throw;
        }
    }

    public IMessenger Reconnect()
    {
        if (client.Connected)
        {
            log?.Information("Reconnect called but client is already connected.");
            return this;
        }

        client.Close();
        log?.Information("Closed existing client connection for reconnect.");

        var remoteEndPoint = client.Client.RemoteEndPoint as IPEndPoint;
        if (remoteEndPoint == null)
        {
            log?.Error("Cannot determine remote endpoint for reconnection.");
            throw new InvalidOperationException(
                "Cannot determine remote endpoint for reconnection."
            );
        }

        TcpClient newClient = new TcpClient();
        newClient.Connect(remoteEndPoint.Address, remoteEndPoint.Port);
        log?.Information("Reconnected to client at {RemoteEndPoint}", remoteEndPoint);

        return new ClientHandler(newClient, null, log);
    }

    public IMessenger Disconnect()
    {
        if (client.Connected)
        {
            client.Close();
            log?.Information("Client disconnected.");
        }
        else
        {
            log?.Warning("Client already disconnected.");
        }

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

    public async Task StartAsync()
    {
        try
        {
            tcpListener.Start(); // Removed backlog
            log?.Information("Server started and listening for connections.");

            while (!cancellationTokenSource.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await tcpListener.AcceptTcpClientAsync();
                    log?.Information(
                        "Client connected from {ClientEndpoint}",
                        client.Client.RemoteEndPoint
                    );
                    Console.WriteLine("Client connected.");

                    // Try to acquire a slot without waiting
                    if (await clientHandlerSemaphore.WaitAsync(0, cancellationTokenSource.Token))
                    {
                        // Use Task.Run to handle the client using ClientHandler
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                var handler = new ClientHandler(
                                    client,
                                    cancellationTokenSource,
                                    log
                                );
                                // Example: receive a message and send a response
                                try
                                {
                                    await Task.Yield(); // Ensure async context
                                    // Here you can process the message and prepare a response
                                    var response = new Response(Response.Type.OK); // Use correct enum value
                                    handler.Send(response);
                                    log?.Information(
                                        "Sent OK response to client {ClientEndpoint}",
                                        client.Client.RemoteEndPoint
                                    );
                                }
                                catch (Exception ex)
                                {
                                    log?.Error(ex, "Error during client communication.");
                                }
                                finally
                                {
                                    handler.Disconnect();
                                    log?.Information(
                                        "Handler disconnected client {ClientEndpoint}",
                                        client.Client.RemoteEndPoint
                                    );
                                }
                            }
                            finally
                            {
                                clientHandlerSemaphore.Release();
                                log?.Information("Released semaphore slot for client handler.");
                            }
                        });
                    }
                    else
                    {
                        // Inform client that server is busy
                        try
                        {
                            using (NetworkStream stream = client.GetStream())
                            {
                                string busyMsg = "Server busy. Try again later.";
                                byte[] response = System.Text.Encoding.ASCII.GetBytes(busyMsg);
                                await stream.WriteAsync(
                                    response,
                                    0,
                                    response.Length,
                                    cancellationTokenSource.Token
                                );
                                log?.Warning(
                                    "Server busy. Refused connection from {ClientEndpoint}",
                                    client.Client.RemoteEndPoint
                                );
                            }
                        }
                        catch (Exception ex)
                        {
                            log?.Error(ex, "Error sending busy message to client.");
                        }
                        finally
                        {
                            client.Close();
                        }
                        Console.WriteLine("Server busy. Connection refused.");
                    }
                }
                catch (OperationCanceledException)
                {
                    log?.Information("Server cancellation requested. Stopping accept loop.");
                    break;
                }
                catch (SocketException ex)
                {
                    log?.Error(ex, "SocketException occurred while accepting client.");
                    Console.WriteLine($"SocketException: {ex.Message}");
                }
                catch (Exception ex)
                {
                    log?.Error(ex, "Unexpected error occurred while accepting client.");
                    Console.WriteLine($"An error occurred: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            log?.Error(ex, "An error occurred during server start.");
            Console.WriteLine($"An error occurred during server start: {ex.Message}");
        }
        finally
        {
            tcpListener.Stop();
            log?.Information("Server stopped.");
            Console.WriteLine("Server stopped.");
        }
    }

    public void Stop()
    {
        cancellationTokenSource.Cancel();
        tcpListener.Stop();
        log?.Information("Server stop requested.");
    }
}
