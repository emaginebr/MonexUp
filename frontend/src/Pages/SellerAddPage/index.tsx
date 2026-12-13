import { useContext, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";
import {
    User,
    IdCard,
    Mail,
    Phone,
    Lock,
    Save,
    ArrowLeft,
    Zap,
} from "lucide-react";
import AuthContext from "../../Contexts/Auth/AuthContext";
import UserContext from "../../Contexts/User/UserContext";
import InviteContext from "../../Contexts/Invite/InviteContext";
import MessageToast from "../../Components/MessageToast";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import UserEditInfo from "../../DTO/Domain/UserEditInfo";
import {
    onlyDigits,
    registerErrorKey,
    updateErrorKey,
    validateEmail,
    validateIdDocument,
    validateName,
    validatePassword,
    validatePhone,
} from "../../Infra/Validators/AccountValidators";

/**
 * SellerAddPage — public seller signup, redesigned to match the Home
 * editorial-brutalist visual language (dark hero + light form surface,
 * Tailwind utilities, lucide icons). Business logic, validation and
 * i18n keys are unchanged from the legacy Bootstrap version.
 */
export default function SellerAddPage() {
    const { t } = useTranslation();

    const authContext = useContext(AuthContext);
    const userContext = useContext(UserContext);
    const inviteContext = useContext(InviteContext);

    const [insertMode, setInsertMode] = useState<boolean>(false);
    const [user, setUser] = useState<UserEditInfo>(null);

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    let { networkSlug } = useParams();
    let navigate = useNavigate();
    const [searchParams] = useSearchParams();
    // Referrer invite token (no-account flow). When present, the new account
    // is joined to the network via the MonexUp `/Network/invite/join` endpoint
    // right after signup + auto-login. Absent → the legacy behavior is intact.
    const inviteToken = searchParams.get("invite");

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
        let userEdit: UserEditInfo;
        if (authContext.sessionInfo) {
            if (authContext.sessionInfo?.userId > 0) {
                userContext.getMe().then((ret) => {
                    if (ret.sucesso) {
                        setUser({
                            ...userEdit,
                            userId: ret.user.userId,
                            name: ret.user.name,
                            slug: ret.user.slug,
                            email: ret.user.email,
                            iddocument: ret.user.idDocument,
                            phone: ret.user.phone,
                        });
                        setInsertMode(false);
                    } else {
                        setUser(userEdit);
                        setInsertMode(true);
                    }
                });
            } else {
                setUser(userEdit);
                setInsertMode(true);
            }
        } else {
            setUser(userEdit);
            setInsertMode(true);
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    const handleSubmit = async (e: React.MouseEvent | React.FormEvent) => {
        e.preventDefault();

        const name = (user?.name || "").trim();
        const email = (user?.email || "").trim();
        const phone = onlyDigits(user?.phone || "");
        const idDocument = onlyDigits(user?.iddocument || "");

        const fieldError =
            validateName(name) ||
            (insertMode ? validateEmail(email) : null) ||
            validatePhone(phone) ||
            validateIdDocument(idDocument);
        if (fieldError) {
            throwError(t(fieldError));
            return;
        }

        if (insertMode) {
            if (!user.password) {
                throwError(t("sellerAddPage.errors.passwordEmpty"));
                return;
            }
            const passwordError = validatePassword(user.password);
            if (passwordError) {
                throwError(t(passwordError));
                return;
            }
            if (!user.confirmPassword) {
                throwError(t("sellerAddPage.errors.confirmPasswordEmpty"));
                return;
            }
            if (user.password !== user.confirmPassword) {
                throwError(t("sellerAddPage.errors.passwordsNotEqual"));
                return;
            }

            // `/Auth/register` creates the account and already returns a
            // session token — no separate login round-trip is needed.
            const ret = await userContext.insert({
                name,
                email,
                phone,
                idDocument,
                password: user.password,
            });
            if (!ret.sucesso) {
                throwError(
                    ret.httpStatus === "400" && ret.mensagemErro
                        ? ret.mensagemErro
                        : t(registerErrorKey(ret.httpStatus))
                );
                return;
            }
            // Referrer-invite (no-account) flow: join the freshly created
            // account to the network via the invite token.
            if (inviteToken) {
                const retJoin = await inviteContext.join(inviteToken);
                if (!retJoin.sucesso) {
                    throwError(retJoin.mensagemErro);
                    return;
                }
                showSuccessMessage(t("sellerAddPage.inviteJoined"));
                navigate("/admin/dashboard");
                return;
            }
            showSuccessMessage(t("auth.account_created"));
            navigate("/admin/dashboard");
        } else {
            const ret = await userContext.update({
                name,
                slug: user.slug || "",
                phone,
                idDocument,
            });
            if (ret.sucesso) {
                showSuccessMessage(t("auth.account.updated"));
                navigate("/admin/dashboard");
            } else {
                throwError(
                    ret.httpStatus === "400" && ret.mensagemErro
                        ? ret.mensagemErro
                        : t(updateErrorKey(ret.httpStatus))
                );
            }
        }
    };

    // Tailwind utility presets — kept inline so this page stays self-contained.
    const inputBase =
        "w-full h-11 md:h-10 pl-10 md:pl-9 pr-3 rounded-md bg-white border border-graphite-200 text-graphite-900 placeholder:text-graphite-400 outline-none transition-colors duration-fast focus:border-orange-500 focus:ring-2 focus:ring-orange-500/30";
    const labelBase =
        "block text-xs font-semibold uppercase tracking-wider text-graphite-500 mb-1.5";
    const iconWrap =
        "absolute left-3 top-1/2 -translate-y-1/2 text-graphite-400 pointer-events-none";

    return (
        <>
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            />

            {/* Hero strip — dark, mesh background, matches Home language ----- */}
            <section className="mnx-surface-dark relative overflow-hidden bg-mesh-hero">
                <div
                    className="hero-grid absolute inset-0 pointer-events-none"
                    aria-hidden="true"
                />
                <div className="relative max-w-container mx-auto px-shell pt-8 lg:pt-10 pb-6 lg:pb-8">
                    <div className="max-w-3xl animate-fade-up">
                        <div className="flex flex-wrap items-center gap-3">
                            <span className="inline-flex items-center gap-2 px-3 py-1.5 rounded-full text-xs font-medium tracking-wide uppercase text-orange-200 bg-orange-500/10 border border-orange-500/30">
                                <Zap size={12} aria-hidden="true" />
                                {t("sellerAddPage.eyebrow")}
                            </span>
                            <h1 className="display-headline text-mnx-neutral-50 mt-3 text-2xl sm:text-3xl lg:text-[2rem]">
                                {t("sellerAddPage.title")}
                            </h1>
                        </div>
                        <p className="mt-3 text-sm text-graphite-200 leading-relaxed max-w-2xl">
                            {t("sellerAddPage.subtitle")}
                        </p>
                    </div>
                </div>
            </section>

            {/* Form surface — light, elevated card on a soft canvas --------- */}
            <section className="mnx-surface-light bg-mnx-neutral-50 py-8 lg:py-10">
                <div className="max-w-container mx-auto px-shell">
                    <div className="max-w-4xl mx-auto">
                        <div className="rounded-2xl bg-white border border-graphite-200 shadow-lg overflow-hidden">
                            {/* Card header band */}
                            <div className="px-6 lg:px-10 py-3 bg-mnx-neutral-50">
                                <p className="text-xs text-graphite-600 leading-relaxed">
                                    {t("sellerAddPage.registrationNote")}
                                </p>
                            </div>

                            <form
                                onSubmit={handleSubmit}
                                className="px-6 lg:px-10 py-5 lg:py-6 space-y-5"
                                noValidate
                            >
                                {/* Section: Personal --------------------- */}
                                <div>
                                    <SectionHeading
                                        index="01"
                                        title={t("sellerAddPage.sectionPersonal")}
                                    />

                                    <div className="grid grid-cols-1 md:grid-cols-6 gap-4">
                                        <div className="md:col-span-6">
                                            <label className={labelBase} htmlFor="seller-name">
                                                {t("sellerAddPage.nameLabel")}
                                            </label>
                                            <div className="relative">
                                                <span className={iconWrap}>
                                                    <User size={16} aria-hidden="true" />
                                                </span>
                                                <input
                                                    id="seller-name"
                                                    type="text"
                                                    className={inputBase}
                                                    placeholder={t("sellerAddPage.namePlaceholder")}
                                                    value={user?.name ?? ""}
                                                    onChange={(e) =>
                                                        setUser({ ...user, name: e.target.value })
                                                    }
                                                />
                                            </div>
                                        </div>

                                        <div className="md:col-span-3">
                                            <label className={labelBase} htmlFor="seller-cpf">
                                                {t("sellerAddPage.cpfLabel")}
                                            </label>
                                            <div className="relative">
                                                <span className={iconWrap}>
                                                    <IdCard size={16} aria-hidden="true" />
                                                </span>
                                                <input
                                                    id="seller-cpf"
                                                    type="text"
                                                    className={inputBase}
                                                    placeholder={t("sellerAddPage.cpfPlaceholder")}
                                                    value={user?.iddocument ?? ""}
                                                    onChange={(e) =>
                                                        setUser({
                                                            ...user,
                                                            iddocument: e.target.value,
                                                        })
                                                    }
                                                />
                                            </div>
                                        </div>

                                        <div className="md:col-span-4">
                                            <label className={labelBase} htmlFor="seller-email">
                                                {t("sellerAddPage.emailLabel")}
                                            </label>
                                            <div className="relative">
                                                <span className={iconWrap}>
                                                    <Mail size={16} aria-hidden="true" />
                                                </span>
                                                <input
                                                    id="seller-email"
                                                    type="email"
                                                    className={inputBase}
                                                    placeholder={t("sellerAddPage.emailPlaceholder")}
                                                    value={user?.email ?? ""}
                                                    readOnly={!insertMode}
                                                    disabled={!insertMode}
                                                    onChange={(e) =>
                                                        setUser({ ...user, email: e.target.value })
                                                    }
                                                />
                                            </div>
                                        </div>

                                        <div className="md:col-span-2">
                                            <label className={labelBase} htmlFor="seller-phone">
                                                {t("sellerAddPage.phoneLabel")}
                                            </label>
                                            <div className="relative">
                                                <span className={iconWrap}>
                                                    <Phone size={16} aria-hidden="true" />
                                                </span>
                                                <input
                                                    id="seller-phone"
                                                    type="text"
                                                    className={inputBase}
                                                    placeholder={t("sellerAddPage.phonePlaceholder")}
                                                    value={user?.phone ?? ""}
                                                    onChange={(e) =>
                                                        setUser({ ...user, phone: e.target.value })
                                                    }
                                                />
                                            </div>
                                        </div>
                                    </div>
                                </div>

                                {/* Section: Password (insert only) -------- */}
                                {insertMode && (
                                    <div>
                                        <SectionHeading
                                            index="02"
                                            title={t("sellerAddPage.sectionPassword")}
                                        />

                                        <div className="grid grid-cols-2 gap-4">
                                            <div>
                                                <label
                                                    className={labelBase}
                                                    htmlFor="seller-password"
                                                >
                                                    {t("sellerAddPage.passwordLabel")}
                                                </label>
                                                <div className="relative">
                                                    <span className={iconWrap}>
                                                        <Lock size={16} aria-hidden="true" />
                                                    </span>
                                                    <input
                                                        id="seller-password"
                                                        type="password"
                                                        className={inputBase}
                                                        placeholder={t(
                                                            "sellerAddPage.passwordPlaceholder"
                                                        )}
                                                        value={user?.password ?? ""}
                                                        onChange={(e) =>
                                                            setUser({
                                                                ...user,
                                                                password: e.target.value,
                                                            })
                                                        }
                                                    />
                                                </div>
                                            </div>

                                            <div>
                                                <label
                                                    className={labelBase}
                                                    htmlFor="seller-confirm-password"
                                                >
                                                    {t("sellerAddPage.confirmPasswordLabel")}
                                                </label>
                                                <div className="relative">
                                                    <span className={iconWrap}>
                                                        <Lock size={16} aria-hidden="true" />
                                                    </span>
                                                    <input
                                                        id="seller-confirm-password"
                                                        type="password"
                                                        className={inputBase}
                                                        placeholder={t(
                                                            "sellerAddPage.confirmPasswordPlaceholder"
                                                        )}
                                                        value={user?.confirmPassword ?? ""}
                                                        onChange={(e) =>
                                                            setUser({
                                                                ...user,
                                                                confirmPassword: e.target.value,
                                                            })
                                                        }
                                                    />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                )}

                                {/* Actions ----------------------------------- */}
                                <div className="pt-4 border-t border-graphite-200 flex flex-col-reverse sm:flex-row justify-end gap-3">
                                    <button
                                        type="button"
                                        onClick={() =>
                                            navigate(networkSlug ? "/" + networkSlug : "/")
                                        }
                                        className="inline-flex h-11 md:h-10 items-center justify-center px-5 rounded-md text-sm font-semibold text-graphite-700 border border-graphite-300 hover:border-graphite-500 hover:bg-graphite-50 transition-colors duration-fast"
                                    >
                                        <ArrowLeft size={16} className="mr-2" aria-hidden="true" />
                                        {t("buttons.back")}
                                    </button>
                                    <button
                                        type="submit"
                                        disabled={userContext.loadingUpdate}
                                        className="cta-primary inline-flex h-11 md:h-10 items-center justify-center px-7 rounded-md text-sm font-semibold text-white bg-orange-500 hover:bg-orange-600 transition-colors duration-fast shadow-glow-md disabled:opacity-60 disabled:cursor-not-allowed disabled:hover:bg-orange-500"
                                    >
                                        <Save size={16} className="mr-2" aria-hidden="true" />
                                        {userContext.loadingUpdate
                                            ? t("loading")
                                            : t("buttons.save")}
                                    </button>
                                </div>
                            </form>
                        </div>
                    </div>
                </div>
            </section>
        </>
    );
}

/**
 * SectionHeading — small editorial label used between form blocks.
 * Replaces the legacy <hr /> dividers with a numbered section header.
 */
function SectionHeading({ index, title }: { index: string; title: string }) {
    return (
        <div className="flex items-baseline gap-3 border-b border-mnx-neutral-100 pb-2 mb-4">
            <span className="font-display text-sm font-bold tracking-wider text-orange-500">
                {index}
            </span>
            <h2 className="font-display text-base lg:text-lg font-bold text-graphite-900 tracking-tight">
                {title}
            </h2>
        </div>
    );
}
