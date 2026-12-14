import { StringDictionary } from "../../../Components/StringDictionary";
import ProductInfo from "../../../DTO/Domain/ProductInfo";

interface IProductParam {
    loading: boolean,
    product: ProductInfo,
    isEditing: boolean,
    variables: StringDictionary
};

export default function Product01Part(param: IProductParam) {
    return (
        <div className="flex flex-wrap">
            <div className="w-full">
                {param.product?.imageUrl &&
                    <>
                        <div className="w-full">
                            <div style={{
                                width: "100%",
                                height: "15rem",
                                backgroundImage: "url(" + param.product?.imageUrl + ")",
                                backgroundPosition: "center center",
                                backgroundRepeat: "no-repeat",
                                backgroundSize: "cover"
                            }} />
                        </div>
                        <hr className="my-4 border-mnx-neutral-200" />
                    </>
                }
                <h1 className="mb-2 text-4xl font-medium">{param.product?.name}</h1>
                <div dangerouslySetInnerHTML={{ __html: param.product?.description }}></div>
            </div>
        </div>
    );
}
