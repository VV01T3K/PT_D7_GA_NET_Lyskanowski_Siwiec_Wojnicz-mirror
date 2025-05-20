using System.IO;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Query;

public class Producer
{
    private Random _rng = new();

    private ulong generateRandomLong()
    {
        var buffer = new byte[8];
        _rng.NextBytes(buffer);
        return BitConverter.ToUInt32(buffer, 0);
    }

    public Queue<IConsumerQuery> readQueue()
    {
        var queries = new Queue<IConsumerQuery>();
        for (var i = 0; i < 10; i++)
        {
            var value = generateRandomLong();
            queries.Enqueue(new PrimeCheckExecutor(value));
        }

        return queries;
    }
}
