using System.Net;
using System.Text.Json;
using Moq;
using MonexUp.Domain.Exceptions;
using MonexUp.Domain.Impl.Services;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Asaas;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.User;
using MonexUp.Infra.Interfaces.AppServices;
using MonexUp.UnitTests.Helpers;

namespace MonexUp.UnitTests.Services
{
    public class PaymentCheckoutServiceTest
    {
        private const string CardNumber = "4111111111111111";
        private const string Cvv = "123";
        private const string CardToken = "tok-super-secret-card-token";

        private readonly Mock<IAsaasAppService> _gateway = new();
        private readonly Mock<IPaymentCustomerService> _customers = new();
        private readonly Mock<IPaymentApplyService> _apply = new();
        private readonly Mock<IUserService> _users = new();
        private readonly Mock<INetworkDomainFactory> _networkFactory = new();
        private readonly CapturingLogger<PaymentCheckoutService> _logger = new();
        private readonly List<Mock<IOrderPaymentModel>> _store = new();
        private readonly List<string> _calls = new();
        private Mock<IOrderModel> _order = null!;
        private PaymentCheckoutService _sut = null!;

        private void Build(ChargeFrequencyEnum frequency = ChargeFrequencyEnum.OneTime, bool enabled = true)
        {
            _order = PaymentTestKit.NewOrder(frequency: frequency);
            _order.Object.SellerId = 7;
            var orderFactory = PaymentTestKit.OrderFactory(_order);
            var paymentFactory = PaymentTestKit.PaymentFactory(_store);

            _gateway.SetupGet(g => g.IsEnabled).Returns(enabled);
            _customers.Setup(c => c.EnsureAsync(It.IsAny<PaymentCustomerRequest>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("cus_000111");
            _users.Setup(u => u.GetByIdAsync(It.IsAny<long>())).ReturnsAsync(new UserInfo { UserId = 7, Name = "Vendedor" });
            var network = new Mock<INetworkModel>();
            network.SetupGet(n => n.Name).Returns("Rede Alfa");
            network.Setup(n => n.GetById(It.IsAny<long>(), It.IsAny<INetworkDomainFactory>())).Returns(network.Object);
            _networkFactory.Setup(f => f.BuildNetworkModel()).Returns(network.Object);

            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AsaasPaymentRequest r, CancellationToken _) =>
                {
                    _calls.Add("create:" + r.BillingType);
                    return new AsaasPaymentInfo { Id = "pay_new" + _store.Count, Status = AsaasPaymentStatus.PENDING, Value = r.Value, BillingType = r.BillingType, Customer = "cus_000111" };
                });
            _gateway.Setup(g => g.CancelPaymentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((id, _) => _calls.Add("cancel:" + id))
                .Returns(Task.CompletedTask);
            _apply.Setup(a => a.EnsureLocalAsync(It.IsAny<AsaasPaymentInfo>(), It.IsAny<IOrderModel>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AsaasPaymentInfo remote, IOrderModel o, CancellationToken _) =>
                {
                    var method = remote.BillingType == AsaasBillingType.BOLETO ? PaymentMethodEnum.Boleto
                        : remote.BillingType == AsaasBillingType.CREDIT_CARD ? PaymentMethodEnum.CreditCard : PaymentMethodEnum.Pix;
                    var p = PaymentTestKit.NewPayment(_store.Count + 100, remote.Id, _order.Object.OrderId, method);
                    p.Object.PixCopyPaste = method == PaymentMethodEnum.Pix ? "00020126-copia-e-cola" : null;
                    _store.Add(p);
                    return new EnsureLocalResult { Payment = p.Object, Created = true };
                });

            _sut = new PaymentCheckoutService(orderFactory.Object, paymentFactory.Object, _networkFactory.Object,
                new Mock<MonexUp.Domain.Interfaces.Services.IProductService>().Object, _users.Object,
                _gateway.Object, _customers.Object, _apply.Object, _logger);
        }

        private Mock<IOrderPaymentModel> AddOpen(string gatewayId, PaymentMethodEnum method, long id = 1)
        {
            var p = PaymentTestKit.NewPayment(id, gatewayId, _order.Object.OrderId, method);
            _store.Add(p);
            return p;
        }

        private static PaymentCheckoutRequest Req(string method) => new() { Method = method };

        private static PaymentCheckoutRequest CardReq() => new()
        {
            Method = "credit_card",
            CreditCard = new CheckoutCardInfo { HolderName = "ANA SOUZA", Number = CardNumber, ExpiryMonth = "12", ExpiryYear = "2030", Ccv = Cvv },
            Holder = new CheckoutHolderInfo { Name = "Ana Souza", Email = "ana@example.com", Document = "52998224725", PostalCode = "01310100", AddressNumber = "10", Phone = "11999999999" }
        };

        // ---------- chave ausente ----------

        [Fact]
        public async Task CheckoutAsync_ShouldThrowPaymentsUnavailable_WhenProviderKeyIsMissing()
        {
            Build(enabled: false);

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("pix"), "1.1.1.1"));

