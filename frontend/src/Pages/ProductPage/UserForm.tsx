import { Button } from "../../Components/ui/button";
import { Card, CardContent, CardHeader } from "../../Components/ui/card";
import { Input } from "../../Components/ui/input";
import { Label } from "../../Components/ui/label";
import { InputGroup, InputGroupText } from "../../Components/ui/input-group";
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faArrowRight, faEnvelope, faIdCard, faLock, faPhone, faRightFromBracket, faUser } from "@fortawesome/free-solid-svg-icons";
import { useContext, useState } from "react";
import { useTranslation } from "react-i18next";
import { createSearchParams, useNavigate } from "react-router-dom";
import UserContext from "../../Contexts/User/UserContext";
import {
    onlyDigits,
    registerErrorKey,
    validateEmail,
    validateIdDocument,
    validateName,
    validatePassword,
    validatePhone,
} from "../../Infra/Validators/AccountValidators";

interface IUserParam {
    url: string;
    onThrowError: (msgErro: string) => void;
    onSuccess: (msgSuccess: string) => void;
};

export default function UserForm(param: IUserParam) {

    const { t } = useTranslation();

    const [confirmPassword, setConfirmPassword] = useState<string>("");

    const userContext = useContext(UserContext);

    let navigate = useNavigate();

    return (
        <>

            <Card>
                <CardHeader>
                    <h3 className="text-center text-xl font-semibold">{t('user_form_registration_title')}</h3>
                </CardHeader>
                <CardContent>
                    <form>
                        <div className="mb-1">
                            <Label htmlFor="uf-name">{t('form_label_name')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faUser} fixedWidth /></InputGroupText>
                                <Input id="uf-name" type="text"
                                    placeholder={t('form_placeholder_your_name')}
                                    value={userContext.user?.name}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            name: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="mb-1">
                            <Label htmlFor="uf-email">{t('form_label_email')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faEnvelope} fixedWidth /></InputGroupText>
                                <Input id="uf-email" type="text"
                                    placeholder={t('form_placeholder_your_email')}
                                    value={userContext.user?.email}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            email: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="mb-1">
                            <Label htmlFor="uf-phone">{t('auth.fields.phone')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faPhone} fixedWidth /></InputGroupText>
                                <Input id="uf-phone" type="tel"
                                    inputMode="numeric"
                                    placeholder={t('auth.fields.phone_placeholder')}
                                    value={userContext.user?.phone ?? ""}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            phone: onlyDigits(e.target.value)
                                        });
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="mb-1">
                            <Label htmlFor="uf-doc">{t('auth.fields.id_document')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faIdCard} fixedWidth /></InputGroupText>
                                <Input id="uf-doc" type="text"
                                    inputMode="numeric"
                                    placeholder={t('auth.fields.id_document_placeholder')}
                                    value={userContext.user?.idDocument ?? ""}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            idDocument: onlyDigits(e.target.value)
                                        });
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="mb-1">
                            <Label htmlFor="uf-pass">{t('form_label_password')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faLock} fixedWidth /></InputGroupText>
                                <Input id="uf-pass" type="password"
                                    placeholder={t('form_placeholder_your_password')}
                                    value={userContext.user?.password}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            password: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="mb-4">
                            <Label htmlFor="uf-confirm">{t('form_label_confirm_password')}:</Label>
                            <InputGroup>
                                <InputGroupText><FontAwesomeIcon icon={faLock} fixedWidth /></InputGroupText>
                                <Input id="uf-confirm" type="password"
                                    placeholder={t('form_placeholder_confirm_your_password')}
                                    value={confirmPassword}
                                    onChange={(e) => {
                                        setConfirmPassword(e.target.value);
                                    }} />
                            </InputGroup>
                        </div>
                        <div className="grid gap-2 md:flex md:justify-end">
                            <Button type="button" variant="outline-secondary" onClick={() => {
                                navigate({
                                    pathname: "/account/login",
                                    search: createSearchParams({
                                        returnUrl: param.url
                                    }).toString()
                                });
                            }}><FontAwesomeIcon icon={faRightFromBracket} fixedWidth /> {t('sign_in_button')}</Button>
                            <Button type="button" variant="primary" onClick={async (e) => {
                                const u = userContext.user;
                                const validationKey =
                                    validateName(u?.name) ||
                                    validateEmail(u?.email) ||
                                    validatePhone(u?.phone) ||
                                    validateIdDocument(u?.idDocument) ||
                                    validatePassword(u?.password);
                                if (validationKey) {
                                    param.onThrowError(t(validationKey));
                                    return;
                                }
                                if (u.password !== confirmPassword) {
                                    param.onThrowError(t('error_password_confirmation_different'));
                                    return;
                                }
                                // `/Auth/register` returns the session — the buyer is logged in.
                                const ret = await userContext.insert({
                                    name: u.name.trim(),
                                    email: u.email.trim(),
                                    phone: onlyDigits(u.phone),
                                    idDocument: onlyDigits(u.idDocument),
                                    password: u.password,
                                });
                                if (ret.sucesso) {
                                    param.onSuccess(t('auth.account_created'));
                                }
                                else {
                                    param.onThrowError(t(registerErrorKey(ret.httpStatus), { defaultValue: ret.mensagemErro }));
                                }
                            }}
                                disabled={userContext.loadingUpdate}
                            > {userContext.loadingUpdate ? t('loading') : t('next_button')}
                                <FontAwesomeIcon icon={faArrowRight} fixedWidth />
                            </Button>
                        </div>
                    </form>
                </CardContent>
            </Card>
        </>
    );
}