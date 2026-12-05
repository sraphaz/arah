using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace Arah.Infrastructure.FileStorage;

/// <summary>
/// Ajustes para provedores compatíveis com S3 fora da AWS (Google Cloud Storage via HMAC,
/// Cloudflare R2, MinIO). Eles não aceitam o upload em blocos com checksum que o AWS SDK manda por
/// padrão, nem ACL por objeto quando o bucket usa acesso uniforme. Esses provedores já cifram os
/// dados em repouso. Ativado quando há <c>ServiceUrl</c> configurado.
/// </summary>
public static class S3CompatibleEndpoint
{
    public static bool IsCustom(string? serviceUrl) => !string.IsNullOrWhiteSpace(serviceUrl);

    public static void Configure(AmazonS3Config config, string? serviceUrl)
    {
        if (!IsCustom(serviceUrl))
        {
            return;
        }

        config.ServiceURL = serviceUrl!.Trim();
        config.RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED;
        config.ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED;
    }

    /// <summary>
    /// Pedido de upload. Na AWS mantém criptografia AES256 e ACL privada; em endpoint compatível
    /// envia sem upload em blocos e sem cabeçalhos de ACL/criptografia.
    /// </summary>
    public static PutObjectRequest PutRequest(string bucket, string key, Stream content, string contentType, bool customEndpoint)
    {
        var request = new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType
        };

        if (customEndpoint)
        {
            request.UseChunkEncoding = false;
        }
        else
        {
            request.ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256;
            request.CannedACL = S3CannedACL.Private;
        }

        return request;
    }
}
