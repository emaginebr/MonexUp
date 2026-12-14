import { useContext, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import AuthContext from "../../Contexts/Auth/AuthContext";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import MessageToast from "../../Components/MessageToast";
import { TeamPart, Hero01Part, EditMode, TemplateContext, strToPartEnum, WebsitePartEnum, Hero02Part } from "../../packages/template";
import TemplatePartInfo from "../../packages/template/DTO/TemplatePartInfo";
import SkeletonPage from "../../Components/SkeletonPage";

export default function NetworkPage() {

    let { networkSlug } = useParams();

    const authContext = useContext(AuthContext);
    const networkContext = useContext(NetworkContext);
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
        WebsitePartEnum.HERO01, WebsitePartEnum.HERO02, WebsitePartEnum.TEAM_3_COLS
    ];

    const TemplatePart = (part: TemplatePartInfo) => {
        switch (strToPartEnum(part.partKey)) {
            case WebsitePartEnum.HERO01:
                return (
                    <>
                        <EditMode part={part} isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS}>
                            <Hero01Part
                                loading={templateContext.loading}
                                isEditing={templateContext.editMode}
                                variables={templateContext.page?.variables}
                            />
                        </EditMode>
                        <hr />
                    </>
                );
            case WebsitePartEnum.HERO02:
                return (
                    <>
                        <EditMode part={part} isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS}>
                            <Hero02Part
                                loading={networkContext.loading}
                                isEditing={templateContext.editMode}
                                variables={templateContext.page?.variables}
                            />
                        </EditMode>
                        <hr />
                    </>
                );
            case WebsitePartEnum.TEAM_3_COLS:
                return (
                    <>
                        <EditMode part={part} isEditing={templateContext.editMode} acceptableParts={ACCEPTABLE_PARTS}>
                            <TeamPart
                                loading={networkContext.loadingTeam}
                                teams={networkContext.teams}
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
        /*
        networkContext.getBySlug(networkSlug).then((ret) => {
            if (!ret.sucesso) {
                throwError(ret.mensagemErro);
            }
        });
        */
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
        templateContext.getNetworkPage(networkSlug, "network-home").then((ret) => {
            if (!ret.sucesso) {
                throwError(ret.mensagemErro);
                return;
            }
        });
        networkContext.listByNetwork(networkSlug).then((ret) => {
            if (!ret.sucesso) {
                throwError(ret.mensagemErro);
                return;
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