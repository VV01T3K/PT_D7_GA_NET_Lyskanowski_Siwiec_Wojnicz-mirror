using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Serilog;

namespace ClientProject;

public interface IMessenger
{
    bool IsConnected();

    Task<Response> AwaitResponseAsync();
    Task<Message> AwaitMessageAsync();

    Task SendAsync(Response response);
    Task<Response> SendAsync(Message message);
    Task<Response> SendAsync(Message.Command command);

    Task<IMessenger> DisconnectAsync();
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
            log?.Error(ex, "Error while awaiting response from client.");
            return Response.ERROR;
        }
    }

    public async Task<Message> AwaitMessageAsync()
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to await message but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            var message = await stream.ReadObjectAsync<Message>();
            log?.Information("Received message: {Message}", message);
            return message!;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting message from client.");
            throw new InvalidOperationException("Error while awaiting message.", ex);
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
            log?.Error(ex, "Error while sending response to client.");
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
            log?.Error(ex, "Error while sending message to client.");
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
            Message message = new Message(command);
            await stream.WriteObjectAsync(message);
            log?.Information("Sent message: {Message}", message);
            return await AwaitResponseAsync();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message to client.");
            return Response.ERROR;
        }
    }

    public async Task<IMessenger> DisconnectAsync()
    {
        if (client == null)
        {
            log?.Warning("Client is already disconnected.");
            return this;
        }

        try
        {
            // Using Task.Run here because TcpClient.Close() is synchronous
            await Task.Run(() => client.Close());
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

public enum Response
{
    OK,
    PONG,
    ERROR,
    TIMEOUT,
    SERVER_BUSY,
}

public class Message
{
    public enum Command
    {
        SHUTDOWN,
        PING,
        CLEAR_LOGS,
        INCREMENT,
    }

    public Command CommandType { get; set; }
    public object? Payload { get; set; }
    public Type? PayloadType
    {
        get
        {
            if (Payload == null)
                return null;
            return Payload.GetType();
        }
    }

    public Message(Command commandType, object? payload = null) =>
        (CommandType, Payload) = (commandType, payload);

    public override string ToString() => Enum.GetName(typeof(Command), CommandType) ?? "Unknown";
}

public class NetworkStreamAdapter : NetworkStream
{
    private CancellationToken Token;

    public NetworkStreamAdapter(TcpClient client, CancellationToken? token = null)
        : base(client.Client) => Token = token ?? CancellationToken.None;

    // Helper method to write an object to the network stream
    public async Task WriteObjectAsync<T>(T obj)
    {
        // Serialize the object to JSON
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(obj);

        // First write the length of the data
        byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);
        await base.WriteAsync(lengthBytes);

        // Then write the actual data
        await base.WriteAsync(jsonBytes);
        await base.FlushAsync();
    }

    // Helper method to read an object from the network stream
    public async Task<T?> ReadObjectAsync<T>()
    {
        // Read the length prefix (4 bytes for int)
        byte[] lengthBytes = new byte[4];
        int bytesRead = await base.ReadAsync(lengthBytes, 0, 4, Token);

        if (bytesRead < 4)
            return default; // Connection closed or error

        int length = BitConverter.ToInt32(lengthBytes, 0);

        // Read the JSON data
        byte[] jsonBytes = new byte[length];
        bytesRead = await base.ReadAsync(jsonBytes, 0, length, Token);

        if (bytesRead < length)
            return default; // Connection closed or error

        // Deserialize and return
        return JsonSerializer.Deserialize<T>(jsonBytes);
    }
}
