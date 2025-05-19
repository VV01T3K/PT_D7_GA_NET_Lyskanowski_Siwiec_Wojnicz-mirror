using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Encryption;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Query;

public class EncryptQueryExecutor: IConsumerQuery
{
    public void Execute(List<string> args)
    {
        string inputPath = args[0], outPath = args[1], key = args[3];
        new Encryptor().EncryptObject(inputPath, outPath, key, Encryptor.GenerateIV());
    }
}