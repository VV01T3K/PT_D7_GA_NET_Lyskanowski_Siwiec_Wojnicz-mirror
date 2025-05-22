using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ClientProject;
using Serilog;

namespace ServerProject;

public class ConcurrentServer
{
    private readonly TcpListener _listener;
    private readonly int _port;
    private readonly int _maxConcurrentConnections;
    private readonly SemaphoreSlim _connectionSemaphore;
    private readonly CancellationTokenSource _cancellationTokenSource;

    private ILogger? log;

    public ConcurrentServer(string ipAddress, int port, int maxConnections)
    {
        _port = port;
        _maxConcurrentConnections = maxConnections;
        _connectionSemaphore = new SemaphoreSlim(maxConnections, maxConnections);
        _listener = new TcpListener(IPAddress.Parse(ipAddress), _port);
        _cancellationTokenSource = new CancellationTokenSource();
    }

    ~ConcurrentServer()
    {
        _listener.Stop();
        _connectionSemaphore.Dispose();
        _cancellationTokenSource.Dispose();
    }

    public ConcurrentServer SetLogger(ILogger logger)
    {
        log = logger;
        return this;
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
                _ = HandleClientAsync(connectedClient, _cancellationTokenSource.Token);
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

            _connectionSemaphore.Dispose();
        }
    }

    // ...existing code...

    private async Task HandleClientAsync(TcpClient client, CancellationToken token)
    {
        string? clientEndpoint = null;
        try
        {
            // Safely capture the endpoint before any potential disconnection
            clientEndpoint = client.Client?.RemoteEndPoint?.ToString() ?? "unknown client";

            using (client) // Ensure client is disposed
            {
                var clientHandler = new ClientHandler()
                    .SetLogger(log)
                    .SetCancellationToken(token)
                    .Connect(client);

                if (clientHandler == null)
                {
                    Console.WriteLine("Failed to create client handler.");
                    return;
                }

                // Handle client messages
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        // Read message from client
                        var message = await clientHandler.AwaitMessageAsync();
                        if (message == null)
                        {
                            Console.WriteLine(
                                $"Client {clientEndpoint} disconnected or error reading message."
                            );
                            break;
                        }

                        // Process the message
                        Console.WriteLine($"Received message: {message}");

                        // Example response logic
                        if (message.CommandType == Message.Command.PING)
                        {
                            await clientHandler.SendAsync(Response.PONG);
                            Console.WriteLine("Sent PONG response.");
                        }
                        else if (message.CommandType == Message.Command.SHUTDOWN)
                        {
                            Console.WriteLine("Shutdown command received. Stopping server...");
                            Stop();
                            break;
                        }
                    }
                    catch (IOException)
                    {
                        // Client disconnected during message handling
                        Console.WriteLine(
                            $"Client {clientEndpoint} disconnected during communication."
                        );
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        // Socket was closed
                        Console.WriteLine($"Connection to client {clientEndpoint} was closed.");
                        break;
                    }
                }
            }
        }
        catch (IOException ex)
        {
            // Typically happens if client disconnects abruptly
            Console.WriteLine($"IO Error with client {clientEndpoint}: {ex.Message}");
        }
        catch (SocketException ex)
        {
            Console.WriteLine($"Socket error with client {clientEndpoint}: {ex.Message}");
        }
        catch (ObjectDisposedException ex)
        {
            Console.WriteLine($"Connection to client {clientEndpoint} was closed: {ex.Message}");
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine($"Client {clientEndpoint} handling canceled.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling client {clientEndpoint}: {ex.Message}");
        }
        // ...existing code...
        finally
        {
            Console.WriteLine($"Client disconnected: {clientEndpoint}");
            // IMPORTANT: Release the semaphore slot
            _connectionSemaphore.Release();
            int activeConnections = _maxConcurrentConnections - _connectionSemaphore.CurrentCount;
            Console.WriteLine(
                $"Connection slot released. Available slots: {_connectionSemaphore.CurrentCount}/{_maxConcurrentConnections}. "
                    + $"Active connections: {activeConnections}"
            );

            // log?.Information(
            //     "Client {ClientEndpoint} disconnected. Active connections: {ActiveConnections}",
            //     clientEndpoint,
            //     activeConnections
            // );
            Console.WriteLine(
                $"Client {clientEndpoint} disconnected. Active connections: {activeConnections}"
            );
        }
        // ...existing code...
    }

    // ...existing code...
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
