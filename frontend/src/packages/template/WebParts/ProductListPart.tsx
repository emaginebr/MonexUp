import { Card } from "../../../Components/ui/card";
import {
    Pagination,
    PaginationItem,
    PaginationButton,
    PaginationPrev,
    PaginationNext,
} from "../../../Components/ui/pagination";
import { ChevronsLeft, ChevronsRight, Loader2 } from "lucide-react";
import ProductListPagedInfo from "../../../DTO/Domain/ProductListPagedInfo";
import { Link } from "react-router-dom";
import { showFrequencyMin } from "../../../Components/Functions";
import Skeleton from "react-loading-skeleton";
import EditMode from "../Components/EditMode";
import { StringDictionary } from "../../../Components/StringDictionary";
import { useTranslation } from "react-i18next";

interface IProductListParam {
    loading: boolean;
    networkSlug: string;
    sellerSlug?: string;
    ProductResult: ProductListPagedInfo;
    isEditing: boolean,
    variables: StringDictionary,
    onChangePage: (pageNum: number) => void;
}

export default function ProductListPart(param: IProductListParam) {

    const { t } = useTranslation();

    const pageNum = param.ProductResult?.pageNum;
    const pageCount = param.ProductResult?.pageCount;

    return (

        <div className="mx-auto w-full max-w-7xl px-4 py-6">
            <div className="flex flex-wrap">
                <div className="w-full text-center">
                    <div className="lc-block mb-1">
                        <h2 className="mb-0 text-5xl sm:text-6xl lg:text-7xl">
                            <b>{param.loading ?
                                <Skeleton />
                                :
                                <>
                                    <EditMode.Text
                                        name="PRODUCT_TITLE"
                                        value={param.variables["PRODUCT_TITLE"]}
                                        isEditing={param.isEditing}
                                    />
                                </>
                            }</b>
                        </h2>
                        <p>{param.loading ?
                            <Skeleton />
                            :
                            <>
                                <EditMode.Text
                                    name="PRODUCT_DESCRIPTION"
                                    value={param.variables["PRODUCT_DESCRIPTION"]}
                                    isEditing={param.isEditing}
                                />
                            </>
                        }</p>
                    </div>
                </div>
            </div>
            {param.loading &&
                <div className="flex justify-center py-4" role="status">
                    <Loader2 className="size-8 animate-spin" aria-hidden="true" />
                    <span className="sr-only">Loading...</span>
                </div>
            }
            <div className="mb-12 grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
                {!param.loading && param.ProductResult?.products.map((product) => {
                    return (
                        <div key={product.slug}>
                            <Card className="p-4 shadow-lg">
                                <img src={product.imageUrl} alt="" className="w-full rounded-md" />
                                <div className="p-4">
                                    <div className="lc-block text-center mb-4">
                                        <div>
                                            <h3 className="text-2xl font-medium"><Link to={"/@/" + param.sellerSlug + "/" + product.slug}>{product.name}</Link></h3>
                                        </div>
                                    </div>
                                    <div className="lc-block text-center">
                                        ${product.price} / {showFrequencyMin(product.frequency, t)}
                                    </div>
                                </div>
                            </Card>
                        </div>
                    );
                })}
            </div>
            {!param.loading && param.ProductResult &&
                <div className="text-center">
                    <Pagination className="justify-center">
                        <PaginationItem>
                            <PaginationButton
                                aria-label={t("pagination_first", "First page")}
                                disabled={!(pageNum > 1)}
                                onClick={() => param.onChangePage(1)}>
                                <ChevronsLeft className="size-4" aria-hidden="true" />
                            </PaginationButton>
                        </PaginationItem>
                        <PaginationItem>
                            <PaginationPrev
                                disabled={!(pageNum > 1)}
                                onClick={() => param.onChangePage(pageNum - 1)} />
                        </PaginationItem>
                        <PaginationItem aria-hidden="true" className="px-2">&hellip;</PaginationItem>

                        {[pageNum - 2, pageNum - 1].map((n) => n >= 1 &&
                            <PaginationItem key={n}>
                                <PaginationButton onClick={() => param.onChangePage(n)}>{n}</PaginationButton>
                            </PaginationItem>
                        )}
                        <PaginationItem>
                            <PaginationButton active>{pageNum}</PaginationButton>
                        </PaginationItem>
                        {[pageNum + 1, pageNum + 2].map((n) => n <= pageCount &&
                            <PaginationItem key={n}>
                                <PaginationButton onClick={() => param.onChangePage(n)}>{n}</PaginationButton>
                            </PaginationItem>
                        )}

                        <PaginationItem aria-hidden="true" className="px-2">&hellip;</PaginationItem>
                        <PaginationItem>
                            <PaginationNext
                                disabled={!(pageNum < pageCount)}
                                onClick={() => param.onChangePage(pageCount)} />
                        </PaginationItem>
                        <PaginationItem>
                            <PaginationButton
                                aria-label={t("pagination_last", "Last page")}
                                disabled={!(pageNum < pageCount)}
                                onClick={() => param.onChangePage(pageCount)}>
                                <ChevronsRight className="size-4" aria-hidden="true" />
                            </PaginationButton>
                        </PaginationItem>
                    </Pagination>
                </div>
            }
        </div>
    );
}
