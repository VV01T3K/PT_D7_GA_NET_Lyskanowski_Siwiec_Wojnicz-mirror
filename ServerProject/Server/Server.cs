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
        log?.Information(
            "Server started on port {Port}. Max connections: {MaxConnections}",
            _port,
            _maxConcurrentConnections
        );

        try
        {
            while (!_cancellationTokenSource.Token.IsCancellationRequested)
            {
                log?.Debug(
                    "Waiting for a connection slot... Available: {AvailableSlots}",
                    _connectionSemaphore.CurrentCount
                ); // Wait for a slot to become available
                await _connectionSemaphore.WaitAsync(_cancellationTokenSource.Token);

                log?.Debug("Slot acquired. Waiting for a client...");

                // Asynchronously accept a client
                TcpClient connectedClient = await _listener.AcceptTcpClientAsync();

                // If cancellation was requested while waiting for a client
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    connectedClient.Close();
                    _connectionSemaphore.Release(); // Release the slot we took
                    break;
                }

                string clientEndpoint =
                    connectedClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
                int activeConnections =
                    _maxConcurrentConnections - _connectionSemaphore.CurrentCount;
                log?.Information(
                    "Client {ClientEndpoint} connected. Active connections: {ActiveConnections}/{MaxConnections}",
                    clientEndpoint,
                    activeConnections,
                    _maxConcurrentConnections
                );

                // Handle the client in a new task, so we don't block the listener loop
                // Pass the token so client handling can also be cancelled
                _ = HandleClientAsync(connectedClient, _cancellationTokenSource.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // This is expected when cancellation is requested
            log?.Information("Server listening was canceled.");
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error in listening loop");
        }
        finally
        {
            _listener.Stop();
            log?.Information("Server stopped listening.");

            _connectionSemaphore.Dispose();
        }
    }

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
                    log?.Warning(
                        "Failed to create client handler for {ClientEndpoint}",
                        clientEndpoint
                    );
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
                            log?.Information(
                                "Client {ClientEndpoint} disconnected or error reading message",
                                clientEndpoint
                            );
                            break;
                        }

                        // Process the message
                        log?.Debug(
                            "Received message from {ClientEndpoint}: {Message}",
                            clientEndpoint,
                            message
                        ); // Example response logic
                        if (message.CommandType == Message.Command.PING)
                        {
                            await clientHandler.SendAsync(Response.PONG);
                            log?.Debug("Sent PONG response to {ClientEndpoint}", clientEndpoint);
                        }
                        else if (message.CommandType == Message.Command.SHUTDOWN)
                        {
                            log?.Information(
                                "Shutdown command received from {ClientEndpoint}. Stopping server...",
                                clientEndpoint
                            );
                            Stop();
                            break;
                        }
                    }
                    catch (IOException)
                    {
                        // Client disconnected during message handling
                        log?.Information(
                            "Client {ClientEndpoint} disconnected during communication",
                            clientEndpoint
                        );
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        // Socket was closed
                        log?.Information(
                            "Connection to client {ClientEndpoint} was closed",
                            clientEndpoint
                        );
                        break;
                    }
                }
            }
        }
        catch (IOException ex)
        {
            // Typically happens if client disconnects abruptly
            log?.Warning(ex, "IO Error with client {ClientEndpoint}", clientEndpoint);
        }
        catch (SocketException ex)
        {
            log?.Warning(ex, "Socket error with client {ClientEndpoint}", clientEndpoint);
        }
        catch (ObjectDisposedException ex)
        {
            log?.Warning(ex, "Connection to client {ClientEndpoint} was closed", clientEndpoint);
        }
        catch (OperationCanceledException)
        {
            log?.Information("Client {ClientEndpoint} handling canceled", clientEndpoint);
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error handling client {ClientEndpoint}", clientEndpoint);
        }
        finally
        {
            log?.Information("Client {ClientEndpoint} disconnected", clientEndpoint);

            // IMPORTANT: Release the semaphore slot
            _connectionSemaphore.Release();

            // Calculate active connections AFTER releasing the semaphore
            int activeConnections = _maxConcurrentConnections - _connectionSemaphore.CurrentCount;

            log?.Information(
                "Connection slot released for {ClientEndpoint}. Available slots: {AvailableSlots}/{MaxConnections}. Active connections: {ActiveConnections}",
                clientEndpoint,
                _connectionSemaphore.CurrentCount,
                _maxConcurrentConnections,
                activeConnections
            );
        }
    }

    public void Stop()
    {
        log?.Information("Stopping server...");
        _cancellationTokenSource.Cancel();
    }

    public static async Task Main(string[] args)
    {
        // Example Usage
        string ipAddress = "127.0.0.1"; // Listen on localhost
        int port = 8888;
        int maxConnections = 2; // Set your desired limit N here (2 points for this!)

        // Initialize logger
        var logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .CreateLogger();

        ConcurrentServer server = new ConcurrentServer(ipAddress, port, maxConnections).SetLogger(
            logger
        );

        logger.Information("Server starting...");

        // Create a manual reset event to wait for termination signal
        var waitForTermination = new ManualResetEvent(false);

        // Set up console cancel handler
        Console.CancelKeyPress += (sender, e) =>
        {
            logger.Information("Shutdown signal received");
            e.Cancel = true; // Prevent immediate termination
            waitForTermination.Set();
        };

        // Run the server
        Task serverTask = server.StartAsync();

        // Wait for termination signal
        waitForTermination.WaitOne();

        server.Stop();
        await serverTask; // Wait for the server to shut down gracefully
    }
}
