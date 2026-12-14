import { useContext, useEffect, useState } from "react";
import { Button } from "../../../Components/ui/button";
import { Input } from "../../../Components/ui/input";
import { Label } from "../../../Components/ui/label";
import { Alert } from "../../../Components/ui/alert";
import { InputGroup, InputGroupText } from "../../../Components/ui/input-group";
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from "../../../Components/ui/dialog";
import { useTranslation } from "react-i18next";
import { Copy, Check, Mail, Link2, UserCheck, UserPlus } from "lucide-react";
import InviteContext from "../../../Contexts/Invite/InviteContext";
import MessageToast from "../../../Components/MessageToast";
import { MessageToastEnum } from "../../../DTO/Enum/MessageToastEnum";
import { InviteResultInfo } from "../../../DTO/Domain/InviteInfo";

interface IInviteModalParam {
    show: boolean;
    networkId: number;
    onClose: () => void;
}

// Basic RFC-5322-ish email shape check. Account existence is NEVER probed
// from the client — the MonexUp backend decides hasAccount/alreadyMember.
const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export default function InviteModal(param: IInviteModalParam) {
    const { t } = useTranslation();
    const inviteContext = useContext(InviteContext);

    const [email, setEmail] = useState<string>("");
    const [result, setResult] = useState<InviteResultInfo>(null);
    const [inviteUrl, setInviteUrl] = useState<string>("");
    const [copied, setCopied] = useState<boolean>(false);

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

    // Reset transient state every time the modal is (re)opened.
    useEffect(() => {
        if (param.show) {
            setEmail("");
            setResult(null);
            setInviteUrl("");
            setCopied(false);
        }
    }, [param.show]);

    const handleGenerate = async (e?: React.FormEvent) => {
        if (e) e.preventDefault();
        const trimmed = email.trim();
        if (!EMAIL_REGEX.test(trimmed)) {
            throwError(t("inviteModal.invalidEmail"));
            return;
        }
        setResult(null);
        setInviteUrl("");
        setCopied(false);

        const ret = await inviteContext.invite(param.networkId, trimmed);
        if (ret.sucesso && ret.result) {
            setResult(ret.result);
            const url = inviteContext.buildInviteUrl({
                token: ret.result.token,
                hasAccount: ret.result.hasAccount,
                networkSlug: ret.result.networkSlug,
            });
            setInviteUrl(url);
            showSuccessMessage(t("inviteModal.successGenerated"));
        } else {
            throwError(ret.mensagemErro || t("inviteModal.errorGeneric"));
        }
    };

    const handleCopy = async () => {
        if (!inviteUrl) return;
        try {
            await navigator.clipboard.writeText(inviteUrl);
            setCopied(true);
            window.setTimeout(() => setCopied(false), 2000);
        } catch {
            // Clipboard API unavailable — the link stays visible for manual copy.
        }
    };

    return (
        <>
            <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
                <DialogContent size="md" aria-describedby={undefined}>
                    <DialogHeader>
                        <DialogTitle className="flex items-center gap-2">
                            <Mail size={18} aria-hidden="true" />
                            <span>{t("inviteModal.title")}</span>
                        </DialogTitle>
                    </DialogHeader>
                    <div>
                        <form onSubmit={handleGenerate}>
                            <Label
                                htmlFor="invite-email"
                                className="mb-2 block text-sm font-semibold uppercase text-muted-foreground"
                            >
                                {t("inviteModal.emailLabel")}
                            </Label>
                            <InputGroup>
                                <InputGroupText>
                                    <Mail size={16} aria-hidden="true" />
                                </InputGroupText>
                                <Input
                                    id="invite-email"
                                    type="email"
                                    placeholder={t("inviteModal.emailPlaceholder")}
                                    value={email}
                                    onChange={(e) => setEmail(e.target.value)}
                                    disabled={inviteContext.loading}
                                    className="min-w-0 flex-1"
                                />
                                <Button
                                    variant="primary"
                                    type="submit"
                                    disabled={inviteContext.loading}
                                >
                                    {inviteContext.loading
                                        ? t("inviteModal.generating")
                                        : t("inviteModal.generateButton")}
                                </Button>
                            </InputGroup>
                        </form>

                        {result && (
                            <div className="mt-6">
                                {result.alreadyMember ? (
                                    <Alert variant="info" className="flex items-start gap-2">
                                        <UserCheck size={18} aria-hidden="true" className="mt-1 shrink-0" />
                                        <span>{t("inviteModal.alreadyMember")}</span>
                                    </Alert>
                                ) : (
                                    <>
                                        <Alert
                                            variant={result.hasAccount ? "info" : "success"}
                                            className="mb-4 flex items-start gap-2"
                                        >
                                            {result.hasAccount ? (
                                                <UserCheck size={18} aria-hidden="true" className="mt-1 shrink-0" />
                                            ) : (
                                                <UserPlus size={18} aria-hidden="true" className="mt-1 shrink-0" />
                                            )}
                                            <span>
                                                {result.hasAccount
                                                    ? t("inviteModal.existingAccountHint")
                                                    : t("inviteModal.newAccountHint")}
                                            </span>
                                        </Alert>

                                        <Label
                                            htmlFor="invite-link"
                                            className="mb-2 flex items-center gap-1 text-sm font-semibold uppercase text-muted-foreground"
                                        >
                                            <Link2 size={14} aria-hidden="true" />
                                            {t("inviteModal.linkLabel")}
                                        </Label>
                                        <InputGroup>
                                            <Input
                                                id="invite-link"
                                                type="text"
                                                readOnly
                                                value={inviteUrl}
                                                onFocus={(e) => e.currentTarget.select()}
                                                className="min-w-0 flex-1 font-mono text-sm"
                                            />
                                            <Button
                                                type="button"
                                                variant={copied ? "success" : "outline-secondary"}
                                                onClick={handleCopy}
                                            >
                                                {copied ? (
                                                    <>
                                                        <Check size={16} className="mr-1" aria-hidden="true" />
                                                        {t("inviteModal.copied")}
                                                    </>
                                                ) : (
                                                    <>
                                                        <Copy size={16} className="mr-1" aria-hidden="true" />
                                                        {t("inviteModal.copyButton")}
                                                    </>
                                                )}
                                            </Button>
                                        </InputGroup>
                                    </>
                                )}
                            </div>
                        )}
                    </div>
                    <DialogFooter>
                        <Button variant="secondary" onClick={param.onClose}>
                            {t("inviteModal.close")}
                        </Button>
                    </DialogFooter>
                </DialogContent>
            </Dialog>

            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            />
        </>
    );
}
