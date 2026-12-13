import TemplatePageInfo from "./TemplatePageInfo";
import TemplatePartInfo from "./TemplatePartInfo";
import TemplateVarInfo from "./TemplateVarInfo";
import ProviderResult from "../../../DTO/Contexts/ProviderResult";


interface ITemplateProvider {
    loading: boolean;
    loadingUpdate: boolean;
    loadingVariable: boolean;

    page: TemplatePageInfo;
    part: TemplatePartInfo;
    variable: TemplateVarInfo;

    editMode: boolean;
    setEditMode: (edit: boolean) => void;

    setPart: (value: TemplatePartInfo) => void;
    setVariable: (value: TemplateVarInfo) => void;

    getNetworkPage: (websiteSlug: string, pageSlug: string) => Promise<ProviderResult>;
    getPageById: (websiteId: number, pageId: number) => Promise<ProviderResult>;
    insertPart: (part: TemplatePartInfo) => Promise<ProviderResult>;
    updatePart: (part: TemplatePartInfo) => Promise<ProviderResult>;
    deletePart: (partId: number) => Promise<ProviderResult>;
    movePartUp: (partId: number) => Promise<ProviderResult>;
    movePartDown: (partId: number) => Promise<ProviderResult>;
    getVariable: (key: string) => Promise<ProviderResult>;
    saveVariable: (variable: TemplateVarInfo) => Promise<ProviderResult>;
}

export default ITemplateProvider;
