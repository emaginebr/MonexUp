import { ChangeEvent, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { toast } from "sonner";
import { ImagePlus, Star, Trash2 } from "lucide-react";

import { Button } from "../../Components/ui/button";
import ProductService from "../../Services/ProductService";
import {
  PRODUCT_IMAGE_MAX_BYTES,
  PRODUCT_IMAGE_TYPES,
  PRODUCT_MAX_IMAGES,
  ProductImageInfo,
} from "../../types/product";

interface Props {
  productId: number;
  images: ProductImageInfo[];
  /** Re-fetches the product after any change so the parent shows the server state. */
  onChanged: () => Promise<void>;
}

/** Photo gallery of a product: upload (JPG/PNG/WEBP, up to 5 MB, max 10), set main, remove. */
export default function ProductImageGallery({ productId, images, onChanged }: Props) {
  const { t } = useTranslation();
  const inputRef = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState<boolean>(false);

  const failure = (message?: string) =>
    toast.error(message || t("products.image_error", "Não foi possível concluir a operação com a foto."));

  const onFiles = async (e: ChangeEvent<HTMLInputElement>) => {
    const files = Array.from(e.target.files ?? []);
    e.target.value = "";
    if (files.length === 0) return;

    let count = images.length;
    setBusy(true);
    for (const file of files) {
      if (count >= PRODUCT_MAX_IMAGES) {
        toast.error(t("products.image_limit", "O produto já tem 10 fotos."));
        break;
      }
      if (!PRODUCT_IMAGE_TYPES.includes(file.type)) {
        toast.error(t("products.image_type", "Use uma imagem JPG, PNG ou WEBP."));
        continue;
      }
      if (file.size > PRODUCT_IMAGE_MAX_BYTES) {
        toast.error(t("products.image_size", "A foto deve ter no máximo 5 MB."));
        continue;
      }
      const r = await ProductService.uploadImage(productId, file);
      if (r.ok) count++;
      else failure(r.message);
    }
    await onChanged();
    setBusy(false);
  };

  const setMain = async (imageId: number) => {
    setBusy(true);
    const r = await ProductService.setMainImage(productId, imageId);
    if (!r.ok) failure(r.message);
    await onChanged();
    setBusy(false);
  };

  const remove = async (imageId: number) => {
    setBusy(true);
    const r = await ProductService.removeImage(productId, imageId);
    if (!r.ok) failure(r.message);
    await onChanged();
    setBusy(false);
  };

  return (
    <section className="space-y-3" aria-label={t("products.images", "Fotos")}>
      <div className="flex items-center justify-between gap-3">
        <div>
          <h6 className="font-display text-base font-semibold">{t("products.images", "Fotos")}</h6>
          <p className="text-xs text-graphite-500">
            {t("products.images_hint", "JPG, PNG ou WEBP, até 5 MB cada, no máximo 10 fotos.")} ({images.length}/
            {PRODUCT_MAX_IMAGES})
          </p>
        </div>
        <Button
          type="button"
          variant="outline"
          disabled={busy || images.length >= PRODUCT_MAX_IMAGES}
          onClick={() => inputRef.current?.click()}
        >
          <ImagePlus size={16} aria-hidden="true" className="mr-1" />
          {t("products.add_images", "Adicionar fotos")}
        </Button>
        <input
          ref={inputRef}
          type="file"
          multiple
          accept={PRODUCT_IMAGE_TYPES.join(",")}
          className="hidden"
          onChange={onFiles}
        />
      </div>

      {images.length === 0 ? (
        <p className="rounded-md border border-dashed border-graphite-200 p-6 text-center text-sm text-graphite-500">
          {t("products.no_images", "Nenhuma foto cadastrada.")}
        </p>
      ) : (
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-5">
          {images.map((img) => (
            <li
              key={img.imageId}
              className={`group relative overflow-hidden rounded-md border ${
                img.isMain ? "border-orange-500 ring-2 ring-orange-500/30" : "border-graphite-200"
              }`}
            >
              <img src={img.url} alt="" className="aspect-square w-full object-cover" loading="lazy" />
              {img.isMain && (
                <span className="absolute left-1 top-1 rounded-full bg-orange-500 px-2 py-0.5 text-[0.65rem] font-semibold text-white">
                  {t("products.main_image", "Principal")}
                </span>
              )}
              <div className="absolute inset-x-0 bottom-0 flex justify-end gap-1 bg-graphite-900/70 p-1">
                {!img.isMain && (
                  <button
                    type="button"
                    disabled={busy}
                    onClick={() => setMain(img.imageId)}
                    aria-label={t("products.set_main", "Definir como principal")}
                    title={t("products.set_main", "Definir como principal")}
                    className="inline-flex h-8 w-8 items-center justify-center rounded text-white hover:bg-white/20 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500 disabled:opacity-50"
                  >
                    <Star size={16} aria-hidden="true" />
                  </button>
                )}
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => remove(img.imageId)}
                  aria-label={t("products.remove_image", "Remover foto")}
                  title={t("products.remove_image", "Remover foto")}
                  className="inline-flex h-8 w-8 items-center justify-center rounded text-white hover:bg-white/20 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-500 disabled:opacity-50"
                >
                  <Trash2 size={16} aria-hidden="true" />
                </button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
