using System.Net.Sockets;
using Serilog;

namespace ClientProject.Comunication;

public interface IMessenger
{
    bool IsConnected();

    Task<Response> AwaitResponseAsync();
    Task<Message> AwaitMessageAsync();

    Task SendAsync(Response response);
    Task<Response> SendAsync(Message message);
    Task<Response> SendAsync(Message.Command command);

    IMessenger Disconnect();
}

public abstract class ClientBase : IMessenger
{
    protected TcpClient? client;
    protected NetworkStreamAdapter stream = null!;
    protected ILogger? log;

    public bool IsConnected()
    {
        if (client == null || !client.Connected || stream == null)
            return false;
        return true;
    }

    public async Task<Response> AwaitResponseAsync()
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to await response but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            var response = await stream.ReadObjectAsync<Response>();
            log?.Information("Received response: {Response}", response);
            return response;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting response.");
            return Response.ERROR;
        }
    }

    public async Task<Message> AwaitMessageAsync()
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to await message but client is not connected.");
            return null!;
        }

        try
        {
            var message = await stream.ReadObjectAsync<Message>();
            if (message != null)
                log?.Information("Received message: {Message}", message);
            return message!;
        }
        catch (OperationCanceledException ex)
        {
            log?.Error(ex, "Client/Server closed");
            client?.Client.Close();
            return null!;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting message.");
            return null!;
        }
    }

    public async Task SendAsync(Response response)
    {
        if (!IsConnected())
        {
            log?.Error("Not connected to server.");
            return;
        }

        try
        {
            await stream.WriteObjectAsync(response);
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending response.");
            return;
        }

        log?.Information("Sent response: {Response}", response);
    }

    public async Task<Response> SendAsync(Message message)
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to send message but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            await stream.WriteObjectAsync(message);
            log?.Information("Sent message: {Message}", message);
            return await AwaitResponseAsync();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message.");
            return Response.ERROR;
        }
    }

    public async Task<Response> SendAsync(Message.Command command)
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to send message but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            var message = new Message(command);
            await stream.WriteObjectAsync(message);
            log?.Information("Sent message: {Message}", message);
            return await AwaitResponseAsync();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message.");
            return Response.ERROR;
        }
    }

    public IMessenger Disconnect()
    {
        if (!IsConnected())
        {
            log?.Warning("Client is already disconnected.");
            return this;
        }

        try
        {
            client?.Close();
            stream?.Close();
            client = null;
            stream = null!;
            log?.Information("Disconnected from server.");
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while disconnecting from server.");
        }

        return this;
    }
}