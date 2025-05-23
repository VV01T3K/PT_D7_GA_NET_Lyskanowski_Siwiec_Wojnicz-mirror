using System.IO;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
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
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting message.");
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
            Message message = new Message(command);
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

    public async Task<IMessenger> DisconnectAsync()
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

public enum Response
{
    OK,
    PONG,
    ERROR,
}

public class Message
{
    public enum Command
    {
        SHUTDOWN,
        PING,
        CLEAR_LOGS,
        INCREMENT,
        DECREMENT,
        SHOW_DIFF,
    }

    public Command CommandType { get; set; }
    public object? Payload { get; set; }

    public Message(Command commandType, object? payload = null) =>
        (CommandType, Payload) = (commandType, payload);

    public override string ToString() => Enum.GetName(typeof(Command), CommandType) ?? "Unknown";
}

public class NetworkStreamAdapter : NetworkStream
{
    private CancellationToken Token;
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        IncludeFields = true,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    public NetworkStreamAdapter(TcpClient client, CancellationToken? token = null)
        : base(client.Client) => Token = token ?? CancellationToken.None;

    public async Task WriteObjectAsync<T>(T obj)
    {
        byte[] jsonBytes = JsonSerializer.SerializeToUtf8Bytes(obj, JsonOptions);
        Console.WriteLine(obj?.ToString() ?? "null");
        Console.WriteLine($"Serialized bytes length: {jsonBytes.Length}");

        byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);
        await base.WriteAsync(lengthBytes);

        await base.WriteAsync(jsonBytes);
        await base.FlushAsync();
    }

    public async Task<T?> ReadObjectAsync<T>()
    {
        byte[] lengthBytes = new byte[4];
        int bytesRead = await base.ReadAsync(lengthBytes, 0, 4, Token);

        if (bytesRead < 4)
            return default;

        int length = BitConverter.ToInt32(lengthBytes, 0);

        byte[] jsonBytes = new byte[length];
        bytesRead = await base.ReadAsync(jsonBytes, 0, length, Token);

        if (bytesRead < length)
            return default;

        return JsonSerializer.Deserialize<T>(jsonBytes, JsonOptions);
    }
}
