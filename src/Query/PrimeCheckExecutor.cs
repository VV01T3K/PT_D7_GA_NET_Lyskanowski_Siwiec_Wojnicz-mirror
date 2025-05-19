namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Query;

public class PrimeCheckExecutor : IConsumerQuery
{
    private ulong n;

    public PrimeCheckExecutor(ulong number)
    {
        n = number;
    }

    public void Execute()
    {
        var isPrime = true;
        for (ulong i = 2; i < n; i++)
            if (n % i != 0)
                // Console.WriteLine($"Liczba {n} ma dzielnik {i}");
                isPrime = false;

        Console.WriteLine("Koniec");
        if (isPrime)
            Console.WriteLine($"Liczba {n} jest pierwsza");
    }
}