import { useCallback, useContext, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { ChevronLeft, ChevronRight, Pencil, Trash2 } from "lucide-react";

import ConfirmModal from "../../Components/ConfirmModal";
import { Badge } from "../../Components/ui/badge";
import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Input } from "../../Components/ui/input";
import { Select } from "../../Components/ui/select";
import { Skeleton } from "../../Components/ui/skeleton";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import { UserRoleEnum } from "../../DTO/Enum/UserRoleEnum";
import ProductCategoryService from "../../Services/ProductCategoryService";
import ProductService from "../../Services/ProductService";
import {
  ProductCategoryInfo,
  ProductInfo,
  ProductPriceType,
  ProductStatus,
} from "../../types/product";
import { FREQUENCY_LABELS, formatMoney } from "../PayPage/payHelpers";
import ProductForm from "./ProductForm";

/**
 * ProductManagePage — `/admin/products`. Paginated catalog of the active network.
 * Managers create / edit / delete; other members only browse active products.
 */
export default function ProductManagePage() {
  const { t, i18n } = useTranslation();
  const locale = i18n.language || "pt";
  const networkContext = useContext(NetworkContext);
  const network = networkContext?.network;
  const isManager = (networkContext?.currentRole ?? UserRoleEnum.NoRole) >= UserRoleEnum.NetworkManager;

  const [keyword, setKeyword] = useState<string>("");
  const [debouncedKeyword, setDebouncedKeyword] = useState<string>("");
  const [categoryFilter, setCategoryFilter] = useState<string>("");
  const [statusFilter, setStatusFilter] = useState<string>("");

  const [items, setItems] = useState<ProductInfo[]>([]);
  const [categories, setCategories] = useState<ProductCategoryInfo[]>([]);
  const [pageNum, setPageNum] = useState<number>(1);
  const [pageCount, setPageCount] = useState<number>(1);
  const [loading, setLoading] = useState<boolean>(false);

  const [formOpen, setFormOpen] = useState<boolean>(false);
  const [editing, setEditing] = useState<ProductInfo | null>(null);
  const [formKey, setFormKey] = useState<number>(0);
  const [deleteTarget, setDeleteTarget] = useState<ProductInfo | null>(null);
  const [deleting, setDeleting] = useState<boolean>(false);

  const networkId = network?.networkId;

  useEffect(() => {
    const id = setTimeout(() => setDebouncedKeyword(keyword.trim()), 300);
    return () => clearTimeout(id);
  }, [keyword]);

  const fetchPage = useCallback(
    async (page: number) => {
      if (!networkId) return;
      setLoading(true);
      const r = await ProductService.search({
        networkId,
        keyword: debouncedKeyword || undefined,
        categoryId: categoryFilter ? parseInt(categoryFilter, 10) : null,
        status: isManager && statusFilter ? (parseInt(statusFilter, 10) as ProductStatus) : null,
        pageNum: page,
      });
      setLoading(false);
      if (r.ok && r.data) {
        setItems(r.data.items ?? []);
        setPageNum(r.data.pageNum || 1);
        setPageCount(r.data.pageCount || 1);
      } else {
        toast.error(r.message || t("products.load_error", "Não foi possível carregar os produtos."));
      }
    },
    [networkId, debouncedKeyword, categoryFilter, statusFilter, isManager, t]
  );

  useEffect(() => {
    fetchPage(1);
  }, [fetchPage]);

  useEffect(() => {
    if (!networkId) return;
    ProductCategoryService.list(networkId).then((r) => {
      if (r.ok && r.data) setCategories(r.data);
    });
  }, [networkId]);

  const openNew = () => {
    setEditing(null);
    setFormKey((k) => k + 1);
    setFormOpen(true);
  };

  const openEdit = async (p: ProductInfo) => {
    // The list item may omit the gallery; load the full product.
    const r = await ProductService.get(p.productId);
    setEditing(r.ok && r.data ? r.data : p);
    setFormKey((k) => k + 1);
    setFormOpen(true);
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    const r = await ProductService.remove(deleteTarget.productId);
    setDeleting(false);
    setDeleteTarget(null);
    if (r.ok) {
      toast.success(t("products.deleted", "Produto excluído."));
      fetchPage(pageNum);
    } else {
      // 409: product has charges -> API message tells the user to deactivate it.
      toast.error(
        r.httpStatus === 409
          ? r.message || t("products.delete_conflict", "Produto com cobranças não pode ser excluído; desative-o.")
          : r.message || t("products.delete_error", "Não foi possível excluir o produto.")
      );
    }
  };

  if (!network) return null;

  return (
    <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
      <div className="max-w-container mx-auto px-shell pt-6 pb-12 space-y-6">
        <header className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="font-display text-2xl font-semibold">{t("products.title", "Produtos")}</h1>
            <p className="text-sm text-graphite-500">{network.name}</p>
          </div>
          {isManager && (
            <div className="flex gap-2">
              <Button asChild variant="outline">
                <Link to="/admin/product-categories">{t("products.categories", "Categorias")}</Link>
              </Button>
              {!formOpen && <Button onClick={openNew}>{t("products.new", "Novo produto")}</Button>}
            </div>
          )}
        </header>

        {isManager && formOpen && (
          <ProductForm
            key={formKey}
            networkId={network.networkId}
            product={editing}
            categories={categories}
            onClose={() => setFormOpen(false)}
            onSaved={() => fetchPage(pageNum)}
          />
        )}

        <section aria-label={t("products.filters", "Filtros")} className="grid grid-cols-1 gap-3 md:grid-cols-4">
          <Input
            type="search"
            value={keyword}
            placeholder={t("products.search_placeholder", "Buscar por código ou nome")}
            aria-label={t("products.search_placeholder", "Buscar por código ou nome")}
            onChange={(e) => setKeyword(e.target.value)}
            className="md:col-span-2"
          />
          <Select
            value={categoryFilter}
            aria-label={t("products.category", "Categoria")}
            onChange={(e) => setCategoryFilter(e.target.value)}
          >
            <option value="">{t("products.all_categories", "Todas as categorias")}</option>
            {categories.map((c) => (
              <option key={c.categoryId} value={c.categoryId}>
                {c.name}
              </option>
            ))}
          </Select>
          {isManager && (
            <Select
              value={statusFilter}
              aria-label={t("products.status", "Situação")}
              onChange={(e) => setStatusFilter(e.target.value)}
            >
              <option value="">{t("products.all_statuses", "Todas as situações")}</option>
              <option value={ProductStatus.Active}>{t("products.status_active", "Ativo")}</option>
              <option value={ProductStatus.Inactive}>{t("products.status_inactive", "Inativo")}</option>
            </Select>
          )}
        </section>

        <Card>
          <CardContent className="p-0">
            {loading ? (
              <div className="space-y-3 p-6" aria-busy="true">
                <Skeleton className="h-14 w-full" />
                <Skeleton className="h-14 w-full" />
                <Skeleton className="h-14 w-full" />
              </div>
            ) : items.length === 0 ? (
              <p className="p-8 text-center text-sm text-graphite-500">
                {t("products.empty", "Nenhum produto encontrado.")}
              </p>
            ) : (
              <ul className="divide-y divide-mnx-neutral-100">
                {items.map((p) => {
                  const freq = FREQUENCY_LABELS[p.frequency];
                  return (
                    <li key={p.productId} className="flex items-center gap-4 px-4 py-3">
                      <div className="h-14 w-14 shrink-0 overflow-hidden rounded-md bg-graphite-100">
                        {p.mainImageUrl && (
                          <img src={p.mainImageUrl} alt="" className="h-full w-full object-cover" loading="lazy" />
                        )}
                      </div>
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="text-xs font-semibold uppercase tracking-wide text-graphite-500">
                            {p.code}
                          </span>
                          {p.isDonation && <Badge variant="soft">{t("products.donation", "Doação")}</Badge>}
                          {p.status === ProductStatus.Inactive && (
                            <Badge variant="secondary">{t("products.status_inactive", "Inativo")}</Badge>
                          )}
                        </div>
                        <p className="truncate font-medium text-graphite-900">{p.name}</p>
                        <p className="truncate text-xs text-graphite-500">
                          {[p.categoryName, freq ? t(freq[0], freq[1]) : null].filter(Boolean).join(" · ")}
                        </p>
                      </div>
                      <div className="shrink-0 text-right font-semibold tabular-nums">
                        {p.priceType === ProductPriceType.Free || p.price == null
                          ? t("products.free_price_short", "Preço livre")
                          : formatMoney(p.price, locale)}
                      </div>
                      {isManager && (
                        <div className="flex shrink-0 gap-1">
                          <Button
                            type="button"
                            variant="outline"
                            size="icon"
                            aria-label={t("products.edit", "Editar produto")}
                            title={t("products.edit", "Editar produto")}
                            onClick={() => openEdit(p)}
                          >
                            <Pencil size={16} aria-hidden="true" />
                          </Button>
                          <Button
                            type="button"
                            variant="outline"
                            size="icon"
                            aria-label={t("products.delete", "Excluir produto")}
                            title={t("products.delete", "Excluir produto")}
                            onClick={() => setDeleteTarget(p)}
                          >
                            <Trash2 size={16} aria-hidden="true" />
                          </Button>
                        </div>
                      )}
                    </li>
                  );
                })}
              </ul>
            )}
          </CardContent>
        </Card>

        {!loading && pageCount > 1 && (
          <nav className="flex items-center justify-center gap-3" aria-label={t("products.pagination", "Paginação")}>
            <Button
              type="button"
              variant="outline"
              size="icon"
              disabled={pageNum <= 1}
              aria-label={t("products.prev_page", "Página anterior")}
              onClick={() => fetchPage(pageNum - 1)}
            >
              <ChevronLeft size={16} aria-hidden="true" />
            </Button>
            <span className="text-sm text-graphite-700">
              {pageNum} / {pageCount}
            </span>
            <Button
              type="button"
              variant="outline"
              size="icon"
              disabled={pageNum >= pageCount}
              aria-label={t("products.next_page", "Próxima página")}
              onClick={() => fetchPage(pageNum + 1)}
            >
              <ChevronRight size={16} aria-hidden="true" />
            </Button>
          </nav>
        )}
      </div>

      <ConfirmModal
        show={deleteTarget !== null}
        title={t("products.delete", "Excluir produto")}
        message={t("products.delete_message", "Deseja excluir este produto? Esta ação não pode ser desfeita.")}
        loading={deleting}
        onClose={() => setDeleteTarget(null)}
        onConfirm={confirmDelete}
      />
    </main>
  );
}