            Assert.Equal("payments_unavailable", ex.Code);
            _gateway.Verify(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetAsync_ShouldReportPaymentsDisabledAndNoMethods_WhenProviderKeyIsMissing()
        {
            Build(enabled: false);

            var info = await _sut.GetAsync("code-10");

            Assert.False(info.PaymentsEnabled);
            Assert.True(info.AllowedMethods == null || info.AllowedMethods.Count == 0);
        }

        [Theory]
        [InlineData("")]
        [InlineData("bitcoin")]
        [InlineData(null)]
        public async Task CheckoutAsync_ShouldThrowInvalidRequest_WhenMethodIsUnknown(string? method)
        {
            Build();

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req(method!), "1.1.1.1"));

            Assert.Equal("invalid_request", ex.Code);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldThrowInvalidRequest_WhenCardMethodHasNoCardData()
        {
            Build();

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("credit_card"), "1.1.1.1"));

            Assert.Equal("invalid_request", ex.Code);
        }

        // ---------- uma parcela aberta por cobrança ----------

        [Fact]
        public async Task CheckoutAsync_ShouldReuseOpenPayment_WhenSameMethodIsChosenAgain()
        {
            Build();
            AddOpen("pay_old", PaymentMethodEnum.Pix);

            var result = await _sut.CheckoutAsync("code-10", Req("pix"), "1.1.1.1");

            Assert.Equal(1, result.Current!.PaymentId);
            _gateway.Verify(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()), Times.Never);
            _gateway.Verify(g => g.CancelPaymentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldCreateNewAndThenCancelPrevious_WhenMethodChanges()
        {
            Build();
            var old = AddOpen("pay_old", PaymentMethodEnum.Pix);

            await _sut.CheckoutAsync("code-10", Req("boleto"), "1.1.1.1");

            Assert.Equal(new[] { "create:BOLETO", "cancel:pay_old" }, _calls);
            Assert.Equal(PaymentStatusEnum.Canceled, old.Object.Status);
            Assert.Equal(PaymentMethodEnum.Boleto, _order.Object.PaymentMethod);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldKeepPreviousPayment_WhenCreatingTheNewOneFails()
        {
            Build();
            var old = AddOpen("pay_old", PaymentMethodEnum.Pix);
            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("falha", HttpStatusCode.InternalServerError));

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("boleto"), "1.1.1.1"));

            Assert.Equal("payment_provider_error", ex.Code);
            _gateway.Verify(g => g.CancelPaymentAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            Assert.Equal(PaymentStatusEnum.Pending, old.Object.Status);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldStillSucceed_WhenCancelingThePreviousPaymentFails()
        {
            Build();
            AddOpen("pay_old", PaymentMethodEnum.Pix);
            _gateway.Setup(g => g.CancelPaymentAsync("pay_old", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("falha", HttpStatusCode.InternalServerError));

            var result = await _sut.CheckoutAsync("code-10", Req("boleto"), "1.1.1.1");

            Assert.NotNull(result.Current);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldThrowAlreadyPaid_WhenOrderIsPaid()
        {
            Build();
            _order.Object.Status = OrderStatusEnum.Paid;

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("pix"), "1.1.1.1"));

            Assert.Equal("already_paid", ex.Code);
        }

        // ---------- recorrente trava o método ----------

        [Fact]
        public async Task CheckoutAsync_ShouldThrowMethodLocked_WhenRecurringHasPaidAndMethodDiffers()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _order.Object.Status = OrderStatusEnum.Active;
            _order.Object.PaymentMethod = PaymentMethodEnum.Pix;
            var paid = AddOpen("pay_paid", PaymentMethodEnum.Pix);
            paid.Object.Status = PaymentStatusEnum.Paid;
            paid.Object.AppliedAt = DateTime.UtcNow;

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("boleto"), "1.1.1.1"));

            Assert.Equal("method_locked", ex.Code);
            _gateway.Verify(g => g.CreateSubscriptionAsync(It.IsAny<AsaasSubscriptionRequest>(), It.IsAny<CancellationToken>()), Times.Never);
            _gateway.Verify(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetAsync_ShouldExposeLockedMethod_WhenRecurringHasPaid()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _order.Object.Status = OrderStatusEnum.Active;
            _order.Object.PaymentMethod = PaymentMethodEnum.Boleto;
            var paid = AddOpen("pay_paid", PaymentMethodEnum.Boleto);
            paid.Object.Status = PaymentStatusEnum.Paid;
            paid.Object.AppliedAt = DateTime.UtcNow;

            var info = await _sut.GetAsync("code-10");

            Assert.Equal("boleto", info.LockedMethod);
        }

        [Fact]
        public async Task GetAsync_ShouldExposeNextDueDate_WhenRecurringAndNullWhenOneTime()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _order.Object.Status = OrderStatusEnum.Active;
            var open = AddOpen("pay_open", PaymentMethodEnum.Pix);
            open.Object.Status = PaymentStatusEnum.Pending;
            open.Object.DueDate = new DateTime(2030, 5, 10);

            var info = await _sut.GetAsync("code-10");

            Assert.Equal(new DateTime(2030, 5, 10), info.NextDueDate);

            _store.Clear();
            Build(ChargeFrequencyEnum.OneTime);
            var oneTime = await _sut.GetAsync("code-10");

            Assert.Null(oneTime.NextDueDate);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldCreateSubscription_WhenRecurringHasNoPaymentYet()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _gateway.Setup(g => g.CreateSubscriptionAsync(It.IsAny<AsaasSubscriptionRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AsaasSubscriptionInfo { Id = "sub_777" });
            _gateway.Setup(g => g.ListSubscriptionPaymentsAsync("sub_777", It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AsaasListResponse<AsaasPaymentInfo>
                {
                    Data = new List<AsaasPaymentInfo> { new() { Id = "pay_first", Status = AsaasPaymentStatus.PENDING, Value = 50m, BillingType = AsaasBillingType.PIX } }
                });

            var result = await _sut.CheckoutAsync("code-10", Req("pix"), "1.1.1.1");

            Assert.Equal("sub_777", _order.Object.GatewaySubscriptionId);
            Assert.NotNull(result.Current);
            _gateway.Verify(g => g.CreateSubscriptionAsync(It.Is<AsaasSubscriptionRequest>(r => r.Cycle == AsaasCycle.MONTHLY), It.IsAny<CancellationToken>()), Times.Once);
        }

        // ---------- cartão recusado ----------

        [Fact]
        public async Task CheckoutAsync_ShouldThrowCardRefusedWithFixedMessage_WhenProviderRejectsCard()
        {
            Build();
            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("Transação não autorizada pelo Asaas, cartão " + CardNumber, HttpStatusCode.BadRequest, new[] { "invalid_creditCard" }));

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", CardReq(), "1.1.1.1"));

            Assert.Equal("card_refused", ex.Code);
            Assert.DoesNotContain(CardNumber, ex.Message);
            Assert.DoesNotContain("Asaas", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldThrowCardRefused_WhenRecurringProviderRejectsCard()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _gateway.Setup(g => g.CreateSubscriptionAsync(It.IsAny<AsaasSubscriptionRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("recusado", HttpStatusCode.BadRequest, new[] { "invalid_creditCard" }));

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", CardReq(), "1.1.1.1"));

            Assert.Equal("card_refused", ex.Code);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldThrowUnavailable_WhenProviderRejectsApiKey()
        {
            Build();
            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("chave invalida", HttpStatusCode.Unauthorized));

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", Req("pix"), "1.1.1.1"));

            Assert.Equal("payments_unavailable", ex.Code);
        }

        // ---------- vazamento ----------

        private static void AssertNoProviderLeak(string json)
        {
            Assert.DoesNotMatch(@"\b(pay|cus|sub)_[A-Za-z0-9]+", json);
            Assert.DoesNotContain("asaas", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(CardNumber, json);
            Assert.DoesNotContain(CardToken, json);
            Assert.DoesNotContain("\"" + Cvv + "\"", json);
        }

        [Theory]
        [InlineData("pix")]
        [InlineData("boleto")]
        public async Task CheckoutAsync_ShouldNotLeakProviderIds_WhenResponseIsSerialized(string method)
        {
            Build();
            _gateway.Setup(g => g.GetPixQrCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AsaasPixQrCodeInfo { EncodedImage = "iVBORw0KGgo=", Payload = "00020126-copia-e-cola", ExpirationDate = "2026-12-15 23:59:59" });

            var result = await _sut.CheckoutAsync("code-10", Req(method), "1.1.1.1");

            AssertNoProviderLeak(JsonSerializer.Serialize(result));
        }

        [Fact]
        public async Task GetAsync_ShouldNotLeakProviderIds_WhenOrderHasProviderReferences()
        {
            Build(ChargeFrequencyEnum.Monthly);
            _order.Object.GatewayCustomerId = "cus_000111";
            _order.Object.GatewaySubscriptionId = "sub_777";
            _order.Object.PaymentMethod = PaymentMethodEnum.CreditCard;
            _order.Object.CardBrand = "VISA";
            _order.Object.CardLast4 = "1111";
            AddOpen("pay_abc", PaymentMethodEnum.Pix);

            var info = await _sut.GetAsync("code-10");

            var json = JsonSerializer.Serialize(info);
            AssertNoProviderLeak(json);
            Assert.Contains("1111", json);
        }

        [Fact]
        public async Task CheckoutAsync_ShouldNotLeakCardDataInLogsResponseOrOrder_WhenCardIsRefused()
        {
            Build();
            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new AsaasException("recusado " + CardNumber, HttpStatusCode.BadRequest, new[] { "invalid_creditCard" }));

            var ex = await Assert.ThrowsAsync<PaymentFlowException>(() => _sut.CheckoutAsync("code-10", CardReq(), "1.1.1.1"));

            AssertNoSecrets(_logger.AllText + ex + ex.Message + PaymentTestKit.Dump(_order.Object));
        }

        [Fact]
        public async Task CheckoutAsync_ShouldNotLeakCardDataInLogsResponseOrOrder_WhenCardSucceeds()
        {
            Build();
            _gateway.Setup(g => g.CreatePaymentAsync(It.IsAny<AsaasPaymentRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AsaasPaymentInfo
                {
                    Id = "pay_card1", Status = AsaasPaymentStatus.CONFIRMED, Value = 50m, BillingType = AsaasBillingType.CREDIT_CARD,
                    CreditCard = new AsaasCreditCardResult { CreditCardNumber = CardNumber, CreditCardBrand = "VISA", CreditCardToken = CardToken }
                });

            var result = await _sut.CheckoutAsync("code-10", CardReq(), "1.1.1.1");

            AssertNoSecrets(_logger.AllText + JsonSerializer.Serialize(result) + PaymentTestKit.Dump(_order.Object)
                + string.Concat(_store.Select(s => PaymentTestKit.Dump(s.Object))));
            AssertNoProviderLeak(JsonSerializer.Serialize(result));
        }

        [Fact]
        public void CardDtos_ShouldNotExposeSensitiveValues_WhenConvertedToString()
        {
            var request = CardReq();

            var text = request + " " + request.CreditCard + " " + request.Holder;

            AssertNoSecrets(text);
            Assert.DoesNotContain("52998224725", text);
        }

        private static void AssertNoSecrets(string text)
        {
            Assert.DoesNotContain(CardNumber, text);
            Assert.DoesNotContain(CardToken, text);
            Assert.DoesNotContain("CCV=" + Cvv, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Ccv = " + Cvv, text);
        }
    }
}
