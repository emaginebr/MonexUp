import Form from 'react-bootstrap/Form';
import Button from "react-bootstrap/esm/Button";
import Card from 'react-bootstrap/Card';
import InputGroup from 'react-bootstrap/InputGroup';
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
                <Card.Header>
                    <h3 className="text-center">{t('user_form_registration_title')}</h3>
                </Card.Header>
                <Card.Body>
                    <Form>
                        <Form.Group className="mb-1">
                            <Form.Label sm="2">{t('form_label_name')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faUser} fixedWidth /></InputGroup.Text>
                                <Form.Control type="text"
                                    placeholder={t('form_placeholder_your_name')}
                                    value={userContext.user?.name}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            name: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </Form.Group>
                        <Form.Group className="mb-1">
                            <Form.Label sm="2">{t('form_label_email')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faEnvelope} fixedWidth /></InputGroup.Text>
                                <Form.Control type="text"
                                    placeholder={t('form_placeholder_your_email')}
                                    value={userContext.user?.email}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            email: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </Form.Group>
                        <Form.Group className="mb-1">
                            <Form.Label sm="2">{t('auth.fields.phone')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faPhone} fixedWidth /></InputGroup.Text>
                                <Form.Control type="tel"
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
                        </Form.Group>
                        <Form.Group className="mb-1">
                            <Form.Label sm="2">{t('auth.fields.id_document')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faIdCard} fixedWidth /></InputGroup.Text>
                                <Form.Control type="text"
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
                        </Form.Group>
                        <Form.Group className="mb-1">
                            <Form.Label sm="2">{t('form_label_password')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faLock} fixedWidth /></InputGroup.Text>
                                <Form.Control type="password"
                                    placeholder={t('form_placeholder_your_password')}
                                    value={userContext.user?.password}
                                    onChange={(e) => {
                                        userContext.setUser({
                                            ...userContext.user,
                                            password: e.target.value
                                        });
                                    }} />
                            </InputGroup>
                        </Form.Group>
                        <Form.Group className="mb-3">
                            <Form.Label sm="2">{t('form_label_confirm_password')}:</Form.Label>
                            <InputGroup>
                                <InputGroup.Text><FontAwesomeIcon icon={faLock} fixedWidth /></InputGroup.Text>
                                <Form.Control type="password"
                                    placeholder={t('form_placeholder_confirm_your_password')}
                                    value={confirmPassword}
                                    onChange={(e) => {
                                        setConfirmPassword(e.target.value);
                                    }} />
                            </InputGroup>
                        </Form.Group>
                        <div className="d-grid gap-2 d-md-flex justify-content-md-end">
                            <Button variant="outline-secondary" onClick={() => {
                                navigate({
                                    pathname: "/account/login",
                                    search: createSearchParams({
                                        returnUrl: param.url
                                    }).toString()
                                });
                            }}><FontAwesomeIcon icon={faRightFromBracket} fixedWidth /> {t('sign_in_button')}</Button>
                            <Button variant="primary" onClick={async (e) => {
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
                    </Form>
                </Card.Body>
            </Card>
        </>
    );
}