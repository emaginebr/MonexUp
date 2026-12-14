using Microsoft.Extensions.Logging;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Payment;
using MonexUp.Infra.Interfaces.AppServices;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.Domain.Impl.Services
{
    public class PaymentCustomerService : IPaymentCustomerService
    {
        private readonly IPaymentCustomerDomainFactory _factory;
        private readonly IAsaasAppService _gateway;
        private readonly ILogger<PaymentCustomerService> _logger;

        public PaymentCustomerService(
            IPaymentCustomerDomainFactory factory,
            IAsaasAppService gateway,
            ILogger<PaymentCustomerService> logger)
        {
            _factory = factory;
            _gateway = gateway;
            _logger = logger;
        }

        public async Task<string> EnsureAsync(PaymentCustomerRequest request, bool verifyRemote = false, CancellationToken cancellationToken = default)
        {
            var document = Normalize(request);
            var local = _factory.BuildPaymentCustomerModel().GetByDocument(document, _factory);

            if (local != null)
            {
                if (!verifyRemote)
                    return local.GatewayCustomerId;

                var remote = await _gateway.GetCustomerAsync(local.GatewayCustomerId, cancellationToken);
                if (remote != null)
                    return local.GatewayCustomerId;

                _logger.LogWarning("Cliente pagador {CustomerId} não existe mais no provedor; recriando.", local.CustomerId);
                return await RecreateLocalAsync(local, request, document, cancellationToken);
            }

            // Reaproveita um cliente que já exista no provedor para o mesmo documento.
            var found = await _gateway.FindCustomerByCpfCnpjAsync(document, cancellationToken);
            var gatewayId = found?.Id ?? (await CreateRemoteAsync(request, document, cancellationToken)).Id;

            var model = _factory.BuildPaymentCustomerModel();
            model.Document = document;
            model.GatewayCustomerId = gatewayId;
            model.Name = request.Name;
            model.Email = request.Email;
            try
            {
                model.Insert(_factory);
            }
            catch (Exception ex)
            {
                // Corrida: outra requisição gravou o mesmo documento (índice único). Usa a existente.
                _logger.LogWarning(ex, "Falha ao gravar o cliente pagador; relendo o existente.");
                var existing = _factory.BuildPaymentCustomerModel().GetByDocument(document, _factory);
                if (existing == null)
                    throw;
                return existing.GatewayCustomerId;
            }
            return gatewayId;
        }

        public async Task<string> RecreateAsync(PaymentCustomerRequest request, CancellationToken cancellationToken = default)
        {
            var document = Normalize(request);
            var local = _factory.BuildPaymentCustomerModel().GetByDocument(document, _factory);
            if (local == null)
                return await EnsureAsync(request, false, cancellationToken);
            return await RecreateLocalAsync(local, request, document, cancellationToken);
        }

        private async Task<string> RecreateLocalAsync(IPaymentCustomerModel local, PaymentCustomerRequest request, string document, CancellationToken cancellationToken)
        {
            var created = await CreateRemoteAsync(request, document, cancellationToken);
            local.GatewayCustomerId = created.Id;
            local.Name = request.Name;
            local.Email = request.Email;
            local.Update(_factory);
            return created.Id;
        }

        private Task<AsaasCustomerInfo> CreateRemoteAsync(PaymentCustomerRequest request, string document, CancellationToken cancellationToken)
        {
            return _gateway.CreateCustomerAsync(new AsaasCustomerRequest
            {
                Name = request.Name,
                CpfCnpj = document,
                Email = request.Email,
                MobilePhone = string.IsNullOrWhiteSpace(request.Phone) ? null : OnlyDigits(request.Phone),
                // Os emails de cobrança são do MonexUp, não do provedor.
                NotificationDisabled = true
            }, cancellationToken);
        }

        private static string Normalize(PaymentCustomerRequest request)
        {
            if (request == null)
                throw new ValidationException("Dados do pagador ausentes.");
            var document = OnlyDigits(request.Document);
            if (document.Length != 11 && document.Length != 14)
                throw new ValidationException("Documento do pagador inválido.");
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ValidationException("Nome do pagador obrigatório.");
            return document;
        }

        private static string OnlyDigits(string value) => new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
    }
}
