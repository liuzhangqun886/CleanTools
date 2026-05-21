using System.Runtime.Versioning;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Detection;

/// <summary>
/// 数字签名验证信息
/// </summary>
public class SignatureInfo
{
    /// <summary>是否有数字签名</summary>
    public bool HasSignature { get; set; }

    /// <summary>签名是否有效</summary>
    public bool IsValid { get; set; }

    /// <summary>签名者名称（Subject CN）</summary>
    public string? SignerName { get; set; }

    /// <summary>签名者完整信息</summary>
    public string? SignerSubject { get; set; }

    /// <summary>颁发者名称</summary>
    public string? IssuerName { get; set; }

    /// <summary>证书序列号</summary>
    public string? SerialNumber { get; set; }

    /// <summary>证书有效期开始</summary>
    public DateTime? NotBefore { get; set; }

    /// <summary>证书有效期结束</summary>
    public DateTime? NotAfter { get; set; }

    /// <summary>错误信息（如果验证失败）</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>静态空签名实例</summary>
    public static SignatureInfo NoSignature => new()
    {
        HasSignature = false,
        IsValid = false
    };
}

/// <summary>
/// 数字签名验证器
/// 使用 X509Certificate2 读取 PE 文件的 Authenticode 签名
/// </summary>
[SupportedOSPlatform("windows")]
public class SignatureVerifier
{
    private readonly ILogger? _logger;
    private readonly Dictionary<string, SignatureInfo> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _cacheLock = new();

    public SignatureVerifier(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 验证文件的数字签名
    /// </summary>
    public SignatureInfo Verify(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            return SignatureInfo.NoSignature;
        }

        // 检查缓存
        lock (_cacheLock)
        {
            if (_cache.TryGetValue(filePath, out var cached))
                return cached;
        }

        var result = VerifyInternal(filePath);

        // 存入缓存
        lock (_cacheLock)
        {
            _cache[filePath] = result;
        }

        return result;
    }

    private SignatureInfo VerifyInternal(string filePath)
    {
        try
        {
            // 检查文件扩展名是否为可执行文件
            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext != ".exe" && ext != ".dll" && ext != ".sys" && ext != ".ocx" && ext != ".msi")
            {
                return SignatureInfo.NoSignature;
            }

            // 使用 X509Certificate2 读取签名
            X509Certificate2? cert = null;
            try
            {
                cert = new X509Certificate2(filePath);
            }
            catch (Exception)
            {
                // 无法读取证书，尝试使用 CreateFromSignedFile
                try
                {
                    var baseCert = X509Certificate.CreateFromSignedFile(filePath);
                    cert = new X509Certificate2(baseCert);
                }
                catch
                {
                    // 文件没有签名
                    return SignatureInfo.NoSignature;
                }
            }

            if (cert == null)
            {
                return SignatureInfo.NoSignature;
            }

            using (cert)
            {
                var signerName = ExtractCommonName(cert.Subject);
                var issuerName = ExtractCommonName(cert.Issuer);

                var result = new SignatureInfo
                {
                    HasSignature = true,
                    IsValid = DateTime.Now >= cert.NotBefore && DateTime.Now <= cert.NotAfter,
                    SignerName = signerName,
                    SignerSubject = cert.Subject,
                    IssuerName = issuerName,
                    SerialNumber = cert.SerialNumber,
                    NotBefore = cert.NotBefore,
                    NotAfter = cert.NotAfter
                };

                _logger?.LogDebug("签名验证: {File} -> {Signer}, Valid={Valid}",
                    Path.GetFileName(filePath), signerName, result.IsValid);

                return result;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "签名验证失败: {File}", filePath);
            return new SignatureInfo
            {
                HasSignature = false,
                IsValid = false,
                ErrorMessage = ex.Message
            };
        }
    }

    /// <summary>
    /// 从 Subject 或 Issuer 中提取 CN（Common Name）
    /// </summary>
    private static string? ExtractCommonName(string? subject)
    {
        if (string.IsNullOrEmpty(subject))
            return null;

        // 格式类似: CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US
        var parts = subject.Split(',');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (trimmed.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(3).Trim();
            }
        }

        // 如果没有 CN，返回整个 subject
        return subject;
    }

    /// <summary>
    /// 批量验证文件签名
    /// </summary>
    public Dictionary<string, SignatureInfo> VerifyBatch(IEnumerable<string> filePaths)
    {
        var results = new Dictionary<string, SignatureInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in filePaths)
        {
            results[path] = Verify(path);
        }
        return results;
    }

    /// <summary>
    /// 清除缓存
    /// </summary>
    public void ClearCache()
    {
        lock (_cacheLock)
        {
            _cache.Clear();
        }
    }
}
