using Amazon.S3;
using Amazon.S3.Model;
using DB.Infra.AppServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using MonexUp.DTO.Settings;
using MonexUp.DTO.Storage;

namespace MonexUp.UnitTests.Infra
{
    public class S3AppServiceTests
    {
        private readonly Mock<IAmazonS3> _s3 = new();

        private S3AppService Build(string folder = "monexup", string publicUrl = "")
        {
            var settings = new S3Settings
            {
                ServiceUrl = "http://minio:9000",
                BucketName = "bucket",
                Folder = folder,
                PublicUrl = publicUrl,
                AccessKey = "k",
                SecretKey = "s"
            };
            return new S3AppService(_s3.Object, Options.Create(settings), new Mock<ILogger<S3AppService>>().Object);
        }

        [Fact]
        public async Task Upload_UsesGuidNameUnderProjectFolder_ReturnsRelativeKey()
        {
            PutObjectRequest? captured = null;
            _s3.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
                .Callback<PutObjectRequest, CancellationToken>((r, _) => captured = r)
                .ReturnsAsync(new PutObjectResponse { ETag = "e" });

            var result = await Build().UploadAsync(new MemoryStream(new byte[3]), "../Minha Foto.PNG", "image/png", "networks");

            Assert.StartsWith("networks/", result.Key);
            Assert.EndsWith(".png", result.Key);
            Assert.DoesNotContain("Minha", result.Key);
            Assert.Equal("bucket", captured!.BucketName);
            Assert.Equal("monexup/" + result.Key, captured.Key);
            Assert.Equal("image/png", captured.ContentType);
        }

        [Fact]
        public async Task Upload_StrangeExtension_DropsExtension()
        {
            _s3.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PutObjectResponse());
            var result = await Build().UploadAsync(new MemoryStream(), "a.php%00", "image/png");
            Assert.DoesNotContain(".", result.Key);
        }

        [Theory]
        [InlineData("../x")]
        [InlineData("a/../b")]
        [InlineData("")]
        public async Task Delete_InvalidKey_ThrowsWithoutCallingS3(string key)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Build().DeleteAsync(key));
            _s3.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetUrl_WithPublicUrl_BuildsLocallyWithoutNetwork()
        {
            var url = await Build(publicUrl: "http://localhost:9000/monexup/").GetUrlAsync("networks/a b.png");
            Assert.Equal("http://localhost:9000/monexup/monexup/networks/a%20b.png", url);
            _s3.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Upload_AccessDenied_MapsToS3StorageException()
        {
            _s3.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AmazonS3Exception("denied") { ErrorCode = "AccessDenied", StatusCode = System.Net.HttpStatusCode.Forbidden });
            await Assert.ThrowsAsync<S3StorageException>(() => Build().UploadAsync(new MemoryStream(), "a.png", "image/png"));
        }

        [Fact]
        public async Task Exists_NotFound_ReturnsFalse()
        {
            _s3.Setup(s => s.GetObjectMetadataAsync("bucket", "monexup/x.png", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AmazonS3Exception("nf") { StatusCode = System.Net.HttpStatusCode.NotFound });
            Assert.False(await Build().ExistsAsync("x.png"));
        }

        [Fact]
        public void Settings_Validate_ReportsMissingItems()
        {
            var errors = new S3Settings { Folder = "a/../b" }.Validate().ToList();
            Assert.Contains(errors, e => e.Contains("ServiceUrl"));
            Assert.Contains(errors, e => e.Contains("BucketName"));
            Assert.Contains(errors, e => e.Contains("Folder"));
            Assert.Contains(errors, e => e.Contains("MONEXUP_S3_ACCESS_KEY"));
            Assert.Contains(errors, e => e.Contains("MONEXUP_S3_SECRET_KEY"));
        }
    }
}
