
import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faArrowDown, faArrowUp, faEdit, faImagePortrait, faPlus, faTrash, faUpload } from "@fortawesome/free-solid-svg-icons";
import { ReactNode, useContext, useState } from 'react';
import { Button, ButtonProps } from '../../../Components/ui/button';
import { Input } from '../../../Components/ui/input';
import { Label } from '../../../Components/ui/label';
import { Select } from '../../../Components/ui/select';
import { InputGroup, InputGroupText } from '../../../Components/ui/input-group';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogFooter } from '../../../Components/ui/dialog';
import { getTemplatePartTitle, partEnumToStr, WebsitePartEnum } from './TemplateUtils';
import TemplatePartInfo from '../DTO/TemplatePartInfo';
import TemplateContext from '../Contexts/TemplateContext';

import TemplateVarInfo from '../DTO/TemplateVarInfo';

interface IEditModeProps {
    children: ReactNode;
    isEditing?: boolean;
    part: TemplatePartInfo;
    acceptableParts: WebsitePartEnum[];
    onErrorMessage?: (message: string) => void;
};

interface IEditModeNewProps {
    isEditing?: boolean;
    acceptableParts: WebsitePartEnum[];
    onErrorMessage?: (message: string) => void;
};

interface IEditModeTextProps {
    name: string;
    value: string;
    isEditing?: boolean;
    onErrorMessage?: (message: string) => void;
};

interface IEditModeBtnProps extends ButtonProps {
    href?: string;
    name: string;
    value: string;
    isEditing?: boolean;
    onErrorMessage?: (message: string) => void;
};

interface IEditModeImgProps extends React.ButtonHTMLAttributes<HTMLImageElement> {
    name: string;
    defaultSrc: string;
    isEditing?: boolean;
};

interface IEditModeModalProps {
    show: boolean,
    loading?: boolean,
    onSave: () => void;
    onClose: () => void
};

interface IEditModeModalVarProps extends IEditModeModalProps {
    vars?: TemplateVarInfo;
    setVars: (value: TemplateVarInfo) => void;
};

interface IEditModeModalPartProps extends IEditModeModalProps {
    part?: TemplatePartInfo;
    setPart: (value: TemplatePartInfo) => void;
    acceptableParts: WebsitePartEnum[];
};

const New: React.FC<IEditModeNewProps> = ({ acceptableParts, isEditing = true, onErrorMessage }) => {

    const [showModal, setShowModal] = useState<boolean>(false);

    const templateContext = useContext(TemplateContext);

    if (!isEditing) {
        return <></>;
    }
    return (
        <>
            <EditModeModal
                show={showModal}
                loading={templateContext.loadingUpdate}
                onSave={async () => {
                    let ret = await templateContext.insertPart(templateContext.part);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    let retLd = await templateContext.getPageById(templateContext.page?.templateId, templateContext.page?.pageId);
                    if (!retLd.sucesso) {
                        if (onErrorMessage) onErrorMessage(retLd.mensagemErro);
                        return;
                    }
                    setShowModal(false);
                }}
                part={templateContext.part}
                setPart={(part) => templateContext.setPart(part)}
                onClose={() => setShowModal(false)}
                acceptableParts={acceptableParts}
            />
            <section className="editmode-new text-center">
                <a href="#" onClick={(e) => {
                    e.preventDefault();
                    let part: TemplatePartInfo;
                    templateContext.setPart({
                        ...part,
                        pageId: templateContext.page?.pageId,
                        partKey: partEnumToStr(acceptableParts[0])
                    });
                    setShowModal(true);
                }}><FontAwesomeIcon icon={faPlus} fixedWidth /> Click here to create a new website part</a>
            </section>
        </>
    )
};

