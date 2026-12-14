import { useContext, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import AuthContext from "../../Contexts/Auth/AuthContext";
import { Card, CardContent } from "../../Components/ui/card";
import { Button } from "../../Components/ui/button";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faBitcoinSign, faBoltLightning, faCheck, faClose, faEnvelope, faLock, faMailBulk, faSave, faSign, faSignIn, faSignInAlt, faTrash, faUser } from '@fortawesome/free-solid-svg-icons';
import { Link, useNavigate, useParams } from "react-router-dom";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import Skeleton from "react-loading-skeleton";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import { UserNetworkStatusEnum } from "../../DTO/Enum/UserNetworkStatusEnum";
import MessageToast from "../../Components/MessageToast";

export default function CheckoutPage() {

    const { t } = useTranslation();

    let navigate = useNavigate();

    const authContext = useContext(AuthContext);
    const networkContext = useContext(NetworkContext);

    let { networkSlug } = useParams();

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

    useEffect(() => {
        //authContext.loadUserSession();
        networkContext.getBySlug(networkSlug).then((ret) => {
            if (ret.sucesso) {
                if (authContext.sessionInfo) {
                    networkContext.getUserNetwork(ret.network.networkId).then((retUserNetwork) => {
                        if (!retUserNetwork.sucesso) {
                            throwError(retUserNetwork.mensagemErro);
                        }
                    });
                }
            }
            else {
                throwError(ret.mensagemErro);
            }
        });
    }, []);

    const MessageActive = () => {
        return (
            <>
                <Card>
                    <CardContent className="p-4 text-center">
                        <h3 className="mb-2 text-center text-2xl font-semibold">{t("requestAccessPage.youAreApproved")}</h3>
                        {networkContext.loading ?
                            <p className="mb-4"><Skeleton /></p>
                            :
                            <p className="mb-4">{t("requestAccessPage.welcomeTo_part1")}<strong>{networkContext.network?.name}</strong>{t("requestAccessPage.welcomeTo_part2")}</p>
                        }
                        <p className="mb-4">
                            {t("requestAccessPage.requestApprovedInfo")}
                        </p>
                        <p className="mb-4">
                            {t("requestAccessPage.youCanNow")}
                        </p>
                        <p className="mb-4">
                            {t("requestAccessPage.everythingReady")}
                        </p>
                        <div className="lc-block grid gap-4 md:block">
                            <Button type="button" variant="primary" size="lg" className="md:mr-2" onClick={(e) => {
                                e.preventDefault();
                                navigate("/admin/dashboard");
                            }}><FontAwesomeIcon icon={faBoltLightning} fixedWidth /> {t("requestAccessPage.goToDashboard")}</Button>
                        </div>
                    </CardContent>
                </Card>
            </>
        );
    };

    const MessageInactive = () => {
        return (
            <>
                <Card>
                    <CardContent className="p-4 text-center">
                        <h3 className="mb-2 text-center text-2xl font-semibold">{t("requestAccessPage.accessDenied")}</h3>
                        {networkContext.loading ?
                            <p className="mb-4"><Skeleton /></p>
                            :
                            <p className="mb-4">
                                {t("requestAccessPage.accessDeniedMessage_part1")}<strong>{networkContext.network?.name}</strong>
                                {t("requestAccessPage.accessDeniedMessage_part2")}<strong>{t("requestAccessPage.notApproved")}</strong>.
                            </p>
                        }
                        <p className="mb-4">
                            {t("requestAccessPage.accessDeniedReason")}
                        </p>
                    </CardContent>
                </Card>
            </>
        );
    };

    const MessageWaitForApproval = () => {
        return (
            <>
                <Card>
                    <CardContent className="p-4">
                        <h3 className="mb-2 text-center text-2xl font-semibold">{t("requestAccessPage.requestSentSuccessfully")}</h3>
                        <p className="mb-4">{t("requestAccessPage.requestSentSuccessInfo_part1")}<strong>{networkContext.network?.name}</strong>{t("requestAccessPage.requestSentSuccessInfo_part2")}</p>
                        <p className="mb-4">
                            {t("requestAccessPage.waitForApprovalInfo")}
                        </p>
                        <p className="mb-4">
                            <strong>{t("requestAccessPage.importantTag")}</strong>{t("requestAccessPage.pendingRequestInfo")}
                        </p>
                    </CardContent>
                </Card>
            </>
        );
    };

    const MessageBlocked = () => {
        return (
            <>
                <Card>
                    <CardContent className="p-4 text-center">
                        <h3 className="mb-2 text-center text-2xl font-semibold">{t("requestAccessPage.accessBlocked")}</h3>
                        {networkContext.loading ?
                            <p className="mb-4"><Skeleton /></p>
                            :
                            <p className="mb-4">
                                {t("requestAccessPage.accessBlockedMessage_part1")}<strong>{networkContext.network?.name}</strong>{t("requestAccessPage.accessBlockedMessage_part2")}<strong>{t("requestAccessPage.blockedWord")}</strong>.
                            </p>
                        }
                        <p className="mb-4">
                            {t("requestAccessPage.accessBlockedReason")}
                        </p>
                        <p className="mb-4">
                            {t("requestAccessPage.accessBlockedConsequences")}
                        </p>
                        <p className="mb-4">
                            {t("requestAccessPage.contactManagerForBlocked")}
                        </p>
                    </CardContent>
                </Card>
            </>
        );
    };


    const MessageWithUserNetwork = (status: UserNetworkStatusEnum) => {
        switch (status) {
            case UserNetworkStatusEnum.Active:
                return MessageActive();
                break;
            case UserNetworkStatusEnum.Inactive:
                return MessageInactive();
                break;
            case UserNetworkStatusEnum.Blocked:
                return MessageBlocked();
                break;
            case UserNetworkStatusEnum.WaitForApproval:
                return MessageWaitForApproval();
                break;
        }
    };

    return (
        <>
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            ></MessageToast>
            <div className="mx-auto w-full max-w-7xl px-4 py-6">
                <div className="flex flex-wrap">
                    <div className="w-full md:ml-[25%] md:w-1/2">
                        {networkContext.userNetwork ?
                            <>
                                {MessageWithUserNetwork(networkContext.userNetwork?.status)}
                            </>
                            :
                            <>
                                <h3 className="mb-2 text-center text-2xl font-semibold">{networkContext.loading ? <Skeleton></Skeleton> : t("requestAccessPage.joinNetworkQuestion", { networkName: networkContext.network?.name })}</h3>
                                <Card>
                                    <CardContent className="p-4">
                                        {networkContext.loading ?
                                            <>
                                                <p className="mb-4"><Skeleton count={3}></Skeleton></p>
                                                <p className="mb-4"><Skeleton count={1}></Skeleton></p>
                                                <p className="mb-4"><Skeleton count={1}></Skeleton></p>
                                            </>
                                            :
                                            <>
                                                <p className="mb-4">
                                                    {t("requestAccessPage.byJoiningInfo")}
                                                </p>
                                                <p className="mb-4"><strong>{t("requestAccessPage.noteTag")}</strong>{t("requestAccessPage.approvalInfo")}</p>
                                                <p className="mb-4">{t("requestAccessPage.confirmRequestAccess")}</p>
                                            </>
                                        }

                                        <div className="grid gap-2 md:flex md:justify-end">
                                            <Button type="button" variant="primary" size="lg" onClick={async (e) => {
                                                e.preventDefault();
                                                let ret = await networkContext.requestAccess(networkContext.network?.networkId);
                                                if (ret.sucesso) {
                                                    showSuccessMessage(ret.mensagemSucesso);
                                                }
                                                else {
                                                    throwError(ret.mensagemErro);
                                                }

                                            }} disabled={networkContext.loadingRequestAccess}>{networkContext.loadingRequestAccess ?
                                                t("loading")
                                                :
                                                <>
                                                    <FontAwesomeIcon icon={faCheck} fixedWidth /> {t("requestAccessPage.yesIWantToJoin")}
                                                </>
                                                }</Button>
                                            <Button type="button" variant="outline-secondary" size="lg" onClick={(e) => {
                                                e.preventDefault();
                                                navigate("/" + networkContext.network?.slug);
                                            }}><FontAwesomeIcon icon={faClose} fixedWidth /> {t("requestAccessPage.noGoBack")} </Button>
                                        </div>
                                    </CardContent>
                                </Card>
                            </>
                        }
                    </div>
                </div>
            </div>
        </>
    );
}