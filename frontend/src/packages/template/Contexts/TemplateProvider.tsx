import { useState } from "react";
import ProviderResult from "../../../DTO/Contexts/ProviderResult";
import TemplatePageInfo from "../DTO/TemplatePageInfo";
import TemplatePartInfo from "../DTO/TemplatePartInfo";
import ITemplateProvider from "../DTO/ITemplateProvider";
import TemplateContext from "./TemplateContext";
import TemplateVarInfo from "../DTO/TemplateVarInfo";
import TemplateFactory from "../Business/Factory/TemplateFactory";

export default function TemplateProvider(props: any) {

    const [loading, setLoading] = useState<boolean>(false);
    const [loadingUpdate, setLoadingUpdate] = useState<boolean>(false);
    const [loadingVariable, setLoadingVariable] = useState<boolean>(false);

    const [editMode, _setEditMode] = useState<boolean>(false);

    const [page, setPage] = useState<TemplatePageInfo>(null);
    const [part, _setPart] = useState<TemplatePartInfo>(null);
    const [variable, _setVariable] = useState<TemplateVarInfo>(null);

    const templateProviderValue: ITemplateProvider = {
        loading: loading,
        loadingUpdate: loadingUpdate,
        loadingVariable: loadingVariable,

        page: page,
        part: part,
        variable: variable,

        editMode: editMode,
        setEditMode: (edit: boolean) => {
            _setEditMode(edit);
        },

        setPart: (value: TemplatePartInfo) => {
            _setPart(value);
        },
        setVariable: (value: TemplateVarInfo) => {
            _setVariable(value);
        },

        getNetworkPage: async (websiteSlug: string, pageSlug: string) => {
            let ret: Promise<ProviderResult>;
            setLoading(true);
            setPage(null);
            let brt = await TemplateFactory.TemplateBusiness.getNetworkPage(websiteSlug, pageSlug);
            if (brt.sucesso) {
                setLoading(false);
                setPage(brt.dataResult);
                return {
                    ...ret,
                    sucesso: true,
                    mensagemSucesso: "Load Page"
                };
            }
            else {
                setLoading(false);
                return {
                    ...ret,
                    sucesso: false,
                    mensagemErro: brt.mensagem
                };
            }
        },
        getPageById: async (websiteId: number, pageId: number) => {
            let ret: Promise<ProviderResult>;
            setLoading(true);
            setPage(null);
            let brt = await TemplateFactory.TemplateBusiness.getPageById(websiteId, pageId);
            if (brt.sucesso) {
                setLoading(false);
                setPage(brt.dataResult);
                return {
                    ...ret,
                    sucesso: true,
                    mensagemSucesso: "Load Page"
                };
            }
            else {
                setLoading(false);
                return {
                    ...ret,
                    sucesso: false,
                    mensagemErro: brt.mensagem
                };
            }
        },
        insertPart: async (part: TemplatePartInfo) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.insertPart(page.templateId, page.pageId, part);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                return { ...ret, sucesso: true, mensagemSucesso: "Part inserted" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        updatePart: async (part: TemplatePartInfo) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.updatePart(page.templateId, page.pageId, part);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                return { ...ret, sucesso: true, mensagemSucesso: "Part updated" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        deletePart: async (partId: number) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.deletePart(page.templateId, page.pageId, partId);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                return { ...ret, sucesso: true, mensagemSucesso: "Part deleted" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        movePartUp: async (partId: number) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.movePartUp(page.templateId, page.pageId, page.parts, partId);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                return { ...ret, sucesso: true, mensagemSucesso: "Part moved" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        movePartDown: async (partId: number) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.movePartDown(page.templateId, page.pageId, page.parts, partId);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                return { ...ret, sucesso: true, mensagemSucesso: "Part moved" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        getVariable: async (key: string) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingVariable(true);
            let brt = await TemplateFactory.TemplateBusiness.getVariable(page.templateId, page.pageId, key);
            setLoadingVariable(false);
            if (brt.sucesso) {
                _setVariable(brt.dataResult);
                return { ...ret, sucesso: true, mensagemSucesso: "Variable loaded" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        },
        saveVariable: async (variable: TemplateVarInfo) => {
            let ret: Promise<ProviderResult>;
            if (!page) return { ...ret, sucesso: false, mensagemErro: "No page loaded" };
            setLoadingUpdate(true);
            let brt = await TemplateFactory.TemplateBusiness.saveVariable(page.templateId, page.pageId, variable);
            setLoadingUpdate(false);
            if (brt.sucesso) {
                _setVariable(brt.dataResult);
                return { ...ret, sucesso: true, mensagemSucesso: "Variable saved" };
            } else {
                return { ...ret, sucesso: false, mensagemErro: brt.mensagem };
            }
        }
    }

    return (
        <TemplateContext.Provider value={templateProviderValue}>
            {props.children}
        </TemplateContext.Provider>
    );
}