const Text: React.FC<IEditModeTextProps> = ({ name, value, isEditing = true, onErrorMessage }) => {

    const [showModal, setShowModal] = useState<boolean>(false);

    const templateContext = useContext(TemplateContext);

    const reloadPage = async () => {
        let ret = await templateContext.getPageById(templateContext.page?.templateId, templateContext.page?.pageId);
        if (!ret.sucesso) {
            if (onErrorMessage) onErrorMessage(ret.mensagemErro);
            return;
        }
    };

    if (!isEditing) {
        return <>{value ?? name}</>;
    }
    return (
        <>
            <EditModeTextModal
                show={showModal}
                loading={templateContext.loadingUpdate}
                vars={templateContext.variable}
                setVars={(vars) => templateContext.setVariable(vars)}
                onSave={ async () => {
                    let ret = await templateContext.saveVariable(templateContext.variable);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    await reloadPage();
                    setShowModal(false);
                }}
                onClose={() => setShowModal(false)}
            />
            <span className="editmode-text">{value ?? name}
                <a href="#" onClick={ async (e) => {
                    e.preventDefault();
                    let ret = await templateContext.getVariable(name);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    setShowModal(true);
                }}><FontAwesomeIcon icon={faEdit} fixedWidth /></a></span>
        </>
    )
};

const Btn: React.FC<IEditModeBtnProps> = ({ name, value, isEditing = true, onErrorMessage, href, ...rest }) => {

    const renderButton = () => href
        ? <Button asChild {...rest}><a href={href}>{value ?? name}</a></Button>
        : <Button {...rest}>{value ?? name}</Button>;

    const [showModal, setShowModal] = useState<boolean>(false);

    const templateContext = useContext(TemplateContext);

    const reloadPage = async () => {
        let ret = await templateContext.getPageById(templateContext.page?.templateId, templateContext.page?.pageId);
        if (!ret.sucesso) {
            if (onErrorMessage) onErrorMessage(ret.mensagemErro);
            return;
        }
    };

    if (!isEditing) {
        return renderButton();
    }
    return (
        <>
            <EditModeTextModal
                show={showModal}
                loading={templateContext.loadingUpdate}
                vars={templateContext.variable}
                setVars={(vars) => templateContext.setVariable(vars)}
                onSave={ async () => {
                    let ret = await templateContext.saveVariable(templateContext.variable);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    await reloadPage();
                    setShowModal(false);
                }}
                onClose={() => setShowModal(false)}
            />
            <div className="editmode-text">
                {renderButton()}
                <a href="#" onClick={ async (e) => {
                    e.preventDefault();
                    let ret = await templateContext.getVariable(name);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    setShowModal(true);
                }}><FontAwesomeIcon icon={faEdit} fixedWidth /></a>
            </div>
        </>
    )
};

const Img: React.FC<IEditModeImgProps> = ({ name, defaultSrc, isEditing = true, ...rest }) => {

    const [showModal, setShowModal] = useState<boolean>(false);

    if (!isEditing) {
        return (
            <img src={defaultSrc} alt="" {...rest} />
        );
    }
    return (
        <>
            <EditModeUploadModal
                show={showModal}
                onSave={() => { }}
                onClose={() => setShowModal(false)}
            />
            <div className="editmode-img">
                <Button variant='success'
                    size="icon"
                    className="editmode-upload-btn"
                    onClick={(e) => {
                        e.preventDefault();
                        setShowModal(true);
                    }}>
                    <FontAwesomeIcon icon={faUpload} fixedWidth />
                </Button>
                <img src={defaultSrc} alt="" {...rest} />
            </div>
        </>
    )
};

