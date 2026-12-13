using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Storage;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;

namespace MonexUp.Domain.Impl.Services
{
    public class NetworkImageService : INetworkImageService
    {
        public const long MAX_SIZE = 5 * 1024 * 1024;
        public const string SUB_FOLDER = "networks";
        public const string STORAGE_UNAVAILABLE = "Armazenamento de arquivos indisponível.";

        private static readonly string[] ALLOWED_TYPES = { "image/jpeg", "image/png", "image/webp" };
        private static readonly string[] ALLOWED_EXTENSIONS = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly INetworkDomainFactory _networkFactory;
        private readonly IUserNetworkDomainFactory _userNetworkFactory;
        private readonly IUserService _userService;
        private readonly IS3AppService _s3;
        private readonly ILogger<NetworkImageService> _logger;

        public NetworkImageService(
            INetworkDomainFactory networkFactory,
            IUserNetworkDomainFactory userNetworkFactory,
            IUserService userService,
            IS3AppService s3,
            ILogger<NetworkImageService> logger)
        {
            _networkFactory = networkFactory;
            _userNetworkFactory = userNetworkFactory;
            _userService = userService;
            _s3 = s3;
            _logger = logger;
        }

        public async Task<string> UploadAsync(long networkId, long userId, Stream content, string fileName,
            string contentType, long length, CancellationToken cancellationToken = default)
        {
            if (content == null || length <= 0)
                throw new ValidationException("Nenhum arquivo enviado.");
            if (length > MAX_SIZE)
                throw new ValidationException("A imagem deve ter até 5 MB.");

            var type = (contentType ?? string.Empty).Trim().ToLowerInvariant();
            var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            if (!ALLOWED_TYPES.Contains(type) || !ALLOWED_EXTENSIONS.Contains(extension))
                throw new ValidationException("Formato de imagem não permitido. Use JPG, PNG ou WEBP.");

            var network = _networkFactory.BuildNetworkModel().GetById(networkId, _networkFactory);
            if (network == null)
                throw new ValidationException("Rede não encontrada.");

            await EnsureManagerAsync(networkId, userId);

            var previousKey = network.Image;
            S3UploadResult upload;
            try
            {
                upload = await _s3.UploadAsync(content, fileName, type, SUB_FOLDER, cancellationToken);
            }
            catch (S3StorageException ex)
            {
                _logger.LogError(ex, "Falha ao gravar a imagem da rede {NetworkId} no armazenamento", networkId);
                throw new MonexUpException(503, STORAGE_UNAVAILABLE);
            }

            network.Image = upload.Key;
            network.Update(_networkFactory);

            if (!string.IsNullOrWhiteSpace(previousKey) && previousKey != upload.Key)
            {
                try
                {
                    await _s3.DeleteAsync(previousKey, cancellationToken);
                }
                catch (Exception ex) when (ex is S3StorageException or ArgumentException)
                {
                    _logger.LogWarning(ex, "Não foi possível apagar a imagem anterior da rede {NetworkId} ({Key})", networkId, previousKey);
                }
            }

            try
            {
                return await _s3.GetUrlAsync(upload.Key, cancellationToken);
            }
            catch (S3StorageException ex)
            {
                _logger.LogError(ex, "Falha ao montar a URL da imagem da rede {NetworkId}", networkId);
                throw new MonexUpException(503, STORAGE_UNAVAILABLE);
            }
        }

        private async Task EnsureManagerAsync(long networkId, long userId)
        {
            var access = _userNetworkFactory.BuildUserNetworkModel().Get(networkId, userId, _userNetworkFactory);
            if (access != null && access.Role == UserRoleEnum.NetworkManager)
                return;

            var user = await _userService.GetByIdAsync(userId);
            if (user == null || !user.IsAdmin)
                throw new MonexUpException(403, "Você não tem permissão para alterar a imagem desta rede.");
        }
    }
}
