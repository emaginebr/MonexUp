import { useContext, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "../../Components/ui/dialog";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { InputGroup, InputGroupText } from "../../Components/ui/input-group";
import { Alert } from "../../Components/ui/alert";
import { Button } from "../../Components/ui/button";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import {
    faUser,
    faEnvelope,
    faIdCard,
    faPhone,
    faLock,
} from "@fortawesome/free-solid-svg-icons";
import UserContext from "../../Contexts/User/UserContext";
import AuthContext from "../../Contexts/Auth/AuthContext";
import { isValidCpf } from "../../Infra/Validators/CpfValidator";
import {
    loginErrorKey,
    registerErrorKey,
    validatePhone,
} from "../../Infra/Validators/AccountValidators";

export interface SimpleLoginResult {
    name: string;
    email: string;
    documentId: string;
    phone?: string;
}

interface SimpleLoginFormProps {
    show: boolean;
    onClose: () => void;
    onSuccess: (user: SimpleLoginResult) => void;
    onError: (msg: string) => void;
    prefill?: { name?: string; email?: string };
    skipRegister?: boolean;
}

const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const randomPassword = () => {
    const arr = new Uint8Array(12);
    if (typeof window !== "undefined" && window.crypto) {
        window.crypto.getRandomValues(arr);
    } else {
        for (let i = 0; i < arr.length; i++) arr[i] = Math.floor(Math.random() * 256);
    }
    return Array.from(arr).map((b) => b.toString(36)).join("") + "Aa1!";
};

export default function SimpleLoginForm({
    show,
    onClose,
    onSuccess,
    onError,
    prefill,
    skipRegister,
}: SimpleLoginFormProps) {
    const { t } = useTranslation();
    const userContext = useContext(UserContext);
    const authContext = useContext(AuthContext);

    const session = authContext?.sessionInfo;
    const isLoggedIn = Boolean(session);

    const [name, setName] = useState<string>(session?.name || prefill?.name || "");
    const [email, setEmail] = useState<string>(session?.email || prefill?.email || "");
    const [phone, setPhone] = useState<string>("");
    const [cpf, setCpf] = useState<string>("");
    const [submitting, setSubmitting] = useState<boolean>(false);
    const [error, setError] = useState<string>("");

    // Login sub-view state (email/password) overlayed inside same modal.
    const [showLogin, setShowLogin] = useState<boolean>(false);
    const [loginEmail, setLoginEmail] = useState<string>("");
    const [loginPassword, setLoginPassword] = useState<string>("");
    const [loginSubmitting, setLoginSubmitting] = useState<boolean>(false);
    const [loginError, setLoginError] = useState<string>("");

    // Sync buyer fields with the current session whenever it changes (e.g.
    // user logs in via the embedded login subview).
    useEffect(() => {
        if (session) {
            setName(session.name || "");
            setEmail(session.email || "");
        }
    }, [session]);

    const reset = () => {
        setName(session?.name || prefill?.name || "");
        setEmail(session?.email || prefill?.email || "");
        setPhone("");
        setCpf("");
        setError("");
        setShowLogin(false);
        setLoginEmail("");
        setLoginPassword("");
        setLoginError("");
    };

    const handleClose = () => {
        if (submitting || loginSubmitting) return;
        reset();
        onClose();
    };

    const handleSubmit = async () => {
        setError("");
        if (!name.trim()) {
            setError(t("name_required"));
            return;
        }
        if (!emailRegex.test(email)) {
            setError(t("email_invalid"));
            return;
        }
        const cpfDigits = cpf.replace(/\D/g, "");
        if (!isValidCpf(cpfDigits)) {
            setError(t("cpf_invalid"));
            return;
        }
        const phoneDigits = phone.replace(/\D/g, "");

        const result: SimpleLoginResult = {
            name: name.trim(),
            email: email.trim(),
            documentId: cpfDigits,
            phone: phoneDigits,
        };

        if (skipRegister || isLoggedIn) {
            reset();
            onSuccess(result);
            return;
        }

        // `/Auth/register` requires a phone (10–11 digits).
        const phoneError = validatePhone(phoneDigits);
        if (phoneError) {
            setError(t(phoneError));
            return;
        }

        setSubmitting(true);
        // `/Auth/register` returns the session, so the buyer is logged in
        // right away (no separate login call).
        const insertRet = await userContext.insert({
            name: result.name,
            email: result.email,
            phone: phoneDigits,
            idDocument: cpfDigits,
            password: randomPassword(),
        });
        setSubmitting(false);
        if (!insertRet.sucesso) {
            const msg = t(registerErrorKey(insertRet.httpStatus), {
                defaultValue: insertRet.mensagemErro || t("storefront_action_error"),
            });
            setError(msg);
            onError(msg);
            return;
        }

        reset();
        onSuccess(result);
    };

    const handleLoginSubmit = async () => {
        setLoginError("");
        if (!emailRegex.test(loginEmail)) {
            setLoginError(t("email_invalid"));
            return;
        }
        if (!loginPassword) {
            setLoginError(t("password_required") || "Informe a senha");
            return;
        }
        setLoginSubmitting(true);
        const ret = await authContext.loginWithEmail(loginEmail.trim(), loginPassword);
        setLoginSubmitting(false);
        if (!ret.sucesso) {
            setLoginError(t(loginErrorKey(ret.httpStatus), {
                defaultValue: ret.mensagemErro || t("storefront_action_error"),
            }));
            return;
        }
        // Session effect (useEffect above) syncs name/email. Close subview.
        setShowLogin(false);
        setLoginEmail("");
        setLoginPassword("");
    };

    return (
        <Dialog open={show} onOpenChange={(open) => { if (!open) handleClose(); }}>
            <DialogContent
                size="md"
                aria-describedby={undefined}
                showClose={!submitting && !loginSubmitting}
                onInteractOutside={(e) => e.preventDefault()}
            >
                <DialogHeader>
                    <DialogTitle>
                        {showLogin
                            ? t("sign_in") || "Entrar"
                            : t("simple_login_title")}
                    </DialogTitle>
                </DialogHeader>
                {/* --- LOGIN SUBVIEW (email + password) ------------------- */}
                {showLogin ? (
                    <form
                        onSubmit={(e) => {
                            e.preventDefault();
                            handleLoginSubmit();
                        }}
                    >
                        <p className="mb-4 text-sm text-muted-foreground">
                            {t("login_instruction") || "Faça login com seu email e senha."}
                        </p>
                        <div className="mb-2">
                            <Label htmlFor="sl-login-email">{t("field_email")}</Label>
                            <InputGroup>
                                <InputGroupText>
                                    <FontAwesomeIcon icon={faEnvelope} fixedWidth />
                                </InputGroupText>
                                <Input
                                    id="sl-login-email"
                                    type="email"
                                    value={loginEmail}
                                    onChange={(e) => setLoginEmail(e.target.value)}
                                    disabled={loginSubmitting}
                                    autoFocus
                                />
                            </InputGroup>
                        </div>
                        <div className="mb-2">
                            <Label htmlFor="sl-login-password">{t("login_password_label") || "Senha"}</Label>
                            <InputGroup>
                                <InputGroupText>
                                    <FontAwesomeIcon icon={faLock} fixedWidth />
                                </InputGroupText>
                                <Input
                                    id="sl-login-password"
                                    type="password"
                                    value={loginPassword}
                                    onChange={(e) => setLoginPassword(e.target.value)}
                                    disabled={loginSubmitting}
                                />
                            </InputGroup>
                        </div>
                        {loginError && (
                            <Alert variant="danger" className="mb-2 py-2 text-sm">{loginError}</Alert>
                        )}
                        <div className="grid gap-2">
                            <Button type="submit" variant="primary" disabled={loginSubmitting}>
                                {loginSubmitting ? t("loading") : t("sign_in") || "Entrar"}
                            </Button>
                            <Button
                                type="button"
                                variant="link"
                                size="sm"
                                onClick={() => setShowLogin(false)}
                                disabled={loginSubmitting}
                            >
                                {t("back_button") || "Voltar"}
                            </Button>
                        </div>
                    </form>
                ) : (
                    <>
                        <p className="mb-4 text-sm text-muted-foreground">
                            {isLoggedIn
                                ? t("simple_login_logged_subtitle") ||
                                  "Confirme seus dados para continuar."
                                : t("simple_login_subtitle")}
                        </p>
                        <form
                            onSubmit={(e) => {
                                e.preventDefault();
                                handleSubmit();
                            }}
                        >
                            <div className="mb-2">
                                <Label htmlFor="sl-name">{t("field_name")}</Label>
                                <InputGroup>
                                    <InputGroupText>
                                        <FontAwesomeIcon icon={faUser} fixedWidth />
                                    </InputGroupText>
                                    <Input
                                    id="sl-name"
                                        type="text"
                                        value={name}
                                        onChange={(e) => setName(e.target.value)}
                                        disabled={submitting || isLoggedIn}
                                        autoFocus={!isLoggedIn}
                                    />
                                </InputGroup>
                            </div>
                            <div className="mb-2">
                                <Label htmlFor="sl-email">{t("field_email")}</Label>
                                <InputGroup>
                                    <InputGroupText>
                                        <FontAwesomeIcon icon={faEnvelope} fixedWidth />
                                    </InputGroupText>
                                    <Input
                                    id="sl-email"
                                        type="email"
                                        value={email}
                                        onChange={(e) => setEmail(e.target.value)}
                                        disabled={submitting || isLoggedIn}
                                    />
                                </InputGroup>
                            </div>
                            <div className="mb-2">
                                <Label htmlFor="sl-phone">{t("field_phone") || "Telefone"}</Label>
                                <InputGroup>
                                    <InputGroupText>
                                        <FontAwesomeIcon icon={faPhone} fixedWidth />
                                    </InputGroupText>
                                    <Input
                                    id="sl-phone"
                                        type="tel"
                                        inputMode="numeric"
                                        value={phone}
                                        onChange={(e) =>
                                            setPhone(e.target.value.replace(/\D/g, ""))
                                        }
                                        disabled={submitting}
                                    />
                                </InputGroup>
                            </div>
                            <div className="mb-2">
                                <Label htmlFor="sl-cpf">{t("field_cpf")}</Label>
                                <InputGroup>
                                    <InputGroupText>
                                        <FontAwesomeIcon icon={faIdCard} fixedWidth />
                                    </InputGroupText>
                                    <Input
                                    id="sl-cpf"
                                        type="text"
                                        inputMode="numeric"
                                        maxLength={14}
                                        value={cpf}
                                        onChange={(e) =>
                                            setCpf(e.target.value.replace(/\D/g, ""))
                                        }
                                        disabled={submitting}
                                        autoFocus={isLoggedIn}
                                    />
                                </InputGroup>
                            </div>
                            {error && (
                                <Alert variant="danger" className="mb-2 py-2 text-sm">{error}</Alert>
                            )}
                            <div className="grid">
                                <Button type="submit" variant="primary" disabled={submitting}>
                                    {submitting ? t("loading") : t("continue_to_payment")}
                                </Button>
                            </div>
                            {!isLoggedIn && (
                                <p className="mb-0 mt-4 text-center text-sm">
                                    {t("simple_login_have_account") ||
                                        "Já tem uma conta?"}{" "}
                                    <Button
                                        type="button"
                                        variant="link"
                                        size="sm"
                                        className="h-auto p-0 align-baseline"
                                        onClick={() => {
                                            setLoginEmail(email);
                                            setShowLogin(true);
                                            setLoginError("");
                                        }}
                                        disabled={submitting}
                                    >
                                        {t("sign_in") || "Entrar"}
                                    </Button>
                                </p>
                            )}
                        </form>
                    </>
                )}
            </DialogContent>
        </Dialog>
    );
}