const EditModeModal = (param: IEditModeModalPartProps) => {

    return (
        <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
            <DialogContent size="md" aria-describedby={undefined} className="z-[10000]">
            <DialogHeader>
                <DialogTitle>Edit Web Part</DialogTitle>
            </DialogHeader>
            <div>
                <form onSubmit={(e) => e.preventDefault()}>
                    <div className="mb-4">
                        <Label htmlFor="editmode-part-select" className="mb-2 block">Website Part:</Label>
                        <InputGroup>
                            <InputGroupText>
                                <FontAwesomeIcon icon={faImagePortrait} fixedWidth />
                            </InputGroupText>
                            <Select id="editmode-part-select" className="h-14 min-w-0 flex-1"
                                value={param.part?.partKey}
                                onChange={(e) => {
                                    param.setPart({
                                        ...param.part,
                                        partKey: e.target.value
                                    });
                                }}>
                                {param.acceptableParts.map((part) => {
                                    return (
                                        <option value={partEnumToStr(part)}>
                                            {getTemplatePartTitle(part)}
                                        </option>
                                    );
                                })}
                            </Select>
                        </InputGroup>
                    </div>
                </form>
            </div>
            <DialogFooter>
                <Button variant="secondary" onClick={() => param.onClose()}>
                    Close
                </Button>
                <Button variant="primary" disabled={param.loading}
                    onClick={async (e) => {
                        e.preventDefault();
                        param.onSave();
                    }}>
                    {param.loading ? "Saving..." : "Save"}
                </Button>
            </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

const EditModeTextModal = (param: IEditModeModalVarProps) => {

    return (
        <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
            <DialogContent size="md" aria-describedby={undefined} className="z-[10000]">
            <DialogHeader>
                <DialogTitle>Change Text</DialogTitle>
            </DialogHeader>
            <div>
                <form onSubmit={(e) => e.preventDefault()}>
                    <div className="mb-4">
                        <InputGroup>
                            <InputGroupText>
                                <img src={import.meta.env.BASE_URL + "flags/gb.svg"} className="size-[21px]" alt="" />
                            </InputGroupText>
                            <Input type="text" className="min-w-0 flex-1"
                                placeholder="Ingl&#234;s"
                                value={param.vars?.english}
                                onChange={(e) => {
                                    param.setVars({
                                        ...param.vars,
                                        english: e.target.value
                                    });
                                }} />
                        </InputGroup>
                    </div>
                    <div className="mb-4">
                        <InputGroup>
                            <InputGroupText>
                                <img src={import.meta.env.BASE_URL + "flags/fr.svg"} className="size-[21px]" alt="" />
                            </InputGroupText>
                            <Input type="text" className="min-w-0 flex-1"
                                placeholder="Franc&#234;s"
                                value={param.vars?.french}
                                onChange={(e) => {
                                    param.setVars({
                                        ...param.vars,
                                        french: e.target.value
                                    });
                                }} />
                        </InputGroup>
                    </div>
                    <div className="mb-4">
                        <InputGroup>
                            <InputGroupText>
                                <img src={import.meta.env.BASE_URL + "flags/es.svg"} className="size-[21px]" alt="" />
                            </InputGroupText>
                            <Input type="text" className="min-w-0 flex-1"
                                placeholder="Espanhol"
                                value={param.vars?.spanish}
                                onChange={(e) => {
                                    param.setVars({
                                        ...param.vars,
                                        spanish: e.target.value
                                    });
                                }} />
                        </InputGroup>
                    </div>
                    <div className="mb-4">
                        <InputGroup>
                            <InputGroupText>
                                <img src={import.meta.env.BASE_URL + "flags/br.svg"} className="size-[21px]" alt="" />
                            </InputGroupText>
                            <Input type="text" className="min-w-0 flex-1"
                                placeholder="Portugu&#234;s"
                                value={param.vars?.portuguese}
                                onChange={(e) => {
                                    param.setVars({
                                        ...param.vars,
                                        portuguese: e.target.value
                                    });
                                }} />
                        </InputGroup>
                    </div>
                </form>
            </div>
            <DialogFooter>
                <Button variant="secondary" onClick={() => param.onClose()}>
                    Close
                </Button>
                <Button variant="primary" disabled={param.loading}
                    onClick={async (e) => {
                        e.preventDefault();
                        param.onSave();
                    }}>
                    {param.loading ? "Saving..." : "Save"}
                </Button>
            </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};

const EditModeUploadModal = (param: IEditModeModalProps) => {

    return (
        <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
            <DialogContent size="md" aria-describedby={undefined} className="z-[10000]">
            <DialogHeader>
                <DialogTitle>Upload Image</DialogTitle>
            </DialogHeader>
            <div>
                <form onSubmit={(e) => e.preventDefault()}>
                    <div className="mb-4">
                        <Input type="file" aria-label="Upload Image" />
                    </div>
                </form>
            </div>
            <DialogFooter>
                <Button variant="secondary" onClick={() => param.onClose()}>
                    Close
                </Button>
                <Button variant="primary"
                    onClick={async (e) => {
                        e.preventDefault();
                    }}>
                    Upload
                </Button>
            </DialogFooter>
            </DialogContent>
        </Dialog>
    );
};


const EditMode: React.FC<IEditModeProps> & {
    New: React.FC<IEditModeNewProps>,
    Text: React.FC<IEditModeTextProps>,
    Btn: React.FC<IEditModeBtnProps>,
    Img: React.FC<IEditModeImgProps>
} = ({ children = "", part = null, acceptableParts, isEditing = true, onErrorMessage }) => {

    const [showModal, setShowModal] = useState<boolean>(false);

    const templateContext = useContext(TemplateContext);

    const reloadPage = async () => {
        let ret = await templateContext.getPageById(templateContext.page?.templateId, templateContext.page?.pageId);
        if (!ret.sucesso) {
            if (onErrorMessage) onErrorMessage(ret.mensagemErro);
            return;
        }
    };

    if (!isEditing) {
        return <>{children}</>;
    }

    return (
        <>
            <EditModeModal
                show={showModal}
                loading={templateContext.loadingUpdate}
                onSave={async () => {
                    let ret = await templateContext.updatePart(templateContext.part);
                    if (!ret.sucesso) {
                        if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                        return;
                    }
                    await reloadPage();
                    setShowModal(false);
                }}
                onClose={() => setShowModal(false)}
                part={templateContext.part}
                setPart={(part) => templateContext.setPart(part)}
                acceptableParts={acceptableParts}
            />
            <section className="editmode">
                <div className="flex flex-col editmode-bar">
                    <div className="lc-block text-center mb-1">
                        <Button variant="primary" size="icon" onClick={async (e) => {
                            e.preventDefault();
                            if (part) {
                                let ret = await templateContext.movePartUp(part.partId);
                                if (!ret.sucesso) {
                                    if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                                    return;
                                }
                                await reloadPage();
                            }
                        }}>
                            <FontAwesomeIcon icon={faArrowUp} fixedWidth />
                        </Button>
                    </div>
                    <div className="lc-block text-center mb-1">
                        <Button variant="primary" size="icon" onClick={(e) => {
                            e.preventDefault();
                            templateContext.setPart(part);
                            setShowModal(true);
                        }}>
                            <FontAwesomeIcon icon={faEdit} fixedWidth />
                        </Button>
                    </div>
                    <div className="lc-block text-center mb-1">
                        <Button variant="danger" size="icon" onClick={async (e) => {
                            e.preventDefault();
                            if (part) {
                                let ret = await templateContext.deletePart(part.partId);
                                if (!ret.sucesso) {
                                    if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                                    return;
                                }
                                await reloadPage();
                            }
                        }}>
                            <FontAwesomeIcon icon={faTrash} fixedWidth />
                        </Button>
                    </div>
                    <div className="lc-block text-center mb-1">
                        <Button variant="primary" size="icon" onClick={async (e) => {
                            e.preventDefault();
                            if (part) {
                                let ret = await templateContext.movePartDown(part.partId);
                                if (!ret.sucesso) {
                                    if (onErrorMessage) onErrorMessage(ret.mensagemErro);
                                    return;
                                }
                                await reloadPage();
                            }
                        }}>
                            <FontAwesomeIcon icon={faArrowDown} fixedWidth />
                        </Button>
                    </div>
                </div>
                {children}
            </section>
        </>
    );
}

EditMode.New = New;
EditMode.Text = Text;
EditMode.Btn = Btn;
EditMode.Img = Img;

export default EditMode;