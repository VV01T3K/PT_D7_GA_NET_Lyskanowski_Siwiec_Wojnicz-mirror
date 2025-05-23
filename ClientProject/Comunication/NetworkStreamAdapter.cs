using System.IO;
using System.Net.Sockets;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace ClientProject.Comunication;

public class NetworkStreamAdapter : NetworkStream
{
    private CancellationToken Token;
    public static readonly JsonSerializerSettings JsonOptions = new()
    {
        Formatting = Formatting.None,
        NullValueHandling = NullValueHandling.Ignore,
        TypeNameHandling = TypeNameHandling.Auto,
    };

    public NetworkStreamAdapter(TcpClient client, CancellationToken? token = null)
        : base(client.Client) => Token = token ?? CancellationToken.None;

    public async Task WriteObjectAsync<T>(T obj)
    {
        try
        {
            string json = JsonConvert.SerializeObject(obj, JsonOptions);
            byte[] jsonBytes = System.Text.Encoding.UTF8.GetBytes(json);

            byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);
            await base.WriteAsync(lengthBytes, Token);
            await base.WriteAsync(jsonBytes, Token);
            await base.FlushAsync(Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException("Failed to write object to network stream", ex);
        }
    }

    public async Task<T?> ReadObjectAsync<T>()
    {
        try
        {
            byte[] lengthBytes = new byte[4];
            await ReadExactAsync(lengthBytes, 4);

            int length = BitConverter.ToInt32(lengthBytes, 0);

            const int maxSize = 5 * 1024 * 1024; // 5MB limit
            if (length < 0 || length > maxSize)
                throw new InvalidDataException($"Invalid message length: {length}");

            byte[] jsonBytes = new byte[length];
            await ReadExactAsync(jsonBytes, length);

            string json = System.Text.Encoding.UTF8.GetString(jsonBytes);
            return JsonConvert.DeserializeObject<T>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new InvalidOperationException("Failed to read object from network stream", ex);
        }
    }

    private async Task ReadExactAsync(byte[] buffer, int count)
    {
        int totalBytesRead = 0;
        while (totalBytesRead < count)
        {
            int bytesRead = await base.ReadAsync(
                buffer,
                totalBytesRead,
                count - totalBytesRead,
                Token
            );

            if (bytesRead == 0)
                throw new EndOfStreamException("Connection closed before all data was read");

            totalBytesRead += bytesRead;
        }
    }
}
