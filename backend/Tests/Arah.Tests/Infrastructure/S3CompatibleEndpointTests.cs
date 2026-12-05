using Amazon.Runtime;
using Amazon.S3;
using Arah.Infrastructure.FileStorage;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// FASE54 (piloto gratuito): fotos e anexos em armazenamento compatível com S3 fora da AWS
/// (Google Cloud Storage, R2) sem upload em blocos, checksum ou ACL que esses provedores recusam.
/// </summary>
public sealed class S3CompatibleEndpointTests
{
    [Fact]
    public void CustomEndpoint_DisablesChunkedChecksumAndAcl()
    {
        var config = new AmazonS3Config();
        S3CompatibleEndpoint.Configure(config, " https://storage.googleapis.com ");
        var request = S3CompatibleEndpoint.PutRequest("b", "k", new MemoryStream(), "image/jpeg", customEndpoint: true);

        Assert.Equal("https://storage.googleapis.com", config.ServiceURL.TrimEnd('/'));
        Assert.Equal(RequestChecksumCalculation.WHEN_REQUIRED, config.RequestChecksumCalculation);
        Assert.Equal(ResponseChecksumValidation.WHEN_REQUIRED, config.ResponseChecksumValidation);
        Assert.False(request.UseChunkEncoding);
        Assert.Null(request.CannedACL);
        Assert.Null(request.ServerSideEncryptionMethod);
    }

    [Fact]
    public void Aws_KeepsEncryptionAndPrivateAcl()
    {
        var config = new AmazonS3Config();
        S3CompatibleEndpoint.Configure(config, null);
        var request = S3CompatibleEndpoint.PutRequest("b", "k", new MemoryStream(), "image/jpeg", customEndpoint: false);

        Assert.Equal(ServerSideEncryptionMethod.AES256, request.ServerSideEncryptionMethod);
        Assert.Equal(S3CannedACL.Private, request.CannedACL);
        Assert.NotEqual(RequestChecksumCalculation.WHEN_REQUIRED, config.RequestChecksumCalculation);
    }
}
