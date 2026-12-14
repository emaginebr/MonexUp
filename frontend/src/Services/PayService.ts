import IHttpClient from "../Infra/Interface/IHttpClient";
import {
  CardData,
  CardHolderData,
  ChangeCardResponse,
  CheckoutRequest,
  CheckoutResponse,
  PayStatusResponse,
  PublicCharge,
  ServiceResult,
} from "../types/payment";
import { API_BASE_URL, createApiClient, toResult } from "./paymentHttp";

/**
 * Public (anonymous) payment page operations. No token is ever sent.
 * Card data goes straight from the caller to the API and is not retained here.
 */
export class PayService {
  private readonly http: IHttpClient;

  constructor(http?: IHttpClient) {
    this.http = http ?? createApiClient();
  }

  async getCharge(code: string): Promise<ServiceResult<PublicCharge>> {
    const resp = await this.http.doGet<PublicCharge>(`/pay/${encodeURIComponent(code)}`, null);
    return toResult(resp);
  }

  async checkout(code: string, req: CheckoutRequest): Promise<ServiceResult<CheckoutResponse>> {
    const resp = await this.http.doPost<CheckoutResponse>(`/pay/${encodeURIComponent(code)}/checkout`, req);
    return toResult(resp);
  }

  async getStatus(code: string): Promise<ServiceResult<PayStatusResponse>> {
    const resp = await this.http.doGet<PayStatusResponse>(`/pay/${encodeURIComponent(code)}/status`, null);
    return toResult(resp);
  }

  async changeCard(
    code: string,
    creditCard: CardData,
    holder: CardHolderData
  ): Promise<ServiceResult<ChangeCardResponse>> {
    const resp = await this.http.doPost<ChangeCardResponse>(`/pay/${encodeURIComponent(code)}/card`, {
      creditCard,
      holder,
    });
    return toResult(resp);
  }

  /** Same-origin API URL that streams the boleto PDF (never a provider URL). */
  boletoPdfUrl(code: string, paymentId: number): string {
    return `${API_BASE_URL}/pay/${encodeURIComponent(code)}/boleto/${paymentId}.pdf`;
  }
}

export default new PayService();
