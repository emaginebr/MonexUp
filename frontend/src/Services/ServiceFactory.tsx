import { HttpClient } from '../Infra/Impl/HttpClient';
import IHttpClient from '../Infra/Interface/IHttpClient';
import IUserService from './Interfaces/IUserService';
import UserService from './Impl/UserService';
import INetworkService from './Interfaces/INetworkService';
import NetworkService from './Impl/NetworkService';
import IProfileService from './Interfaces/IProfileService';
import ProfileService from './Impl/ProfileService';
import IOrderService from './Interfaces/IOrderService';
import OrderService from './Impl/OrderService';
import IInvoiceService from './Interfaces/IInvoiceService';
import InvoiceService from './Impl/InvoiceService';
import IImageService from './Interfaces/IImageService';
import ImageService from './Impl/ImageService';
import IBillingService from './Interfaces/IBillingService';
import BillingService from './Impl/BillingService';
import IInviteService from './Interfaces/IInviteService';
import InviteService from './Impl/InviteService';
import { TemplateFactory } from '../packages/template';

const TENANT_HEADERS = { 'X-Tenant-Id': import.meta.env.VITE_TENANT_ID || 'monexup' };

const httpClientAuth : IHttpClient = HttpClient();
httpClientAuth.init(import.meta.env.VITE_API_URL, TENANT_HEADERS);

// Accounts/auth (`/Auth/*`, `/User/*`) live in the MonexUp API itself.
const userServiceImpl : IUserService = UserService;
userServiceImpl.init(httpClientAuth);

const networkServiceImpl : INetworkService = NetworkService;
networkServiceImpl.init(httpClientAuth);

const profileServiceImpl : IProfileService = ProfileService;
profileServiceImpl.init(httpClientAuth);

const orderServiceImpl : IOrderService = OrderService;
orderServiceImpl.init(httpClientAuth);

const invoiceServiceImpl : IInvoiceService = InvoiceService;
invoiceServiceImpl.init(httpClientAuth);

const imageServiceImpl : IImageService = ImageService;
imageServiceImpl.init(httpClientAuth);

const billingServiceImpl : IBillingService = BillingService;
billingServiceImpl.init(httpClientAuth);

// Invite flows go through the MonexUp API (/Network/invite*) — reuse the
// authenticated MonexUp client.
const inviteServiceImpl: IInviteService = InviteService;
inviteServiceImpl.init(httpClientAuth);

// Initialize template package (Dedalo API)
const httpClientDedalo: IHttpClient = HttpClient();
httpClientDedalo.init(
  import.meta.env.VITE_DEDALO_API_URL || import.meta.env.VITE_API_URL,
  TENANT_HEADERS,
  { logoutOn401: false }
);
TemplateFactory.init(httpClientDedalo);

const ServiceFactory = {
  UserService: userServiceImpl,
  NetworkService: networkServiceImpl,
  ProfileService: profileServiceImpl,
  OrderService: orderServiceImpl,
  InvoiceService: invoiceServiceImpl,
  ImageService: imageServiceImpl,
  BillingService: billingServiceImpl,
  InviteService: inviteServiceImpl,
  setLogoffCallback: (cb : () => void) => {
    httpClientAuth.setLogoff(cb);
  }
};

export default ServiceFactory;