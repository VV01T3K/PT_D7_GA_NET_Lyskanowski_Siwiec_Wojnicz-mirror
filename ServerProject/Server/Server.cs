using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.Sockets;
using ClientProject.Comunication;
using ClientProject.ExampleObjects;
using Serilog;

namespace ServerProject;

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
                if (ConnectionSemaphore.CurrentCount == 0)
                {
                    var pendingClient = await Listener!.AcceptTcpClientAsync().WaitAsync(Cts.Token);
                    string pendingEndpoint =
                        pendingClient.Client.RemoteEndPoint?.ToString() ?? "unknown";
                    log?.Warning(
                        "Client {Endpoint} connection refused - maximum connections reached ({Max})",
                        pendingEndpoint,
                        MaxConnections
                    );

                    try
                    {
                        await new ClientHandler()
                            .Connect(pendingClient)
                            .SendAsync(Response.CONNECTION_REFUSED);
                    }
                    finally
                    {
                        pendingClient.Close();
                    }
                    continue;
                }

                await ConnectionSemaphore.WaitAsync(Cts.Token);

                var client = await Listener!.AcceptTcpClientAsync().WaitAsync(Cts.Token);

                string endpoint = client.Client.RemoteEndPoint?.ToString() ?? "unknown";
                log?.Information(
                    "Client {Endpoint} connected. Active: {Active}/{Max}",
                    endpoint,
                    MaxConnections - ConnectionSemaphore.CurrentCount,
                    MaxConnections
                );

                _ = ProcessClientAsync(client, endpoint);
            }
            catch (OperationCanceledException)
            {
                log?.Information("Accept operation was canceled.");
                ConnectionSemaphore.Release();
                break;
            }
            catch (ObjectDisposedException ex)
            {
                log?.Information("Listener was closed: {Message}", ex.Message);
                ConnectionSemaphore.Release();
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
        string clientName = "Unknown";
        try
        {
            using (client)
            {
                var handler = new ClientHandler()
                    .SetLogger(log)
                    .SetCancellationToken(Cts?.Token ?? CancellationToken.None)
                    .Connect(client);

                await handler.SendAsync(Response.CONNECTION_ACCEPTED);

                var ClientName = await handler.AwaitMessageAsync();

                clientName = ClientName?.Payload?.ToString() ?? "Unknown";

                await handler.SendAsync(Response.OK);

                lock (ActiveClients)
                {
                    ActiveClients.Add(client);
                    ActiveClientsList.Add(clientName + " - " + endpoint);
                }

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
                ActiveClientsList.Remove(clientName + " - " + endpoint);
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
                    if (!await ProcessMessage(handler, message))
                        return;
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
            case Message.Command.INCREMENT:
            case Message.Command.DECREMENT:

                if (
                    message.Payload == null
                    || message is not Message
                    || message.Payload is not Tuple<NumericObject, string> payload
                )
                {
                    await handler.SendAsync(Response.ERROR);
                    return true;
                }

                var obj = payload.Item1;
                var propName = payload.Item2;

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
                    await Task.Delay(5000);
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
