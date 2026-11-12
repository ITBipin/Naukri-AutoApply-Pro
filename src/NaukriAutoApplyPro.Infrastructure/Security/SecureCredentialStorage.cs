using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace NaukriAutoApplyPro.Infrastructure.Security;

public interface ISecureCredentialStorage
{
    void SaveCredential(string key, string secret);
    string? GetCredential(string key);
    void DeleteCredential(string key);
}

public class DpapiCredentialStorage : ISecureCredentialStorage
{
    private readonly ILogger<DpapiCredentialStorage> _logger;
    private readonly string _storageDirectory;

    public DpapiCredentialStorage(ILogger<DpapiCredentialStorage> logger)
    {
        _logger = logger;
        _storageDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NaukriAutoApplyPro", "Secure");

        if (!Directory.Exists(_storageDirectory))
        {
            Directory.CreateDirectory(_storageDirectory);
        }
    }

    public void SaveCredential(string key, string secret)
    {
        try
        {
            var rawBytes = Encoding.UTF8.GetBytes(secret);
            var encrypted = ProtectedData.Protect(rawBytes, null, DataProtectionScope.CurrentUser);
            var filePath = Path.Combine(_storageDirectory, $"{SanitizeKey(key)}.bin");
            File.WriteAllBytes(filePath, encrypted);
            _logger.LogInformation("Credential successfully saved securely under key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to protect credential for key: {Key}", key);
            throw;
        }
    }

    public string? GetCredential(string key)
    {
        try
        {
            var filePath = Path.Combine(_storageDirectory, $"{SanitizeKey(key)}.bin");
            if (!File.Exists(filePath))
            {
                return null;
            }

            var encrypted = File.ReadAllBytes(filePath);
            var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(decrypted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt credential for key: {Key}", key);
            return null;
        }
    }

    public void DeleteCredential(string key)
    {
        var filePath = Path.Combine(_storageDirectory, $"{SanitizeKey(key)}.bin");
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
            _logger.LogInformation("Credential deleted: {Key}", key);
        }
    }

    private static string SanitizeKey(string key)
    {
        return string.Concat(key.Split(Path.GetInvalidFileNameChars()));
    }
}

