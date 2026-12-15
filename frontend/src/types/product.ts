/**
 * Product catalog contract types (specs/022 contracts/api.md).
 * Enums are serialized as numbers by the API.
 */
import { ChargeFrequency } from "./payment";

export const ProductPriceType = { Fixed: 1, Free: 2 } as const;
export type ProductPriceType = (typeof ProductPriceType)[keyof typeof ProductPriceType];

export const ProductCommissionType = { Percent: 1, Fixed: 2 } as const;
export type ProductCommissionType = (typeof ProductCommissionType)[keyof typeof ProductCommissionType];

export const ProductType = { Purchase: 1, Subscription: 2 } as const;
export type ProductType = (typeof ProductType)[keyof typeof ProductType];

export const ProductStatus = { Active: 1, Inactive: 2 } as const;
export type ProductStatus = (typeof ProductStatus)[keyof typeof ProductStatus];

/** Frequencies a Subscription product may use (Purchase always uses 0 = one-time). */
export const SUBSCRIPTION_FREQUENCIES: ChargeFrequency[] = [1, 2, 3, 6, 12];

export const PRODUCT_MIN_PRICE = 5;
export const PRODUCT_MAX_IMAGES = 10;
export const PRODUCT_IMAGE_MAX_BYTES = 5 * 1024 * 1024;
export const PRODUCT_IMAGE_TYPES: string[] = ["image/jpeg", "image/png", "image/webp"];

export interface ProductImageInfo {
  imageId: number;
  url: string;
  isMain: boolean;
  sortOrder: number;
}

export interface ProductInfo {
  productId: number;
  networkId: number;
  categoryId?: number | null;
  categoryName?: string | null;
  code: string;
  name: string;
  description?: string | null;
  priceType: ProductPriceType;
  price?: number | null;
  deliveryPrice: number;
  commissionType?: ProductCommissionType | null;
  commissionValue?: number | null;
  productType: ProductType;
  frequency: ChargeFrequency;
  isDonation: boolean;
  status: ProductStatus;
  mainImageUrl?: string | null;
  images?: ProductImageInfo[];
  hasCharges?: boolean;
}

/** Body of POST /Product/insert; PUT /Product/update adds `productId`. */
export interface ProductInsertInfo {
  networkId: number;
  categoryId?: number | null;
  code: string;
  name: string;
  description?: string | null;
  priceType: ProductPriceType;
  price?: number | null;
  deliveryPrice: number;
  commissionType: ProductCommissionType;
  commissionValue: number;
  productType: ProductType;
  frequency: ChargeFrequency;
  isDonation: boolean;
  status: ProductStatus;
}

export interface ProductUpdateInfo extends ProductInsertInfo {
  productId: number;
}

export interface ProductSearchParams {
  networkId: number;
  keyword?: string;
  categoryId?: number | null;
  /** Ignored by the API for non-managers. */
  status?: ProductStatus | null;
  pageNum?: number;
}

export interface ProductSearchResult {
  items: ProductInfo[];
  pageNum: number;
  pageCount: number;
}

export interface ProductCategoryInfo {
  categoryId: number;
  networkId: number;
  name: string;
  productCount?: number;
}

export interface ProductCategoryInsertInfo {
  networkId: number;
  name: string;
}

export interface ProductCategoryUpdateInfo {
  categoryId: number;
  name: string;
}

/** Total of one installment: price (or the informed amount for free price) + delivery. */
export function productInstallmentTotal(base: number, delivery: number): number {
  return Math.round((base + delivery) * 100) / 100;
}
