import ProviderResult from "./ProviderResult";
import UrlProviderResult from "./UrlProviderResult";

interface IImageProvider {
    loading: boolean;

    networkImage: string;
    productImage: string;

    uploadImageNetwork: (networkId: number, file: Blob) => Promise<UrlProviderResult>;
    uploadImageProduct: (productId: number, file: Blob) => Promise<UrlProviderResult>;
}

export default IImageProvider;