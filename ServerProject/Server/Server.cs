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
    }

    public bool IsConnected => client.Connected;

    public Response AwaitResponse()
    {
        if (!IsConnected)
            throw new InvalidOperationException("Client is not connected.");

        byte[] payload = stream.read().Result;
        Response response = Response.Decode(payload);
        log?.Information("Received response: {Response}", response);
        return response;
    }

    public void Send(Response response)
    {
        if (!IsConnected)
            throw new InvalidOperationException("Client is not connected.");

        byte[] payload = response.Encode();
        stream.write(payload).Wait();
        log?.Information("Sent response: {Response}", response);
    }

    public void Send(Response.Type response) => Send(new Response(response));

    public Response Send(Message message)
    {
        if (!IsConnected)
            throw new InvalidOperationException("Client is not connected.");

        byte[] payload = message.Encode();
        stream.write(payload).Wait();
        log?.Information("Sent message: {Message}", message);
        return AwaitResponse();
    }

    public Response Send(Message.Command message) => Send(new Message(message));

    public Message ReceiveMessage()
    {
        if (!IsConnected)
            throw new InvalidOperationException("Client is not connected.");

        byte[] payload = stream.read().Result;
        Message message = Message.Decode(payload);
        log?.Information("Received message: {Message}", message);
        return message;
    }

    public IMessenger Reconnect()
    {
        if (client.Connected)
            return this;

        client.Close();

        var remoteEndPoint = client.Client.RemoteEndPoint as IPEndPoint;
        if (remoteEndPoint == null)
            throw new InvalidOperationException(
                "Cannot determine remote endpoint for reconnection."
            );

        TcpClient newClient = new TcpClient();
        newClient.Connect(remoteEndPoint.Address, remoteEndPoint.Port);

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

            while (!cancellationTokenSource.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await tcpListener.AcceptTcpClientAsync();
                    Console.WriteLine("Client connected.");

                    // Try to acquire a slot without waiting
                    if (await clientHandlerSemaphore.WaitAsync(0, cancellationTokenSource.Token))
                    {
                        Task.Run(() => HandleClientAsync(client), cancellationTokenSource.Token);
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
                            }
                        }
                        catch
                        { /* Ignore exceptions when sending busy message */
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
                    break;
                }
                catch (SocketException ex)
                {
                    Console.WriteLine($"SocketException: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"An error occurred: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred during server start: {ex.Message}");
        }
        finally
        {
            tcpListener.Stop();
            Console.WriteLine("Server stopped.");
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        try
        {
            using (NetworkStream stream = client.GetStream())
            {
                Console.WriteLine(
                    $"Handling client from {client.Client.RemoteEndPoint} on Thread ID: {Thread.CurrentThread.ManagedThreadId}"
                );

                byte[] buffer = new byte[1024];
                int bytesRead;

                while (
                    (
                        bytesRead = await stream.ReadAsync(
                            buffer,
                            0,
                            buffer.Length,
                            cancellationTokenSource.Token
                        )
                    ) > 0
                )
                {
                    string data = System.Text.Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    Console.WriteLine($"Received: {data} from {client.Client.RemoteEndPoint}");

                    byte[] response = System.Text.Encoding.ASCII.GetBytes("Received: " + data);
                    await stream.WriteAsync(
                        response,
                        0,
                        response.Length,
                        cancellationTokenSource.Token
                    );
                }

                Console.WriteLine($"Client disconnected from {client.Client.RemoteEndPoint}");
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Client handling canceled for {client.Client.RemoteEndPoint}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling client: {ex.Message}");
        }
        finally
        {
            clientHandlerSemaphore.Release();
            client.Close();
        }
    }

    public void Stop()
    {
        cancellationTokenSource.Cancel();
        tcpListener.Stop();
    }
}
