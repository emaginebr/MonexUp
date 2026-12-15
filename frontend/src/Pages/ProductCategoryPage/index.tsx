import { FormEvent, useCallback, useContext, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { Check, Pencil, Trash2, X } from "lucide-react";

import ConfirmModal from "../../Components/ConfirmModal";
import { Button } from "../../Components/ui/button";
import { Card, CardContent } from "../../Components/ui/card";
import { Input } from "../../Components/ui/input";
import { Skeleton } from "../../Components/ui/skeleton";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import { UserRoleEnum } from "../../DTO/Enum/UserRoleEnum";
import ProductCategoryService from "../../Services/ProductCategoryService";
import { ProductCategoryInfo } from "../../types/product";

/** ProductCategoryPage — `/admin/product-categories`: list, create, rename and delete categories. */
export default function ProductCategoryPage() {
  const { t } = useTranslation();
  const networkContext = useContext(NetworkContext);
  const network = networkContext?.network;
  const isManager = (networkContext?.currentRole ?? UserRoleEnum.NoRole) >= UserRoleEnum.NetworkManager;
  const networkId = network?.networkId;

  const [categories, setCategories] = useState<ProductCategoryInfo[]>([]);
  const [loading, setLoading] = useState<boolean>(false);
  const [newName, setNewName] = useState<string>("");
  const [creating, setCreating] = useState<boolean>(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editName, setEditName] = useState<string>("");
  const [deleteTarget, setDeleteTarget] = useState<ProductCategoryInfo | null>(null);
  const [deleting, setDeleting] = useState<boolean>(false);

  const load = useCallback(async () => {
    if (!networkId) return;
    setLoading(true);
    const r = await ProductCategoryService.list(networkId);
    setLoading(false);
    if (r.ok && r.data) setCategories(r.data);
    else toast.error(r.message || t("products.categories_load_error", "Não foi possível carregar as categorias."));
  }, [networkId, t]);

  useEffect(() => {
    load();
  }, [load]);

  const create = async (e: FormEvent) => {
    e.preventDefault();
    if (!networkId || !newName.trim()) return;
    setCreating(true);
    const r = await ProductCategoryService.insert({ networkId, name: newName.trim() });
    setCreating(false);
    if (r.ok) {
      toast.success(t("products.category_created", "Categoria criada."));
      setNewName("");
      load();
    } else {
      toast.error(r.message || t("products.category_save_error", "Não foi possível salvar a categoria."));
    }
  };

  const saveRename = async (categoryId: number) => {
    if (!editName.trim()) return;
    const r = await ProductCategoryService.update({ categoryId, name: editName.trim() });
    if (r.ok) {
      toast.success(t("products.category_updated", "Categoria atualizada."));
      setEditingId(null);
      load();
    } else {
      toast.error(r.message || t("products.category_save_error", "Não foi possível salvar a categoria."));
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    setDeleting(true);
    const r = await ProductCategoryService.remove(deleteTarget.categoryId);
    setDeleting(false);
    setDeleteTarget(null);
    if (r.ok) {
      toast.success(t("products.category_deleted", "Categoria excluída."));
      load();
    } else {
      // 409: category still has products.
      toast.error(
        r.message ||
          (r.httpStatus === 409
            ? t(
                "products.category_delete_conflict",
                "Mova ou remova os produtos desta categoria antes de excluí-la."
              )
            : t("products.category_delete_error", "Não foi possível excluir a categoria."))
      );
    }
  };

  if (!network) return null;

  if (!isManager) {
    return (
      <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
        <div className="max-w-container mx-auto px-shell pt-6 pb-12">
          <p className="text-sm text-graphite-500">
            {t("products.not_authorized", "Você não tem permissão para gerenciar o catálogo desta rede.")}
          </p>
        </div>
      </main>
    );
  }

  return (
    <main className="mnx-surface-light bg-mnx-neutral-50 min-h-screen">
      <div className="max-w-container mx-auto px-shell pt-6 pb-12 space-y-6">
        <header className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="font-display text-2xl font-semibold">
              {t("products.categories_title", "Categorias de produtos")}
            </h1>
            <p className="text-sm text-graphite-500">{network.name}</p>
          </div>
          <Button asChild variant="outline">
            <Link to="/admin/products">{t("products.title", "Produtos")}</Link>
          </Button>
        </header>

        <form onSubmit={create} className="flex flex-col gap-2 sm:flex-row">
          <Input
            value={newName}
            maxLength={100}
            placeholder={t("products.category_name", "Nome da categoria")}
            aria-label={t("products.category_name", "Nome da categoria")}
            onChange={(e) => setNewName(e.target.value)}
          />
          <Button type="submit" disabled={creating || !newName.trim()}>
            {t("products.category_add", "Adicionar categoria")}
          </Button>
        </form>

        <Card>
          <CardContent className="p-0">
            {loading ? (
              <div className="space-y-3 p-6" aria-busy="true">
                <Skeleton className="h-10 w-full" />
                <Skeleton className="h-10 w-full" />
              </div>
            ) : categories.length === 0 ? (
              <p className="p-8 text-center text-sm text-graphite-500">
                {t("products.categories_empty", "Nenhuma categoria cadastrada.")}
              </p>
            ) : (
              <ul className="divide-y divide-mnx-neutral-100">
                {categories.map((c) => (
                  <li key={c.categoryId} className="flex items-center gap-3 px-4 py-3">
                    {editingId === c.categoryId ? (
                      <>
                        <Input
                          autoFocus
                          value={editName}
                          maxLength={100}
                          aria-label={t("products.category_name", "Nome da categoria")}
                          onChange={(e) => setEditName(e.target.value)}
                          onKeyDown={(e) => {
                            if (e.key === "Enter") saveRename(c.categoryId);
                            if (e.key === "Escape") setEditingId(null);
                          }}
                        />
                        <Button
                          type="button"
                          variant="outline"
                          size="icon"
                          aria-label={t("products.save", "Salvar")}
                          onClick={() => saveRename(c.categoryId)}
                        >
                          <Check size={16} aria-hidden="true" />
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          size="icon"
                          aria-label={t("billing_cancel", "Cancelar")}
                          onClick={() => setEditingId(null)}
                        >
                          <X size={16} aria-hidden="true" />
                        </Button>
                      </>
                    ) : (
                      <>
                        <div className="min-w-0 flex-1">
                          <p className="truncate font-medium text-graphite-900">{c.name}</p>
                          <p className="text-xs text-graphite-500">
                            {t("products.category_count", "{{count}} produto(s)", { count: c.productCount ?? 0 })}
                          </p>
                        </div>
                        <Button
                          type="button"
                          variant="outline"
                          size="icon"
                          aria-label={t("products.category_rename", "Renomear categoria")}
                          title={t("products.category_rename", "Renomear categoria")}
                          onClick={() => {
                            setEditingId(c.categoryId);
                            setEditName(c.name);
                          }}
                        >
                          <Pencil size={16} aria-hidden="true" />
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          size="icon"
                          aria-label={t("products.category_delete", "Excluir categoria")}
                          title={t("products.category_delete", "Excluir categoria")}
                          onClick={() => setDeleteTarget(c)}
                        >
                          <Trash2 size={16} aria-hidden="true" />
                        </Button>
                      </>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </CardContent>
        </Card>
      </div>

      <ConfirmModal
        show={deleteTarget !== null}
        title={t("products.category_delete", "Excluir categoria")}
        message={t("products.category_delete_message", "Deseja excluir esta categoria?")}
        loading={deleting}
        onClose={() => setDeleteTarget(null)}
        onConfirm={confirmDelete}
      />
    </main>
  );
}
