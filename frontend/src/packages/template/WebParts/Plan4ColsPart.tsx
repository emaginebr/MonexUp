import { useNavigate, useParams } from "react-router-dom";
import { Card } from "../../../Components/ui/card";
import { Button } from "../../../Components/ui/button";
import { showFrequencyMax, showFrequencyMin } from "../../../Components/Functions";
import Skeleton from "react-loading-skeleton";
import { StringDictionary } from "../../../Components/StringDictionary";
import ProductInfo from "../../../DTO/Domain/ProductInfo";
import EditMode from "../Components/EditMode";
import { useTranslation } from "react-i18next";

interface IPlan4Colsaram {
    loading: boolean,
    products?: ProductInfo[],
    isEditing: boolean,
    variables: StringDictionary
};

export default function Plan4ColsPart(param: IPlan4Colsaram) {

    let navigate = useNavigate();

    const { t } = useTranslation();

    let { networkSlug, sellerSlug } = useParams();

    return (
        <>
            <section id="plans" className="py-2">
                <div className="mx-auto w-full max-w-7xl px-4 pb-12">
                    <div className="flex flex-wrap">
                        <div className="w-full text-center">
                            <div className="lc-block mb-6">
                                <h2 className="mb-0 text-5xl sm:text-6xl lg:text-7xl">
                                    <b>{param.loading ?
                                        <Skeleton />
                                        :
                                        <>
                                            <EditMode.Text
                                                name="PLAN_TITLE"
                                                value={param.variables["PLAN_TITLE"]}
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
                                            name="PLAN_DESCRIPTION"
                                            value={param.variables["PLAN_DESCRIPTION"]}
                                            isEditing={param.isEditing}
                                        />
                                    </>
                                }</p>
                            </div>
                        </div>
                    </div>
                    <div className="grid grid-cols-1 gap-x-6 gap-y-4 text-center md:grid-cols-2 lg:grid-cols-4">
                        {param.loading ?
                            <>
                                {[1, 2, 3, 4].map((index) => {
                                    return (
                                        <div key={index} className="text-graphite-900 my-2">
                                            <Card className="overflow-hidden border-mnx-neutral-200 bg-white text-graphite-900 shadow-none">
                                                <div className="border-b border-mnx-neutral-200 bg-mnx-neutral-50 px-4 py-2">
                                                    <h4 className="my-0 text-2xl font-medium"><Skeleton /></h4>
                                                </div>
                                                <div className="p-4">
                                                    <div className="mb-2">
                                                        <span className="block text-5xl"><Skeleton /></span>
                                                        <span className="block text-xl font-light"><Skeleton /></span>
                                                    </div>
                                                    <div className="my-6 lc-block">
                                                        <div>
                                                            <ul className="list-none p-0">
                                                                <li><Skeleton /></li>
                                                            </ul>
                                                        </div>
                                                    </div>
                                                    <div className="grid lc-block">
                                                        <Button variant="outline-primary" size="lg" disabled>Order Now</Button>
                                                    </div>
                                                </div>
                                            </Card>
                                        </div>
                                    );
                                })}
                            </>
                            :
                            param.products?.map((product) => {
                                return (
                                    <div key={product.productId} className="text-graphite-900 my-2">
                                        <Card className="overflow-hidden border-mnx-neutral-200 bg-white text-graphite-900 shadow-none">
                                            <div className="border-b border-mnx-neutral-200 bg-mnx-neutral-50 px-4 py-2">
                                                <h4 className="my-0 text-2xl font-medium">{product.name}</h4>
                                            </div>
                                            <div className="p-4">
                                                <div className="mb-2">
                                                    <span className="text-5xl"><b>${product.price}</b></span>
                                                    <span className="text-xl font-light">/{showFrequencyMin(product.frequency, t)}</span>
                                                </div>
                                                <div className="my-6 lc-block">
                                                    <div>
                                                        <ul className="list-none p-0">
                                                            <li>{showFrequencyMax(product.frequency, t)}</li>
                                                        </ul>
                                                    </div>
                                                </div>
                                                <div className="grid lc-block">
                                                    <Button variant="outline-primary" size="lg" onClick={() => {
                                                        navigate(sellerSlug ?
                                                            "/" + networkSlug + "/@/" + sellerSlug + "/" + product.slug
                                                            :
                                                            "/" + networkSlug + "/" + product.slug
                                                        );
                                                    }}>Order Now</Button>
                                                </div>
                                            </div>
                                        </Card>
                                    </div>
                                );
                            })
                        }
                    </div>
                </div>
            </section>
        </>
    );
}
