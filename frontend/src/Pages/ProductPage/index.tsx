import { useContext, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import ProductContext from "../../Contexts/Product/ProductContext";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import MessageToast from "../../Components/MessageToast";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import AuthContext from "../../Contexts/Auth/AuthContext";
import PixPaymentForm from "./PixPaymentForm";
import UserForm from "./UserForm";
import { TemplateContext, strToPartEnum, WebsitePartEnum, EditMode, Product01Part } from "../../packages/template";
import TemplatePartInfo from "../../packages/template/DTO/TemplatePartInfo";
import SkeletonPage from "../../Components/SkeletonPage";

export default function ProductPage() {

    let { networkSlug, sellerSlug, productSlug } = useParams();

    const authContext = useContext(AuthContext);
    const networkContext = useContext(NetworkContext);
    const productContext = useContext(ProductContext);
    const templateContext = useContext(TemplateContext);

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    const throwError = (message: string) => {
        setDialog(MessageToastEnum.Error);
        setMessageText(message);
        setShowMessage(true);
    };
    const showSuccessMessage = (message: string) => {
        setDialog(MessageToastEnum.Success);
        setMessageText(message);
        setShowMessage(true);
    };

    const getUrl = () => {
        return "/" + networkSlug + ((sellerSlug) ? "/@/" + sellerSlug : "") + "/" + productSlug;
    };

    const ACCEPTABLE_PARTS: WebsitePartEnum[] = [
        WebsitePartEnum.PRODUCT01
    ];

    const TemplatePart = (part: TemplatePartInfo) => {
        switch (strToPartEnum(part.partKey)) {
            case WebsitePartEnum.PRODUCT01:
                return (
                    <>
                        <EditMode part={part} isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS}>
                            <Product01Part
                                loading={templateContext.loading}
                                product={productContext.product}
                                isEditing={templateContext.editMode}
                                variables={templateContext.page?.variables}
                            />
                        </EditMode>
                        <hr />
                    </>
                );
        }
    };

    useEffect(() => {
        //authContext.loadUserSession();
        if (networkSlug) {
            authContext.loadUserSession().then((authRet) => {
                if (authRet.sucesso) {
                    networkContext.getUserNetworkBySlug(networkSlug).then((retUserNetwork) => {
                        if (!retUserNetwork.sucesso) {
                            throwError(retUserNetwork.mensagemErro);
                            return;
                        }
                    });
                }
            });
            networkContext.getBySlug(networkSlug).then((ret) => {
                if (!ret.sucesso) {
                    throwError(ret.mensagemErro);
                }
            });
            templateContext.getNetworkPage(networkSlug, "network-product").then((ret) => {
                if (!ret.sucesso) {
                    throwError(ret.mensagemErro);
                    return;
                }
            });
        }
        productContext.getBySlug(productSlug).then((retProd) => {
            if (!retProd.sucesso) {
                throwError(retProd.mensagemErro);
            }
        });
    }, []);



    return (
        <>
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            ></MessageToast>
            <div className="mx-auto w-full max-w-7xl px-4">
                <div className="flex flex-wrap">
                    <div className="w-full py-6">
                        <div className="grid grid-cols-1 gap-6 md:grid-cols-12">
                            <div className="md:col-span-8">
                                <EditMode.New isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS} />
                                {templateContext.loading && <SkeletonPage />}
                                {templateContext.page?.parts.map((part) => {
                                    return (
                                        <>
                                            {TemplatePart(part)}
                                        </>
                                    )
                                })}
                            </div>
                            <div className="md:col-span-4">
                                {authContext.sessionInfo ?
                                    <PixPaymentForm
                                        productSlug={productSlug}
                                        networkSlug={networkSlug}
                                        sellerSlug={sellerSlug}
                                        setMessageError={throwError}
                                        setMessageSuccess={showSuccessMessage}
                                    />
                                    :
                                    <UserForm url={getUrl()} onSuccess={(msgSuccess) => {
                                        showSuccessMessage(msgSuccess);
                                    }} onThrowError={(msgError) =>
                                        throwError(msgError)
                                    } />
                                }
                            </div>
                        </div>

                    </div>
                </div>
            </div>
        </>
    );
}