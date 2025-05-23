using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClientProject.Comunication;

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
