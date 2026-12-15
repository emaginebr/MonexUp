using Moq;
using MonexUp.Domain.Interfaces.Factory;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.DTO.Order;
using MonexUp.DTO.Payment;
using MonexUp.DTO.Product;
using Core.Domain;
using System.Reflection;

namespace MonexUp.UnitTests.Helpers
{
    /// <summary>Montagem de mocks de modelos/fábricas dos pagamentos (spec 021).</summary>
    public static class PaymentTestKit
    {
        public static Mock<IOrderModel> NewOrder(long id = 10, ChargeFrequencyEnum frequency = ChargeFrequencyEnum.OneTime,
            OrderStatusEnum status = OrderStatusEnum.Pending, decimal amount = 50m)
        {
            var m = new Mock<IOrderModel>();
            m.SetupAllProperties();
            m.Object.OrderId = id;
            m.Object.NetworkId = 1;
            m.Object.Frequency = frequency;
            m.Object.Status = status;
            m.Object.Amount = amount;
            m.Object.PublicCode = "code-" + id;
            m.Object.CustomerName = "Ana Souza";
            m.Object.CustomerEmail = "ana@example.com";
            m.Object.CustomerDocument = "52998224725";
            m.Object.Description = "Mensalidade";
            m.Object.StartDate = DateTime.Today;
            m.Setup(x => x.Update(It.IsAny<IOrderDomainFactory>())).Returns(m.Object);
            m.Setup(x => x.GetById(It.IsAny<long>(), It.IsAny<IOrderDomainFactory>())).Returns(m.Object);
            m.Setup(x => x.GetByPublicCode(It.IsAny<string>(), It.IsAny<IOrderDomainFactory>())).Returns(m.Object);
            return m;
        }

        /// <summary>Produto da rede (spec 022): ativo, compra única, preço fixo de 50,00, sem entrega nem comissão.</summary>
        public static Mock<IProductModel> NewProduct(long id = 3, long networkId = 1, decimal? price = 50m, decimal delivery = 0m,
            ProductStatusEnum status = ProductStatusEnum.Active)
        {
            var m = new Mock<IProductModel>();
            m.SetupAllProperties();
            m.Object.ProductId = id;
            m.Object.NetworkId = networkId;
            m.Object.Code = "CURSO-01";
            m.Object.Name = "Curso Online";
            m.Object.PriceType = price.HasValue ? ProductPriceTypeEnum.Fixed : ProductPriceTypeEnum.Free;
            m.Object.Price = price;
            m.Object.DeliveryPrice = delivery;
            m.Object.ProductType = ProductTypeEnum.Purchase;
            m.Object.Frequency = 0;
            m.Object.Status = status;
            return m;
        }

        /// <summary>Fábrica de produtos cujo <c>GetById</c> devolve os produtos informados (null para os demais ids).</summary>
        public static Mock<IProductDomainFactory> ProductFactory(params Mock<IProductModel>[] products)
        {
            var proto = new Mock<IProductModel>();
            proto.Setup(x => x.GetById(It.IsAny<long>(), It.IsAny<IProductDomainFactory>()))
                .Returns((long id, IProductDomainFactory _) => products.FirstOrDefault(p => p.Object.ProductId == id)?.Object!);
            var f = new Mock<IProductDomainFactory>();
            f.Setup(x => x.BuildProductModel()).Returns(proto.Object);
            return f;
        }

        public static Mock<IOrderDomainFactory> OrderFactory(Mock<IOrderModel> order)
        {
            var f = new Mock<IOrderDomainFactory>();
            f.Setup(x => x.BuildOrderModel()).Returns(order.Object);
            return f;
        }

        public static Mock<IOrderPaymentModel> NewPayment(long id, string gatewayId, long orderId = 10,
            PaymentMethodEnum method = PaymentMethodEnum.Pix, PaymentStatusEnum status = PaymentStatusEnum.Pending,
            decimal amount = 50m)
        {
            var m = new Mock<IOrderPaymentModel>();
            m.SetupAllProperties();
            m.Object.PaymentId = id;
            m.Object.GatewayPaymentId = gatewayId;
            m.Object.OrderId = orderId;
            m.Object.Method = method;
            m.Object.Status = status;
            m.Object.Amount = amount;
            m.Object.DueDate = DateTime.Today.AddDays(1);
            m.Setup(x => x.Update(It.IsAny<IOrderPaymentDomainFactory>())).Returns(m.Object);
            return m;
        }

        /// <summary>Fábrica de parcelas sobre uma lista viva (busca por id e por id do provedor).</summary>
        public static Mock<IOrderPaymentDomainFactory> PaymentFactory(List<Mock<IOrderPaymentModel>> store, Mock<IOrderPaymentModel>? prototype = null)
        {
            var proto = prototype ?? new Mock<IOrderPaymentModel>();
            proto.Setup(x => x.ListByOrder(It.IsAny<long>(), It.IsAny<IOrderPaymentDomainFactory>()))
                .Returns((long orderId, IOrderPaymentDomainFactory _) =>
                    store.Where(p => p.Object.OrderId == orderId).Select(p => p.Object).ToList());
            proto.Setup(x => x.GetById(It.IsAny<long>(), It.IsAny<IOrderPaymentDomainFactory>()))
                .Returns((long id, IOrderPaymentDomainFactory _) => store.FirstOrDefault(p => p.Object.PaymentId == id)?.Object);
            proto.Setup(x => x.GetByGatewayPaymentId(It.IsAny<string>(), It.IsAny<IOrderPaymentDomainFactory>()))
                .Returns((string gid, IOrderPaymentDomainFactory _) => store.FirstOrDefault(p => p.Object.GatewayPaymentId == gid)?.Object);
            var f = new Mock<IOrderPaymentDomainFactory>();
            f.Setup(x => x.BuildOrderPaymentModel()).Returns(proto.Object);
            return f;
        }

        public static Mock<IUnitOfWork> UnitOfWork()
        {
            var u = new Mock<IUnitOfWork>();
            u.Setup(x => x.ExecuteInTransaction(It.IsAny<Action>())).Callback<Action>(a => a());
            return u;
        }

        /// <summary>Todos os valores string/numéricos das propriedades públicas (para varrer "o que foi gravado").</summary>
        public static string Dump(object model)
        {
            var parts = new List<string>();
            foreach (var p in model.GetType().GetInterfaces().SelectMany(i => i.GetProperties())
                .Concat(model.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)))
            {
                if (p.GetIndexParameters().Length > 0) continue;
                try { parts.Add($"{p.Name}={p.GetValue(model)}"); }
                catch (TargetInvocationException) { /* propriedade sem valor configurado no mock */ }
            }
            return string.Join("\n", parts);
        }
    }
}
