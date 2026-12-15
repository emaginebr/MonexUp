import IHttpClient from "../Infra/Interface/IHttpClient";
import { ServiceResult } from "../types/payment";
import {
  ProductImageInfo,
  ProductInfo,
  ProductInsertInfo,
  ProductSearchParams,
  ProductSearchResult,
  ProductUpdateInfo,
} from "../types/product";
import { createApiClient, toResult } from "./paymentHttp";

/** Authenticated operations over the network product catalog (spec 022). */
export class ProductService {
  private readonly http: IHttpClient;

  constructor(http?: IHttpClient) {
    this.http = http ?? createApiClient();
  }

  async search(params: ProductSearchParams): Promise<ServiceResult<ProductSearchResult>> {
    const qs = new URLSearchParams();
    qs.set("networkId", String(params.networkId));
    if (params.keyword) qs.set("keyword", params.keyword);
    if (params.categoryId) qs.set("categoryId", String(params.categoryId));
    if (params.status) qs.set("status", String(params.status));
    qs.set("pageNum", String(params.pageNum ?? 1));
    const resp = await this.http.doGetAuth<ProductSearchResult>(`/Product/search?${qs.toString()}`);
    return toResult(resp);
  }

  async get(productId: number): Promise<ServiceResult<ProductInfo>> {
    const resp = await this.http.doGetAuth<ProductInfo>(`/Product/${productId}`);
    return toResult(resp);
  }

  async insert(req: ProductInsertInfo): Promise<ServiceResult<ProductInfo>> {
    const resp = await this.http.doPostAuth<ProductInfo>("/Product/insert", req);
    return toResult(resp);
  }

  async update(req: ProductUpdateInfo): Promise<ServiceResult<ProductInfo>> {
    const resp = await this.http.doPutAuth<ProductInfo>("/Product/update", req);
    return toResult(resp);
  }

  async remove(productId: number): Promise<ServiceResult<void>> {
    const resp = await this.http.doDeleteAuth<void>(`/Product/${productId}`);
    return toResult(resp);
  }

  async uploadImage(productId: number, file: File): Promise<ServiceResult<ProductImageInfo>> {
    const form = new FormData();
    form.append("file", file);
    const resp = await this.http.doPostFormDataAuth<ProductImageInfo>(`/Product/${productId}/images`, form);
    return toResult(resp);
  }

  async removeImage(productId: number, imageId: number): Promise<ServiceResult<void>> {
    const resp = await this.http.doDeleteAuth<void>(`/Product/${productId}/images/${imageId}`);
    return toResult(resp);
  }

  async setMainImage(productId: number, imageId: number): Promise<ServiceResult<void>> {
    const resp = await this.http.doPostAuth<void>(`/Product/${productId}/images/${imageId}/main`, {});
    return toResult(resp);
  }
}

export default new ProductService();
