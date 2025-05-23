using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ClientProject.Comunication;
using ClientProject.ExampleObjects;
using Serilog;

namespace ClientProject;

public class Server
{
    private readonly int Port;
    private readonly int MaxConnections;
    private readonly SemaphoreSlim ConnectionSemaphore;
    private TcpListener? Listener;
    private CancellationTokenSource? Cts;
    private ILogger? log;
    private readonly List<TcpClient> ActiveClients = new();
    private readonly ObservableCollection<string> ActiveClientsList;

    public Server(int port, int maxConnections, ObservableCollection<string> activeClients)
    {
        ActiveClientsList = activeClients;
        Port = port;
        MaxConnections = maxConnections;
        ConnectionSemaphore = new SemaphoreSlim(maxConnections, maxConnections);
        Cts = new CancellationTokenSource();
    }

    public Server SetLogger(ILogger logger)
    {
        log = logger;
        return this;
    }

    public async Task StartAsync()
    {
        if (Cts == null || Cts.IsCancellationRequested)
        {
            Cts?.Dispose();
            Cts = new CancellationTokenSource();
        }

        if (Listener == null)
        {
            Listener = new TcpListener(IPAddress.Any, Port);
        }

        try
        {
            Listener?.Dispose();
            Listener = new TcpListener(IPAddress.Any, Port);
            Listener.Start();
            log?.Information(
                "Server started on port {Port}. Max connections: {MaxConnections}",
                Port,
                MaxConnections
            );
        }
        catch (SocketException ex)
        {
            log?.Error(ex, "Failed to start server on port {Port}: {Message}", Port, ex.Message);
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
            Listener?.Stop();
            log?.Information("Server stopped listening.");
        }
    }

    private async Task AcceptClientsAsync()
    {
        while (Cts != null && !Cts.Token.IsCancellationRequested)
        {
            try
            {
                await ConnectionSemaphore.WaitAsync(Cts.Token);
                var acceptTask = Listener!.AcceptTcpClientAsync();
                var timeoutTask = Task.Delay(1000, Cts.Token);

                var completedTask = await Task.WhenAny(acceptTask, timeoutTask);

                if (Cts.Token.IsCancellationRequested)
                {
                    ConnectionSemaphore.Release();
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
                        MaxConnections - ConnectionSemaphore.CurrentCount,
                        MaxConnections
                    );

                    _ = ProcessClientAsync(client, endpoint);
                }
                else
                {
                    ConnectionSemaphore.Release();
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
                ConnectionSemaphore.Release();
            }
        }
    }

    private async Task ProcessClientAsync(TcpClient client, string endpoint)
    {
        try
        {
            lock (ActiveClients)
            {
                ActiveClients.Add(client);
                ActiveClientsList.Add(endpoint);
            }

            using (client)
            {
                var handler = new ClientHandler()
                    .SetLogger(log)
                    .SetCancellationToken(Cts?.Token ?? CancellationToken.None)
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
            lock (ActiveClients)
            {
                ActiveClients.Remove(client);
                ActiveClientsList.Remove(endpoint);
            }

            ConnectionSemaphore.Release();

            if (!(Cts?.Token.IsCancellationRequested) ?? false)
                log?.Information(
                    "Client {Endpoint} disconnected. Available slots: {Slots}/{Max}",
                    endpoint,
                    Math.Min(ConnectionSemaphore.CurrentCount + 1, MaxConnections),
                    MaxConnections
                );
        }
    }

    private async Task HandleClientMessagesAsync(ClientHandler handler, string endpoint)
    {
        try
        {
            while (Cts != null && !Cts.Token.IsCancellationRequested)
            {
                try
                {
                    var message = await handler.AwaitMessageAsync();
                    if (message == null)
                        return;
                    bool flowControl = await ProcessMessage(handler, message);
                    if (!flowControl)
                    {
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

    private async Task<bool> ProcessMessage(ClientHandler handler, Message message)
    {
        switch (message.CommandType)
        {
            case Message.Command.PING:
                await handler.SendAsync(Response.PONG);
                break;
            case Message.Command.SHUTDOWN:
                Stop();
                return false;
            case Message.Command.INCREMENT:
            case Message.Command.DECREMENT: // Handle the fact that System.Text.Json deserializes to JsonElement
                IncDecPayload payload;
                if (message.Payload is IncDecPayload directPayload)
                {
                    payload = directPayload;
                }
                else if (message.Payload is System.Text.Json.JsonElement jsonElement)
                {
                    // Convert JsonElement to IncDecPayload
                    string? propertyName = jsonElement.GetProperty("propertyName").GetString();
                    var objData = jsonElement
                        .GetProperty("obj")
                        .Deserialize<NumericObject>(NetworkStreamAdapter.JsonOptions);

                    if (propertyName != null && objData != null)
                    {
                        payload = new IncDecPayload(propertyName, objData);
                    }
                    else
                    {
                        log?.Error("Failed to deserialize payload properties");
                        await handler.SendAsync(Response.ERROR);
                        return true;
                    }
                }
                else
                {
                    log?.Error(
                        "Unexpected payload type: {PayloadType}",
                        message.Payload?.GetType()
                    );
                    await handler.SendAsync(Response.ERROR);
                    return true;
                }
                var obj = payload.obj;
                var propName = payload.propertyName;

                var prop = typeof(NumericObject).GetProperty(propName);
                if (prop != null && prop.CanRead && prop.CanWrite)
                {
                    var currentValue = (int)prop.GetValue(obj)!;
                    var newValue =
                        message.CommandType == Message.Command.INCREMENT
                            ? currentValue + 1
                            : currentValue - 1;
                    prop.SetValue(obj, newValue);
                    log?.Information(
                        "Client {Command} {Property} from {OldValue} to {NewValue}",
                        message.CommandType,
                        propName,
                        currentValue,
                        newValue
                    );
                    await handler.SendAsync(Response.OK);
                    await handler.SendAsync(new Message(Message.Command.SHOW_DIFF, obj));
                }
                else
                {
                    await handler.SendAsync(Response.ERROR);
                }
                break;
        }

        return true;
    }

    public void Stop()
    {
        log?.Information("Server stopping...");

        Cts?.Cancel();

        try
        {
            Listener?.Stop();

            Listener = null;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error stopping TCP listener");
        }

        log?.Information("Server stopped.");
    }
}
