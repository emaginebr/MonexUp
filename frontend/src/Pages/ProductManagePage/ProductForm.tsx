import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { ChevronDown, ChevronRight } from "lucide-react";

import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Checkbox } from "../../Components/ui/checkbox";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { Select } from "../../Components/ui/select";
import { Textarea } from "../../Components/ui/textarea";
import ProductService from "../../Services/ProductService";
import { ChargeFrequency } from "../../types/payment";
import {
  PRODUCT_MIN_PRICE,
  ProductCategoryInfo,
  ProductCommissionType,
  ProductInfo,
  ProductInsertInfo,
  ProductPriceType,
  ProductStatus,
  ProductType,
  SUBSCRIPTION_FREQUENCIES,
} from "../../types/product";
import { FREQUENCY_LABELS } from "../PayPage/payHelpers";
import ProductImageGallery from "./ProductImageGallery";

interface Props {
  networkId: number;
  /** Product being edited; null creates a new one. */
  product: ProductInfo | null;
  categories: ProductCategoryInfo[];
  onClose: () => void;
  /** Called after a successful save so the list can refresh. */
  onSaved: () => void;
}

function toNumber(value: string): number {
  return parseFloat(value.replace(",", "."));
}

function toInputValue(value?: number | null): string {
  return value === null || value === undefined ? "" : String(value);
}

