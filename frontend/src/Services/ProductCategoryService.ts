import IHttpClient from "../Infra/Interface/IHttpClient";
import { ServiceResult } from "../types/payment";
import {
  ProductCategoryInfo,
  ProductCategoryInsertInfo,
  ProductCategoryUpdateInfo,
} from "../types/product";
import { createApiClient, toResult } from "./paymentHttp";

/** Authenticated operations over product categories of a network (spec 022). */
export class ProductCategoryService {
  private readonly http: IHttpClient;

  constructor(http?: IHttpClient) {
    this.http = http ?? createApiClient();
  }

  async list(networkId: number): Promise<ServiceResult<ProductCategoryInfo[]>> {
    const resp = await this.http.doGetAuth<ProductCategoryInfo[]>(`/ProductCategory/list?networkId=${networkId}`);
    return toResult(resp);
  }

  async insert(req: ProductCategoryInsertInfo): Promise<ServiceResult<ProductCategoryInfo>> {
    const resp = await this.http.doPostAuth<ProductCategoryInfo>("/ProductCategory/insert", req);
    return toResult(resp);
  }

  async update(req: ProductCategoryUpdateInfo): Promise<ServiceResult<ProductCategoryInfo>> {
    const resp = await this.http.doPutAuth<ProductCategoryInfo>("/ProductCategory/update", req);
    return toResult(resp);
  }

  async remove(categoryId: number): Promise<ServiceResult<void>> {
    const resp = await this.http.doDeleteAuth<void>(`/ProductCategory/${categoryId}`);
    return toResult(resp);
  }
}

export default new ProductCategoryService();
