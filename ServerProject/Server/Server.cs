using System.IO;
using System.Net;
using System.Net.Sockets;
using ClientProject;
using Serilog;

namespace ServerProject;

public class ConcurrentServer
{
    private readonly int _port;
    private readonly int _maxConnections;
    private readonly SemaphoreSlim _connectionSemaphore;
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private ILogger? log;
    private readonly List<TcpClient> _activeClients = new();

    public ConcurrentServer(int port, int maxConnections)
    {
        _port = port;
        _maxConnections = maxConnections;
        _connectionSemaphore = new SemaphoreSlim(maxConnections, maxConnections);
        _cts = new CancellationTokenSource();
    }

    public ConcurrentServer SetLogger(ILogger logger)
    {
        log = logger;
        return this;
    }

    public async Task StartAsync()
    {
        if (_cts == null || _cts.IsCancellationRequested)
        {
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
        }

        if (_listener == null)
        {
            _listener = new TcpListener(IPAddress.Any, _port);
        }

        try
        {
            _listener?.Dispose();
            _listener = new TcpListener(IPAddress.Any, _port);
            _listener.Start();
            log?.Information(
                "Server started on port {Port}. Max connections: {MaxConnections}",
                _port,
                _maxConnections
            );
        }
        catch (SocketException ex)
        {
            log?.Error(ex, "Failed to start server on port {Port}: {Message}", _port, ex.Message);
            return;
        }

        try
        {
            await AcceptClientsAsync();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error in server listening loop");
        }
        finally
        {
            _listener?.Stop();
            log?.Information("Server stopped listening.");
        }
    }

    private async Task AcceptClientsAsync()
    {
        while (_cts != null && !_cts.Token.IsCancellationRequested)
        {
            try
            {
                await _connectionSemaphore.WaitAsync(_cts.Token);
                var acceptTask = _listener!.AcceptTcpClientAsync();
                var timeoutTask = Task.Delay(1000, _cts.Token);

                var completedTask = await Task.WhenAny(acceptTask, timeoutTask);

                if (_cts.Token.IsCancellationRequested)
                {
                    _connectionSemaphore.Release();
                    break;
                }

                if (completedTask == acceptTask)
                {
                    var client = await acceptTask;
                    client.Client.SetSocketOption(
                        SocketOptionLevel.Socket,
                        SocketOptionName.DontLinger,
                        true
                    );

                    string endpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
                    log?.Information(
                        "Client {Endpoint} connected. Active: {Active}/{Max}",
                        endpoint,
                        _maxConnections - _connectionSemaphore.CurrentCount,
                        _maxConnections
                    );

                    _ = ProcessClientAsync(client, endpoint);
                }
                else
                {
                    _connectionSemaphore.Release();
                }
            }
            catch (OperationCanceledException)
            {
                log?.Information("Accept operation was canceled.");
                break;
            }
            catch (ObjectDisposedException ex)
            {
                log?.Information("Listener was closed: {Message}", ex.Message);
                break;
            }
            catch (Exception ex)
            {
                log?.Error(ex, "Error while accepting client connections");
                _connectionSemaphore.Release();
            }
        }
    }

    private async Task ProcessClientAsync(TcpClient client, string endpoint)
    {
        try
        {
            lock (_activeClients)
            {
                _activeClients.Add(client);
            }

            using (client)
            {
                var handler = new ClientHandler()
                    .SetLogger(log)
                    .SetCancellationToken(_cts?.Token ?? CancellationToken.None)
                    .Connect(client);

                await HandleClientMessagesAsync(handler, endpoint);
            }
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error handling client {Endpoint}", endpoint);
        }
        finally
        {
            lock (_activeClients)
            {
                _activeClients.Remove(client);
            }

            _connectionSemaphore.Release();

            if (!(_cts?.Token.IsCancellationRequested) ?? false)
                log?.Information(
                    "Client {Endpoint} disconnected. Available slots: {Slots}/{Max}",
                    endpoint,
                    Math.Min(_connectionSemaphore.CurrentCount + 1, _maxConnections),
                    _maxConnections
                );
        }
    }

    private async Task HandleClientMessagesAsync(ClientHandler handler, string endpoint)
    {
        try
        {
            while (_cts != null && !_cts.Token.IsCancellationRequested)
            {
                try
                {
                    var message = await handler.AwaitMessageAsync();
                    if (message == null)
                        return;

                    switch (message.CommandType)
                    {
                        case Message.Command.PING:
                            await handler.SendAsync(Response.PONG);
                            break;
                        case Message.Command.SHUTDOWN:
                            Stop();
                            return;
                    }
                }
                catch (OperationCanceledException)
                {
                    log?.Information(
                        "Message handling for client {Endpoint} was canceled",
                        endpoint
                    );
                    return;
                }
                catch (IOException ex)
                {
                    log?.Information(ex, "Client {Endpoint} connection broken", endpoint);
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error processing message from client {Endpoint}", endpoint);
        }
    }

    public void Stop()
    {
        log?.Information("Server stopping...");

        _cts?.Cancel();

        try
        {
            _listener?.Stop();

            _listener = null;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error stopping TCP listener");
        }

        log?.Information("Server stopped.");
    }
}
