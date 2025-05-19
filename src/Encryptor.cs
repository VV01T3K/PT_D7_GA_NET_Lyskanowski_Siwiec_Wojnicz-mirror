using System.IO;
using System.Security.Cryptography;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.Encryption;

public class Encryptor
{
    private const int KEY_SIZE = 256;
    private const int IV_SIZE = 12;
    private const int TAG_SIZE = 128;
    private const int BYTE_AMOUNT = 4096;
    private const int BLOCK_SIZE = 16;

    public delegate void ProgressReporter(long read, long total);

    private static ProgressReporter? _reporter;

    public static void setProgressReporter(ProgressReporter reporter)
    {
        Encryptor._reporter = reporter;
    }
    
    public static String GenerateKey()
    {
        byte[] key = new byte[KEY_SIZE];
        RandomNumberGenerator.Fill(key);
        return Convert.ToBase64String(key);
    }

    public static string GenerateIV()
    {
        byte[] iv = new byte[IV_SIZE];
        RandomNumberGenerator.Fill(iv);
        return Convert.ToBase64String(iv);
    }

    public void EncryptObject(string objectInputPath, string encryptedOutputPath, string encryptionKey, string encryptionIv)
    {
        byte[] key = Convert.FromBase64String(encryptionKey);
        byte[] iv = Convert.FromBase64String(encryptionIv);
        long fileLength = new FileInfo(objectInputPath).Length;
        using var inputStream = new FileStream(objectInputPath, FileMode.Open, FileAccess.Read, FileShare.Read );
        using var outputStream = new FileStream(encryptedOutputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.IV = iv;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = key;
        outputStream.Write(iv, 0, iv.Length);
        using (CryptoStream crypto = new CryptoStream(outputStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
        {
            byte[] buffer = new byte[BYTE_AMOUNT];
            long totalRead = 0;
            int bytesRead;
            while ((bytesRead = inputStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                crypto.Write(buffer, 0, bytesRead);
                totalRead += bytesRead;
                _reporter?.Invoke(totalRead, fileLength);
            }
        }
        
    }

    public void DecryptObject(string encryptedInputPath, string objectOutputPath, string encryptionKey)
    {
        byte[] key = Convert.FromBase64String(encryptionKey);
        using var inputStream = new FileStream(encryptedInputPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var outputStream = new FileStream(objectOutputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        byte[] iv = new byte[IV_SIZE];
        if (inputStream.Read(iv, 0, iv.Length) < IV_SIZE)
        {
            throw new Exception("Invalid iv");
        }

        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        long encryptedDataLength = inputStream.Length - iv.Length;
        using (CryptoStream crypto = new CryptoStream(inputStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
        {
            byte[] buffer = new byte[BYTE_AMOUNT];
            long totalRead = 0;
            int bytesRead;
            while ((bytesRead = crypto.Read(buffer, 0, buffer.Length)) > 0)
            {
                outputStream.Write(buffer, 0, bytesRead);
                totalRead += bytesRead;
                _reporter?.Invoke(totalRead, encryptedDataLength);
            }
        }

    }
}