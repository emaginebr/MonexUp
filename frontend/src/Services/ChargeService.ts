import IHttpClient from "../Infra/Interface/IHttpClient";
import {
  ChargeCancelResponse,
  ChargeCreateRequest,
  ChargeCreateResponse,
  ServiceResult,
} from "../types/payment";
import { createApiClient, toResult } from "./paymentHttp";

/** Authenticated (seller / manager) operations over charges. Uses the `mnx.auth` token. */
export class ChargeService {
  private readonly http: IHttpClient;

  constructor(http?: IHttpClient) {
    this.http = http ?? createApiClient();
  }

  async create(req: ChargeCreateRequest): Promise<ServiceResult<ChargeCreateResponse>> {
    const resp = await this.http.doPostAuth<ChargeCreateResponse>("/Charge/create", req);
    return toResult(resp);
  }

  async cancel(orderId: number): Promise<ServiceResult<ChargeCancelResponse>> {
    const resp = await this.http.doPostAuth<ChargeCancelResponse>(`/Charge/${orderId}/cancel`, {});
    return toResult(resp);
  }

  async resend(orderId: number): Promise<ServiceResult<void>> {
    const resp = await this.http.doPostAuth<void>(`/Charge/${orderId}/resend`, {});
    return toResult(resp);
  }
}

export default new ChargeService();
