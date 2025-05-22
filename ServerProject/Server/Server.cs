using System.Net;
using System.Net.Sockets;
using Serilog;

namespace ServerProject;

public class ThreadPoolServer
{
    private TcpListener tcpListener;
    private int maxBacklog = 100;
    private int maxParallelClientHandlers;
    private SemaphoreSlim clientHandlerSemaphore;
    private CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
    private ILogger? log;

    public ThreadPoolServer(int port, int maxConcurrentHandlers, ILogger? logger = null)
    {
        log = logger;
        tcpListener = new TcpListener(IPAddress.Any, port);
        maxParallelClientHandlers = maxConcurrentHandlers;
        clientHandlerSemaphore = new SemaphoreSlim(maxConcurrentHandlers, maxConcurrentHandlers);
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
            tcpListener.Start(maxBacklog);
            log?.Information(
                $"Server started. Listening on port {((IPEndPoint)tcpListener.LocalEndpoint).Port}."
            );
            Console.WriteLine(
                $"Server started. Listening on port {((IPEndPoint)tcpListener.LocalEndpoint).Port}."
            );
            Console.WriteLine($"Max OS backlog: {maxBacklog}");
            Console.WriteLine($"Max parallel client handlers: {maxParallelClientHandlers}");

            while (!cancellationTokenSource.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await tcpListener.AcceptTcpClientAsync();
                    Console.WriteLine("Client connected.");

                    await clientHandlerSemaphore.WaitAsync(cancellationTokenSource.Token);

                    Task.Run(() => HandleClientAsync(client), cancellationTokenSource.Token);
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
