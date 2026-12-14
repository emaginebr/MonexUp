using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonexUp.API.Extensions;
using MonexUp.Domain.Interfaces.Models;
using MonexUp.Domain.Interfaces.Services;
using MonexUp.DTO.Order;
using MonexUp.DTO.User;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MonexUp.API.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly INetworkService _networkService;
        private readonly IBillingService _billingService;

        public OrderController(
            IOrderService orderService,
            INetworkService networkService,
            IBillingService billingService
        )
        {
            _orderService = orderService;
            _networkService = networkService;
            _billingService = billingService;
        }

        /// <summary>
        /// Visibilidade por papel na rede: Administrator/NetworkManager veem tudo; Seller só as suas vendas;
        /// User só as cobranças vinculadas a ele. Sem papel válido: nada.
        /// </summary>
        private bool TryScope(long networkId, long sessionUserId, out long? userFilter, out long? sellerFilter)
        {
            userFilter = null;
            sellerFilter = null;
            var role = _networkService.GetUserNetwork(networkId, sessionUserId)?.Role ?? UserRoleEnum.MoRole;
            switch (role)
            {
                case UserRoleEnum.Administrator:
                case UserRoleEnum.NetworkManager:
                    return true;
                case UserRoleEnum.Seller:
                    sellerFilter = sessionUserId;
                    return true;
                case UserRoleEnum.User:
                    userFilter = sessionUserId;
                    return true;
                default:
                    return false;
            }
        }

        private bool CanSee(IOrderModel order, long sessionUserId)
        {
            if (!TryScope(order.NetworkId, sessionUserId, out var userFilter, out var sellerFilter))
                return false;
            if (userFilter.HasValue && order.UserId != userFilter) return false;
            if (sellerFilter.HasValue && order.SellerId != sellerFilter) return false;
            return true;
        }

        [HttpPost("search")]
        [Authorize]
        public async Task<IActionResult> Search([FromBody] OrderSearchParam param)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();
            if (param == null || param.NetworkId <= 0) return BadRequest();

            if (!TryScope(param.NetworkId, userSession.UserId, out var userFilter, out var sellerFilter))
                return Forbid();

            return Ok(await _orderService.Search(param.NetworkId, userFilter ?? param.UserId, sellerFilter ?? param.SellerId, param.PageNum));
        }

        [Authorize]
        [HttpPost("list")]
        public async Task<IActionResult> List([FromBody] OrderParam param)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();
            if (param == null || param.NetworkId <= 0) return BadRequest();

            if (!TryScope(param.NetworkId, userSession.UserId, out var userFilter, out var sellerFilter))
                return Forbid();

            var orderModels = _orderService.List(param.NetworkId, userFilter ?? param.UserId, param.Status)
                .Where(x => !sellerFilter.HasValue || x.SellerId == sellerFilter)
                .ToList();
            var orders = new List<OrderInfo>();
            foreach (var x in orderModels)
            {
                orders.Add(await _orderService.GetOrderInfo(x));
            }
            return Ok(orders);
        }

        [Authorize]
        [HttpGet("getById/{orderId}")]
        public async Task<IActionResult> GetById(long orderId)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();

            var order = _orderService.GetById(orderId);
            if (order == null) return NotFound();
            if (!CanSee(order, userSession.UserId)) return Forbid();

            return Ok(await _orderService.GetOrderInfo(order, includePayments: true));
        }

        /// <summary>Parcelas de uma cobrança, da mais antiga para a mais nova.</summary>
        [Authorize]
        [HttpGet("listInvoices/{orderId}")]
        public IActionResult ListInvoices(long orderId)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();

            var order = _orderService.GetById(orderId);
            if (order == null) return NotFound();
            if (!CanSee(order, userSession.UserId)) return Forbid();

            return Ok(_orderService.ListPayments(orderId));
        }

        /// <summary>Uma parcela da cobrança, com as comissões. A parcela precisa pertencer à cobrança da URL.</summary>
        [Authorize]
        [HttpGet("getInvoice/{orderId}/{paymentId}")]
        public async Task<IActionResult> GetInvoice(long orderId, long paymentId, CancellationToken ct)
        {
            var userSession = HttpContext.GetUserSession();
            if (userSession == null) return Unauthorized();

            var order = _orderService.GetById(orderId);
            if (order == null) return NotFound();
            if (!CanSee(order, userSession.UserId)) return Forbid();

            var detail = await _billingService.GetPaymentDetailAsync(order.NetworkId, paymentId, userSession.UserId, ct);
            if (detail == null || detail.OrderId != orderId) return NotFound();

            return Ok(detail);
        }
    }
}
