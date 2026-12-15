import { useContext, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Copy } from "lucide-react";
import { toast } from "sonner";

import NetworkContext from "../../Contexts/Network/NetworkContext";
import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { Select } from "../../Components/ui/select";
import ChargeService from "../../Services/ChargeService";
import ProductCategoryService from "../../Services/ProductCategoryService";
import ProductService from "../../Services/ProductService";
import { MIN_CHARGE_AMOUNT } from "../../types/payment";
import {
  ProductCategoryInfo,
  ProductInfo,
  ProductPriceType,
  ProductStatus,
  productInstallmentTotal,
} from "../../types/product";
import { FREQUENCY_LABELS, copyText, errorMessageKey, formatMoney } from "../PayPage/payHelpers";

interface Props {
  onCancel: () => void;
  onSuccess: (msg: string) => void;
  onError: (msg: string) => void;
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10);
}

export default function NewBillingForm(props: Props) {
  const { t, i18n } = useTranslation();
  const locale = i18n.language || "pt";
  const networkContext = useContext(NetworkContext);

  const [customerName, setCustomerName] = useState<string>("");
  const [customerEmail, setCustomerEmail] = useState<string>("");
  const [customerDocument, setCustomerDocument] = useState<string>("");
  const [customerPhone, setCustomerPhone] = useState<string>("");
  const [amount, setAmount] = useState<string>("");
  const [startDate, setStartDate] = useState<string>(todayIso());
  const [submitting, setSubmitting] = useState<boolean>(false);
  const [payUrl, setPayUrl] = useState<string | null>(null);

  // Product selector (active products only).
  const [productKeyword, setProductKeyword] = useState<string>("");
  const [debouncedKeyword, setDebouncedKeyword] = useState<string>("");
  const [productCategory, setProductCategory] = useState<string>("");
  const [categories, setCategories] = useState<ProductCategoryInfo[]>([]);
  const [products, setProducts] = useState<ProductInfo[]>([]);
  const [product, setProduct] = useState<ProductInfo | null>(null);

  const network = networkContext?.network;
  const networkId = network?.networkId;

  useEffect(() => {
    const id = setTimeout(() => setDebouncedKeyword(productKeyword.trim()), 300);
    return () => clearTimeout(id);
  }, [productKeyword]);

  useEffect(() => {
    if (!networkId) return;
    ProductCategoryService.list(networkId).then((r) => {
      if (r.ok && r.data) setCategories(r.data);
    });
  }, [networkId]);

  useEffect(() => {
    if (!networkId) return;
    ProductService.search({
      networkId,
      keyword: debouncedKeyword || undefined,
      categoryId: productCategory ? parseInt(productCategory, 10) : null,
      status: ProductStatus.Active,
      pageNum: 1,
    }).then((r) => {
      if (r.ok && r.data) setProducts((r.data.items ?? []).filter((p) => p.status === ProductStatus.Active));
    });
  }, [networkId, debouncedKeyword, productCategory]);

  if (!network) return null;

  const isFree = product?.priceType === ProductPriceType.Free;
  const frequency = product?.frequency ?? 0;
  const delivery = product?.deliveryPrice ?? 0;
  const amountValue = parseFloat(amount.replace(",", "."));
  const baseValue = isFree ? amountValue : product?.price ?? 0;
  const total = isFinite(baseValue) ? productInstallmentTotal(baseValue, delivery) : 0;
  const freq = FREQUENCY_LABELS[frequency];

  const onSelectProduct = (value: string) => {
    const id = parseInt(value, 10);
    setProduct(products.find((p) => p.productId === id) ?? null);
    setAmount("");
  };

  const submit = async () => {
    const docDigits = customerDocument.replace(/\D/g, "");
    if (
      !product ||
      !customerName.trim() ||
      !customerEmail.trim() ||
      (docDigits.length !== 11 && docDigits.length !== 14) ||
      (isFree && !isFinite(amountValue)) ||
      total < MIN_CHARGE_AMOUNT
    ) {
      props.onError(t("billing_form_invalid", "Preencha todos os campos obrigatórios."));
      return;
    }
    setSubmitting(true);
    const ret = await ChargeService.create({
      networkId: network.networkId,
      customerName: customerName.trim(),
      customerEmail: customerEmail.trim(),
      customerDocument: docDigits,
      customerPhone: customerPhone.replace(/\D/g, "") || undefined,
      productId: product.productId,
      amount: isFree ? Math.round(amountValue * 100) / 100 : undefined,
      startDate: frequency > 0 ? startDate : undefined,
    });
    setSubmitting(false);
    if (ret.ok && ret.data) {
      setPayUrl(ret.data.payUrl);
      props.onSuccess(t("billing_created", "Cobrança criada."));
    } else {
      props.onError(t(errorMessageKey(ret.code), "Não foi possível criar a cobrança."));
    }
  };

  const copyLink = async () => {
    if (!payUrl) return;
    const ok = await copyText(payUrl);
    if (ok) toast.success(t("pay.copied", "Copiado!"));
  };

  if (payUrl) {
    return (
      <Card>
        <CardContent className="space-y-4 pt-6">
          <h5 className="font-display text-lg font-semibold">
            {t("billing_link_ready", "Link de pagamento")}
          </h5>
          <p className="text-sm text-graphite-500">
            {t("billing_link_hint", "Envie este link ao cliente para ele escolher a forma de pagamento.")}
          </p>
          <div className="flex items-center gap-2">
            <Input readOnly value={payUrl} aria-label={t("billing_link_ready", "Link de pagamento")} />
            <Button type="button" onClick={copyLink}>
              <Copy size={16} aria-hidden="true" className="mr-1" />
              {t("pay.copy", "Copiar")}
            </Button>
          </div>
          <Button variant="link" className="mt-2" onClick={props.onCancel}>
            {t("billing_close", "Fechar")}
          </Button>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card>
      <CardContent className="space-y-4 pt-6">
        <h5 className="font-display text-lg font-semibold">{t("billing_new", "Nova cobrança")}</h5>

        <div className="space-y-1">
          <Label>{t("billing_customer_name", "Nome do cliente")}</Label>
          <Input type="text" value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
        </div>

        <div className="space-y-1">
          <Label>{t("billing_customer_email", "Email do cliente")}</Label>
          <Input type="email" value={customerEmail} onChange={(e) => setCustomerEmail(e.target.value)} />
        </div>

        <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
          <div className="space-y-1 md:col-span-3">
            <Label>{t("billing_customer_document", "CPF/CNPJ")}</Label>
            <Input
              type="text"
              inputMode="numeric"
              value={customerDocument}
              onChange={(e) => setCustomerDocument(e.target.value.replace(/\D/g, "").slice(0, 14))}
              maxLength={14}
            />
          </div>
          <div className="space-y-1 md:col-span-3">
            <Label>{t("billing_customer_phone_optional", "Telefone (opcional)")}</Label>
            <Input type="text" value={customerPhone} onChange={(e) => setCustomerPhone(e.target.value)} />
          </div>
        </div>

        <fieldset className="space-y-3 rounded-md border border-graphite-200 p-4">
          <legend className="px-1 text-sm font-semibold">{t("billing_product", "Produto")}</legend>
          <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
            <Input
              type="search"
              value={productKeyword}
              placeholder={t("products.search_placeholder", "Buscar por código ou nome")}
              aria-label={t("products.search_placeholder", "Buscar por código ou nome")}
              onChange={(e) => setProductKeyword(e.target.value)}
            />
            <Select
              value={productCategory}
              aria-label={t("products.category", "Categoria")}
              onChange={(e) => setProductCategory(e.target.value)}
            >
              <option value="">{t("products.all_categories", "Todas as categorias")}</option>
              {categories.map((c) => (
                <option key={c.categoryId} value={c.categoryId}>
                  {c.name}
                </option>
              ))}
            </Select>
          </div>
          <Select
            value={product ? product.productId : ""}
            aria-label={t("billing_product", "Produto")}
            onChange={(e) => onSelectProduct(e.target.value)}
          >
            <option value="">{t("billing_product_select", "Selecione um produto")}</option>
            {product && !products.some((p) => p.productId === product.productId) && (
              <option value={product.productId}>
                {product.code} - {product.name}
              </option>
            )}
            {products.map((p) => (
              <option key={p.productId} value={p.productId}>
                {p.code} - {p.name}
                {p.priceType === ProductPriceType.Fixed && p.price != null
                  ? ` (${formatMoney(p.price, locale)})`
                  : ""}
              </option>
            ))}
          </Select>
          {products.length === 0 && (
            <p className="text-xs text-graphite-500">
              {t("billing_product_none", "Nenhum produto ativo encontrado.")}
            </p>
          )}
        </fieldset>

        {product && (
          <div className="space-y-4">
            <div className="grid grid-cols-1 gap-4 md:grid-cols-6">
              {isFree && (
                <div className="space-y-1 md:col-span-2">
                  <Label>{t("billing_unit_price", "Valor (R$)")}</Label>
                  <Input
                    type="number"
                    step="0.01"
                    min={0}
                    value={amount}
                    onChange={(e) => setAmount(e.target.value)}
                  />
                  <p className="text-xs text-graphite-500">
                    {t("billing_amount_without_delivery", "Valor sem a entrega. Mínimo da parcela: R$ 5,00")}
                  </p>
                </div>
              )}
              {frequency > 0 && (
                <div className="space-y-1 md:col-span-2">
                  <Label>{t("billing_start_date", "Início da cobrança")}</Label>
                  <Input
                    type="date"
                    min={todayIso()}
                    value={startDate}
                    onChange={(e) => setStartDate(e.target.value)}
                  />
                </div>
              )}
            </div>

            <dl className="grid grid-cols-1 gap-3 rounded-md bg-graphite-100/60 p-4 text-sm sm:grid-cols-3">
              <div>
                <dt className="text-xs uppercase tracking-wide text-graphite-500">
                  {t("billing_frequency_label", "Periodicidade")}
                </dt>
                <dd className="font-medium">{freq ? t(freq[0], freq[1]) : ""}</dd>
              </div>
              <div>
                <dt className="text-xs uppercase tracking-wide text-graphite-500">
                  {t("billing_delivery", "Entrega")}
                </dt>
                <dd className="font-medium">{formatMoney(delivery, locale)}</dd>
              </div>
              <div>
                <dt className="text-xs uppercase tracking-wide text-graphite-500">
                  {frequency > 0 ? t("billing_total_installment", "Total por parcela") : t("billing_total", "Total")}
                </dt>
                <dd className="font-display font-semibold">{formatMoney(total, locale)}</dd>
              </div>
            </dl>
          </div>
        )}

        <div className="flex gap-2 pt-2">
          <Button type="button" onClick={submit} disabled={submitting}>
            {submitting ? t("billing_creating", "Criando...") : t("billing_create", "Criar cobrança")}
          </Button>
          <Button type="button" variant="outline" onClick={props.onCancel} disabled={submitting}>
            {t("billing_cancel", "Cancelar")}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