/** Create / edit form: simple mode on top, "More options" collapsible, photos once the product exists. */
export default function ProductForm({ networkId, product: initial, categories, onClose, onSaved }: Props) {
  const { t } = useTranslation();

  const [product, setProduct] = useState<ProductInfo | null>(initial);
  const [code, setCode] = useState<string>(initial?.code ?? "");
  const [name, setName] = useState<string>(initial?.name ?? "");
  const [price, setPrice] = useState<string>(toInputValue(initial?.price));
  const [commissionType, setCommissionType] = useState<ProductCommissionType>(
    initial?.commissionType ?? ProductCommissionType.Percent
  );
  const [commissionValue, setCommissionValue] = useState<string>(toInputValue(initial?.commissionValue));

  const [categoryId, setCategoryId] = useState<string>(initial?.categoryId ? String(initial.categoryId) : "");
  const [description, setDescription] = useState<string>(initial?.description ?? "");
  const [freePrice, setFreePrice] = useState<boolean>(initial?.priceType === ProductPriceType.Free);
  const [deliveryPrice, setDeliveryPrice] = useState<string>(toInputValue(initial?.deliveryPrice));
  const [productType, setProductType] = useState<ProductType>(initial?.productType ?? ProductType.Purchase);
  const [frequency, setFrequency] = useState<ChargeFrequency>(initial?.frequency ?? 0);
  const [isDonation, setIsDonation] = useState<boolean>(initial?.isDonation ?? false);
  const [status, setStatus] = useState<ProductStatus>(initial?.status ?? ProductStatus.Active);

  const [showMore, setShowMore] = useState<boolean>(!!initial);
  const [saving, setSaving] = useState<boolean>(false);

  // Purchase is always one-time; Subscription needs a recurring frequency.
  useEffect(() => {
    if (productType === ProductType.Purchase && frequency !== 0) setFrequency(0);
    if (productType === ProductType.Subscription && frequency === 0) setFrequency(1);
  }, [productType, frequency]);

  const reload = async () => {
    if (!product) return;
    const r = await ProductService.get(product.productId);
    if (r.ok && r.data) {
      setProduct(r.data);
      onSaved();
    }
  };

  const validate = (): string | null => {
    if (!code.trim() || !name.trim()) return t("products.invalid_required", "Informe código e nome.");
    const delivery = deliveryPrice.trim() === "" ? 0 : toNumber(deliveryPrice);
    if (!isFinite(delivery) || delivery < 0) {
      return t("products.invalid_delivery", "O valor da entrega não pode ser negativo.");
    }
    const priceValue = toNumber(price);
    if (!freePrice && (!isFinite(priceValue) || priceValue < PRODUCT_MIN_PRICE)) {
      return t("products.invalid_price", "Informe o valor do produto (mínimo R$ 5,00).");
    }
    const commission = toNumber(commissionValue);
    if (!isFinite(commission) || commission < 0) {
      return t("products.invalid_commission", "Informe o valor da comissão.");
    }
    if (commissionType === ProductCommissionType.Percent && commission > 100) {
      return t("products.invalid_commission_percent", "A comissão em porcentagem deve ficar entre 0 e 100.");
    }
    if (commissionType === ProductCommissionType.Fixed) {
      if (commission <= 0 || (!freePrice && commission > priceValue)) {
        return t(
          "products.invalid_commission_fixed",
          "A comissão fixa deve ser maior que zero e não pode passar do valor do produto."
        );
      }
    }
    return null;
  };

  const submit = async () => {
    const problem = validate();
    if (problem) {
      toast.error(problem);
      return;
    }
    const body: ProductInsertInfo = {
      networkId,
      categoryId: categoryId ? parseInt(categoryId, 10) : null,
      code: code.trim(),
      name: name.trim(),
      description: description.trim() || null,
      priceType: freePrice ? ProductPriceType.Free : ProductPriceType.Fixed,
      price: freePrice ? null : Math.round(toNumber(price) * 100) / 100,
      deliveryPrice: deliveryPrice.trim() === "" ? 0 : Math.round(toNumber(deliveryPrice) * 100) / 100,
      commissionType,
      commissionValue: Math.round(toNumber(commissionValue) * 100) / 100,
      productType,
      frequency: productType === ProductType.Purchase ? 0 : frequency,
      isDonation,
      status,
    };

    setSaving(true);
    const r = product
      ? await ProductService.update({ ...body, productId: product.productId })
      : await ProductService.insert(body);
    setSaving(false);

    if (r.ok && r.data) {
      toast.success(
        product ? t("products.updated", "Produto atualizado.") : t("products.created", "Produto criado.")
      );
      setProduct(r.data);
      onSaved();
    } else {
      toast.error(r.message || t("products.save_error", "Não foi possível salvar o produto."));
    }
  };

  const frequencyOptions: ChargeFrequency[] =
    productType === ProductType.Purchase ? [0] : SUBSCRIPTION_FREQUENCIES;

  return (
    <Card>
      <CardContent className="space-y-5 pt-6">
        <h5 className="font-display text-lg font-semibold">
          {product ? t("products.edit", "Editar produto") : t("products.new", "Novo produto")}
        </h5>

        {/* Simple mode ---------------------------------------------------- */}
        <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
          <div className="space-y-1 md:col-span-2">
            <Label htmlFor="product-code">{t("products.code", "Código")}</Label>
            <Input id="product-code" maxLength={50} value={code} onChange={(e) => setCode(e.target.value)} />
          </div>
          <div className="space-y-1 md:col-span-4">
            <Label htmlFor="product-name">{t("products.name", "Nome")}</Label>
            <Input id="product-name" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />
          </div>
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
          {!freePrice && (
            <div className="space-y-1 md:col-span-2">
              <Label htmlFor="product-price">{t("products.price", "Valor (R$)")}</Label>
              <Input
                id="product-price"
                type="number"
                step="0.01"
                min={PRODUCT_MIN_PRICE}
                value={price}
                onChange={(e) => setPrice(e.target.value)}
              />
              <p className="text-xs text-graphite-500">{t("billing_min_amount", "Valor mínimo: R$ 5,00")}</p>
            </div>
          )}
          <div className="space-y-1 md:col-span-2">
            <Label htmlFor="product-commission-type">{t("products.commission_type", "Tipo de comissão")}</Label>
            <Select
              id="product-commission-type"
              value={commissionType}
              onChange={(e) => setCommissionType(parseInt(e.target.value, 10) as ProductCommissionType)}
            >
              <option value={ProductCommissionType.Percent}>
                {t("products.commission_percent", "Porcentagem (%)")}
              </option>
              <option value={ProductCommissionType.Fixed}>{t("products.commission_fixed", "Valor fixo (R$)")}</option>
            </Select>
          </div>
          <div className="space-y-1 md:col-span-2">
            <Label htmlFor="product-commission-value">{t("products.commission_value", "Comissão")}</Label>
            <Input
              id="product-commission-value"
              type="number"
              step="0.01"
              min={0}
              value={commissionValue}
              onChange={(e) => setCommissionValue(e.target.value)}
            />
          </div>
        </div>

        {/* More options --------------------------------------------------- */}
        <div className="rounded-md border border-graphite-200">
          <button
            type="button"
            className="flex w-full items-center gap-2 px-4 py-3 text-left text-sm font-semibold text-graphite-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500"
            aria-expanded={showMore}
            aria-controls="product-more-options"
            onClick={() => setShowMore((v) => !v)}
          >
            {showMore ? (
              <ChevronDown size={16} aria-hidden="true" />
            ) : (
              <ChevronRight size={16} aria-hidden="true" />
            )}
            {t("products.more_options", "Mais opções")}
          </button>

          {showMore && (
            <div id="product-more-options" className="space-y-4 border-t border-graphite-200 p-4">
              <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
                <div className="space-y-1">
                  <Label htmlFor="product-category">{t("products.category", "Categoria")}</Label>
                  <Select id="product-category" value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
                    <option value="">{t("products.no_category", "Sem categoria")}</option>
                    {categories.map((c) => (
                      <option key={c.categoryId} value={c.categoryId}>
                        {c.name}
                      </option>
                    ))}
                  </Select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="product-status">{t("products.status", "Situação")}</Label>
                  <Select
                    id="product-status"
                    value={status}
                    onChange={(e) => setStatus(parseInt(e.target.value, 10) as ProductStatus)}
                  >
                    <option value={ProductStatus.Active}>{t("products.status_active", "Ativo")}</option>
                    <option value={ProductStatus.Inactive}>{t("products.status_inactive", "Inativo")}</option>
                  </Select>
                </div>
              </div>

              <div className="space-y-1">
                <Label htmlFor="product-description">{t("products.description", "Descrição")}</Label>
                <Textarea
                  id="product-description"
                  maxLength={2000}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                />
              </div>

              <div className="grid grid-cols-1 gap-4 md:grid-cols-3">
                <div className="space-y-1">
                  <Label htmlFor="product-delivery">{t("products.delivery", "Entrega (R$)")}</Label>
                  <Input
                    id="product-delivery"
                    type="number"
                    step="0.01"
                    min={0}
                    value={deliveryPrice}
                    onChange={(e) => setDeliveryPrice(e.target.value)}
                  />
                </div>
                <div className="space-y-1">
                  <Label htmlFor="product-type">{t("products.type", "Tipo")}</Label>
                  <Select
                    id="product-type"
                    value={productType}
                    onChange={(e) => setProductType(parseInt(e.target.value, 10) as ProductType)}
                  >
                    <option value={ProductType.Purchase}>{t("products.type_purchase", "Compra")}</option>
                    <option value={ProductType.Subscription}>{t("products.type_subscription", "Assinatura")}</option>
                  </Select>
                </div>
                <div className="space-y-1">
                  <Label htmlFor="product-frequency">{t("products.frequency", "Periodicidade")}</Label>
                  <Select
                    id="product-frequency"
                    value={frequency}
                    disabled={productType === ProductType.Purchase}
                    onChange={(e) => setFrequency(parseInt(e.target.value, 10) as ChargeFrequency)}
                  >
                    {frequencyOptions.map((f) => (
                      <option key={f} value={f}>
                        {t(FREQUENCY_LABELS[f][0], FREQUENCY_LABELS[f][1])}
                      </option>
                    ))}
                  </Select>
                </div>
              </div>

              <div className="flex flex-col gap-3 sm:flex-row sm:gap-8">
                <label className="flex items-center gap-2 text-sm">
                  <Checkbox checked={freePrice} onChange={(e) => setFreePrice(e.target.checked)} />
                  {t("products.free_price", "Preço livre (o vendedor informa o valor na cobrança)")}
                </label>
                <label className="flex items-center gap-2 text-sm">
                  <Checkbox checked={isDonation} onChange={(e) => setIsDonation(e.target.checked)} />
                  {t("products.is_donation", "É uma doação")}
                </label>
              </div>
            </div>
          )}
        </div>

        {/* Photos --------------------------------------------------------- */}
        {product ? (
          <ProductImageGallery productId={product.productId} images={product.images ?? []} onChanged={reload} />
        ) : (
          <p className="text-xs text-graphite-500">
            {t("products.images_after_save", "Salve o produto para adicionar fotos.")}
          </p>
        )}

        <div className="flex gap-2 pt-2">
          <Button type="button" onClick={submit} disabled={saving}>
            {saving ? t("products.saving", "Salvando...") : t("products.save", "Salvar")}
          </Button>
          <Button type="button" variant="outline" onClick={onClose} disabled={saving}>
            {product ? t("products.close", "Fechar") : t("billing_cancel", "Cancelar")}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
