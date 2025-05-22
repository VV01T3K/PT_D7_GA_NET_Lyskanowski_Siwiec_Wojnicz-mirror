using System.Net; // Added for IPEndPoint
using System.Net.Sockets;
using Serilog;
using ServerProject.Communication;

namespace ClientProject;

public class Client : IMessenger
{
    private readonly string serverIpAddress;
    private readonly int serverPort;

    private TcpClient client; // Removed readonly to allow reassignment
    private NetworkStreamAdapter stream; // Removed readonly to allow reassignment
    private readonly ILogger? log;

    public Client(string serverIpAddress, int serverPort, ILogger? log = null)
    {
        this.serverIpAddress = serverIpAddress;
        this.serverPort = serverPort;
        this.log = log;

        client = new TcpClient(serverIpAddress, serverPort);
        stream = new NetworkStreamAdapter(client);
    }

    public bool IsConnected => client.Connected;

    public Response AwaitResponse()
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to await response but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = stream.read().Result;
            Response response = Response.Decode(payload);
            log?.Information("Received response: {Response}", response);
            return response;
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while awaiting response from client.");
            throw;
        }
    }

    public void Send(Response response)
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to send response but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
        }

        try
        {
            byte[] payload = response.Encode();
            stream.write(payload).Wait();
            log?.Information("Sent response: {Response}", response);
        }
        catch (Exception ex)
        {
            log?.Error(ex, "Error while sending response to client.");
            throw;
        }
    }

    public void Send(Response.Type response) => Send(new Response(response));

    public Response Send(Message message)
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to send message but client is not connected.");
            throw new InvalidOperationException("Client is not connected.");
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
            throw;
        }
    }

    public Response Send(Message.Command message) => Send(new Message(message));

    public Message ReceiveMessage()
    {
        if (!IsConnected)
        {
            log?.Warning("Attempted to receive message but client is not connected.");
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
            log?.Error(ex, "Error while receiving message from client.");
            throw;
        }
    }

    public IMessenger Reconnect()
    {
        if (client.Connected)
        {
            log?.Information("Reconnect called but client is already connected.");
            return this;
        }

        // Save remote endpoint before closing
        var remoteEndPoint = client.Client.RemoteEndPoint as IPEndPoint;
        if (remoteEndPoint == null)
        {
            log?.Error("Cannot determine remote endpoint for reconnection.");
            throw new InvalidOperationException(
                "Cannot determine remote endpoint for reconnection."
            );
        }

        client.Close();
        log?.Information("Closed existing client connection for reconnect.");

        // Recreate TcpClient and NetworkStreamAdapter
        client = new TcpClient();
        client.Connect(remoteEndPoint.Address, remoteEndPoint.Port);
        stream = new NetworkStreamAdapter(client);
        log?.Information("Reconnected to server at {RemoteEndPoint}", remoteEndPoint);

        return this;
    }

    public IMessenger Disconnect()
    {
        if (client.Connected)
        {
            client.Close();
            log?.Information("Client disconnected.");
        }
        else
        {
            log?.Warning("Client already disconnected.");
        }

        return this;
    }
}
