using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ServerProject;

public class ConcurrentServer
{
    private readonly TcpListener _listener;
    private readonly int _port;
    private readonly int _maxConcurrentConnections;
    private readonly SemaphoreSlim _connectionSemaphore;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly List<Task> _clientHandlerTasks; // To keep track of active handlers

    public ConcurrentServer(string ipAddress, int port, int maxConnections)
    {
        _port = port;
        _maxConcurrentConnections = maxConnections;
        _connectionSemaphore = new SemaphoreSlim(maxConnections, maxConnections);
        _listener = new TcpListener(IPAddress.Parse(ipAddress), _port);
        _cancellationTokenSource = new CancellationTokenSource();
        _clientHandlerTasks = new List<Task>();
    }

    ~ConcurrentServer()
    {
        _listener.Stop();
        _connectionSemaphore.Dispose();
        _cancellationTokenSource.Dispose();
    }

    public async Task StartAsync()
    {
        _listener.Start();
        Console.WriteLine(
            $"Server started on port {_port}. Max connections: {_maxConcurrentConnections}"
        );

        try
        {
            while (!_cancellationTokenSource.Token.IsCancellationRequested)
            {
                Console.WriteLine(
                    $"Waiting for a connection slot... Available: {_connectionSemaphore.CurrentCount}"
                );
                // Wait for a slot to become available
                await _connectionSemaphore.WaitAsync(_cancellationTokenSource.Token);

                Console.WriteLine("Slot acquired. Waiting for a client...");
                // Asynchronously accept a client
                TcpClient connectedClient = await _listener.AcceptTcpClientAsync();
                // If cancellation was requested while waiting for a client
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    connectedClient.Close();
                    _connectionSemaphore.Release(); // Release the slot we took
                    break;
                }

                Console.WriteLine(
                    $"Client connected: {connectedClient.Client.RemoteEndPoint}. "
                        + $"Active connections: {_maxConcurrentConnections - _connectionSemaphore.CurrentCount}/{_maxConcurrentConnections}"
                );

                // Handle the client in a new task, so we don't block the listener loop
                // Pass the token so client handling can also be cancelled
                Task clientTask = HandleClientAsync(
                    connectedClient,
                    _cancellationTokenSource.Token
                );
                _clientHandlerTasks.Add(clientTask);

                // Optionally, remove completed tasks to prevent the list from growing indefinitely
                // This is a simple cleanup; more robust cleanup might be needed for very long-running servers
                _clientHandlerTasks.RemoveAll(t => t.IsCompleted);
            }
        }
        catch (OperationCanceledException)
        {
            // This is expected when cancellation is requested
            Console.WriteLine("Server listening was canceled.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in listening loop: {ex.Message}");
        }
        finally
        {
            _listener.Stop();
            Console.WriteLine("Server stopped listening.");
            // Wait for all client handlers to complete
            if (_clientHandlerTasks.Count > 0)
            {
                Console.WriteLine(
                    $"Waiting for {_clientHandlerTasks.Count} client handlers to complete..."
                );
                await Task.WhenAll(_clientHandlerTasks);
                Console.WriteLine("All client handlers completed.");
            }
            _connectionSemaphore.Dispose();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken token)
    {
        try
        {
            using (client) // Ensure client is disposed
            using (NetworkStream stream = client.GetStream())
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
            using (
                StreamWriter writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true }
            )
            {
                Console.WriteLine($"Handling client: {client.Client.RemoteEndPoint}");
                await writer.WriteLineAsync("Welcome to the server! Type 'bye' to disconnect.");

                string? line;
                while (
                    !token.IsCancellationRequested && (line = await reader.ReadLineAsync()) != null
                )
                {
                    Console.WriteLine($"Received from {client.Client.RemoteEndPoint}: {line}");
                    if (line.ToLowerInvariant() == "bye")
                    {
                        break;
                    }
                    await writer.WriteLineAsync($"Echo: {line}");
                }
            }
        }
        catch (IOException ex)
        {
            // Typically happens if client disconnects abruptly
            Console.WriteLine($"IO Error with client {client.Client.RemoteEndPoint}: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Error handling client {client.Client.RemoteEndPoint}: {ex.Message}"
            );
        }
        finally
        {
            Console.WriteLine($"Client disconnected: {client.Client.RemoteEndPoint}");
            // IMPORTANT: Release the semaphore slot
            _connectionSemaphore.Release();
            Console.WriteLine(
                $"Slot released. Available: {_connectionSemaphore.CurrentCount}. "
                    + $"Active connections: {_maxConcurrentConnections - _connectionSemaphore.CurrentCount}/{_maxConcurrentConnections}"
            );
        }
    }

    public void Stop()
    {
        Console.WriteLine("Stopping server...");
        _cancellationTokenSource.Cancel();
    }

    public static async Task Main(string[] args)
    {
        // Example Usage
        string ipAddress = "127.0.0.1"; // Listen on localhost
        int port = 8888;
        int maxConnections = 2; // Set your desired limit N here (2 points for this!)

        ConcurrentServer server = new ConcurrentServer(ipAddress, port, maxConnections);

        // Run the server
        Task serverTask = server.StartAsync();

        Console.WriteLine("Press Enter to stop the server...");
        Console.ReadLine();

        server.Stop();
        await serverTask; // Wait for the server to shut down gracefully

        Console.WriteLine("Server has shut down.");
    }
}
