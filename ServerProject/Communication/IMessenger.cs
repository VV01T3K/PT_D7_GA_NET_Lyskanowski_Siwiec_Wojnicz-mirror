using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace ServerProject.Communication;

public interface IMessenger
{
    bool IsConnected { get; }

    Response AwaitResponse();
    Message ReceiveMessage();

    void Send(Response response);
    void Send(Response.Type response);

    Response Send(Message message);
    Response Send(Message.Command message);

    IMessenger Reconnect();
    IMessenger Disconnect();
}

public class NetworkStreamAdapter : NetworkStream
{
    private readonly CancellationTokenSource? cancellationTokenSource;

    public NetworkStreamAdapter(TcpClient client)
        : base(client.Client) { }

    public NetworkStreamAdapter(Socket socket)
        : base(socket) { }

    public NetworkStreamAdapter(Socket socket, bool ownsSocket)
        : base(socket, ownsSocket) { }

    public NetworkStreamAdapter(TcpClient client, CancellationTokenSource? cancellationTokenSource)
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

public class Response : Sendable<Response>
{
    public enum Type
    {
        OK,
        ERROR,
        TIMEOUT,
        SERVER_BUSY,
    }

    public Type Status { get; init; }

    public Response(Type status) => Status = status;

    public override string ToString() => Enum.GetName(typeof(Type), Status) ?? "Unknown";
}
