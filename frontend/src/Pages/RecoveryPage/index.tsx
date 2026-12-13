import { useState } from "react";
import Col from "react-bootstrap/esm/Col";
import Container from "react-bootstrap/esm/Container";
import Row from "react-bootstrap/esm/Row";
import Card from 'react-bootstrap/Card';
import { useNavigate } from "react-router-dom";
import { ForgotPasswordForm } from 'nauth-react';
import MessageToast from "../../Components/MessageToast";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";
import { useTranslation } from "react-i18next";

export default function RecoveryPage() {

    const { t } = useTranslation();
    const navigate = useNavigate();

    const [dialog, setDialog] = useState<MessageToastEnum>(MessageToastEnum.Error);
    const [showMessage, setShowMessage] = useState<boolean>(false);
    const [messageText, setMessageText] = useState<string>("");

    const handleSuccess = () => {
        setDialog(MessageToastEnum.Success);
        setMessageText(t('recovery_email_sent') || "Recovery email sent. Check your inbox.");
        setShowMessage(true);
    };

    const handleError = (error: Error) => {
        setDialog(MessageToastEnum.Error);
        setMessageText(error.message);
        setShowMessage(true);
    };

    return (
        <>
            <MessageToast
                dialog={dialog}
                showMessage={showMessage}
                messageText={messageText}
                onClose={() => setShowMessage(false)}
            />
            <Container className="mt-4">
                <Row>
                    <Col md="6" className="offset-md-3">
                        <Card>
                            <Card.Header>
                                <h3 className="text-center">
                                    {t('recovery_page_title') || 'Recovery Password'}
                                </h3>
                            </Card.Header>
                            <Card.Body>
                                <ForgotPasswordForm
                                    onSuccess={handleSuccess}
                                    onError={handleError}
                                />

                                <div className="text-center mt-3">
                                    <a href="#" onClick={(e) => {
                                        e.preventDefault();
                                        navigate("/account/login");
                                    }}
                                    style={{ color: 'var(--mnx-orange)' }}>
                                        {t('back_to_login') || 'Back to Login'}
                                    </a>
                                </div>
                            </Card.Body>
                        </Card>
                    </Col>
                </Row>
            </Container>
        </>
    );
}
