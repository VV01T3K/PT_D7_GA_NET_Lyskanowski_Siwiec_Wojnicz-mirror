using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Serilog;

namespace ClientProject;

public interface IMessenger
{
    bool IsConnected();

    Response AwaitResponse();
    Message AwaitMessage();

    void Send(Response response);
    Response Send(Message message);
    Response Send(Message.Command command);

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

    public Response AwaitResponse()
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to await response but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            byte[] payload = stream.read().Result;
            Response response = ResponseMessage.Decode(payload).Status;
            log?.Information("Received response: {Response}", response);
            return response;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting response from client.");
            return Response.ERROR;
        }
    }

    public Message AwaitMessage()
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to await message but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = stream.read().Result;
            Message message = Message.Decode(payload);
            log?.Information("Received message: {Message}", message);
            return message;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting message from client.");
            throw new InvalidOperationException("Error while awaiting message.", ex);
        }
    }

    public void Send(Response response)
    {
        if (!IsConnected())
        {
            log?.Error("Not connected to server.");
            return;
        }

        byte[] payload = new ResponseMessage(response).Encode();
        stream?.write(payload).Wait();
        log?.Information("Sent response: {Response}", response);
    }

    public Response Send(Message message)
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to send message but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            byte[] payload = message.Encode();
            stream.write(payload).Wait();
            log?.Information("Sent message: {Message}", message);
            return AwaitResponse();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message to client.");
            return Response.ERROR;
        }
    }

    public Response Send(Message.Command command)
    {
        if (!IsConnected())
        {
            log?.Warning("Attempted to send message but client is not connected.");
            return Response.ERROR;
        }

        try
        {
            Message message = new Message(command);
            byte[] payload = message.Encode();
            stream.write(payload).Wait();
            log?.Information("Sent message: {Message}", message);
            return AwaitResponse();
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending message to client.");
            return Response.ERROR;
        }
    }

    public IMessenger Disconnect()
    {
        if (client == null)
        {
            log?.Warning("Client is already disconnected.");
            return this;
        }

        try
        {
            client.Close();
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

public abstract class Sendable<T>
{
    public byte[] Encode() => Encoding.UTF8.GetBytes(JsonSerializer.Serialize(this));

    public static T Decode(byte[] data)
    {
        string json = Encoding.UTF8.GetString(data);
        return JsonSerializer.Deserialize<T>(json)
            ?? throw new InvalidOperationException("Failed to deserialize!");
    }
}

public class Message : Sendable<Message>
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

public enum Response
{
    OK,
    PONG,
    ERROR,
    TIMEOUT,
    SERVER_BUSY,
}

public class ResponseMessage : Sendable<ResponseMessage>
{
    public Response Status { get; init; }

    public ResponseMessage(Response status) => Status = status;

    public override string ToString() => Enum.GetName(typeof(Response), Status) ?? "Unknown";
}

public class NetworkStreamAdapter : NetworkStream
{
    private readonly CancellationTokenSource? cancellationTokenSource;

    public NetworkStreamAdapter(
        TcpClient client,
        CancellationTokenSource? cancellationTokenSource = null
    )
        : base(client.Client)
    {
        this.cancellationTokenSource = cancellationTokenSource;
    }

    public async Task write(byte[] payload)
    {
        byte[] lengthPrefix = BitConverter.GetBytes(payload.Length);

        await base.WriteAsync(
            lengthPrefix,
            0,
            lengthPrefix.Length,
            cancellationTokenSource?.Token ?? default
        );

        await base.WriteAsync(
            payload,
            0,
            payload.Length,
            cancellationTokenSource?.Token ?? default
        );
    }

    public async Task<byte[]> read()
    {
        byte[] lengthPrefix = new byte[sizeof(int)];
        int bytesRead = await base.ReadAsync(
            lengthPrefix,
            0,
            lengthPrefix.Length,
            cancellationTokenSource?.Token ?? default
        );

        if (bytesRead == 0)
            throw new EndOfStreamException("Connection closed by remote host.");

        int length = BitConverter.ToInt32(lengthPrefix, 0);
        byte[] buffer = new byte[length];

        bytesRead = await base.ReadAsync(
            buffer,
            0,
            length,
            cancellationTokenSource?.Token ?? default
        );

        if (bytesRead == 0)
            throw new EndOfStreamException("Connection closed by remote host.");

        return buffer;
    }
}
