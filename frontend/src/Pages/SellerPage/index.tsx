import { useContext, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import UserContext from "../../Contexts/User/UserContext";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import MessageToast from "../../Components/MessageToast";
import { ProfilePart, TemplateContext, strToPartEnum, WebsitePartEnum, EditMode } from "../../packages/template";
import TemplatePartInfo from "../../packages/template/DTO/TemplatePartInfo";
import SkeletonPage from "../../Components/SkeletonPage";

export default function SellerPage() {

    let { networkSlug, sellerSlug } = useParams();

    const PAGE_SLUG = (networkSlug) ? "network-seller" : "seller";

    const networkContext = useContext(NetworkContext);
    const userContext = useContext(UserContext);
    const templateContext = useContext(TemplateContext);

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    const throwError = (message: string) => {
        setDialog(MessageToastEnum.Error);
        setMessageText(message);
        setShowMessage(true);
    };

    const ACCEPTABLE_PARTS: WebsitePartEnum[] = [
        WebsitePartEnum.PROFILE01
    ];

    const TemplatePart = (part: TemplatePartInfo) => {
        switch (strToPartEnum(part.partKey)) {
            case WebsitePartEnum.PROFILE01:
                return (
                    <>
                        <EditMode part={part} isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS}>
                            <ProfilePart
                                loading={networkContext.loadingSeller}
                                user={networkSlug ? networkContext.seller?.user : userContext.user}
                                userNetwork={networkContext.seller}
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
        if (networkSlug) {
            templateContext.getNetworkPage(networkSlug, PAGE_SLUG).then((ret) => {
                if (!ret.sucesso) {
                    throwError(ret.mensagemErro);
                    return;
                }
            });
            networkContext.getSellerBySlug(networkSlug, sellerSlug).then((ret) => {
                if (!ret.sucesso) {
                    throwError(ret.mensagemErro);
                }
            });
        }
        else {
            userContext.getBySlug(sellerSlug).then((ret) => {
                if (!ret.sucesso) {
                    throwError(ret.mensagemErro);
                }
            });
        }
    }, []);

    return (
        <>
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            ></MessageToast>
            <EditMode.New isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS} />
            {templateContext.loading && <SkeletonPage />}
            {templateContext.page?.parts.map((part) => {
                return (
                    <>
                        {TemplatePart(part)}
                    </>
                )
            })}
        </>
    );
}