using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MonexUp.Infra.Interfaces.AppServices
{
    public interface IProxyPayAppService
    {
        Task<ProxyPayQRCodeStatusResponse> CheckQRCodeStatusAsync(string invoiceId);
    }

    public class ProxyPayQRCodeStatusResponse
    {
        public bool Sucesso { get; set; }
        public string Status { get; set; }
        public bool Paid { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}
