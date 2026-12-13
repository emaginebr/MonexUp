import BusinessResult from "../../../../DTO/Business/BusinessResult";
import TemplatePageInfo from "../../DTO/TemplatePageInfo";
import TemplatePartInfo from "../../DTO/TemplatePartInfo";
import TemplateVarInfo from "../../DTO/TemplateVarInfo";
import ITemplateService from "../../Services/Interfaces/ITemplateService";

export default interface ITemplateBusiness {
    init: (templateService: ITemplateService) => void;
    getNetworkPage: (websiteSlug: string, pageSlug: string) => Promise<BusinessResult<TemplatePageInfo>>;
    getPageById: (websiteId: number, pageId: number) => Promise<BusinessResult<TemplatePageInfo>>;
    insertPart: (websiteId: number, pageId: number, part: TemplatePartInfo) => Promise<BusinessResult<Boolean>>;
    updatePart: (websiteId: number, pageId: number, part: TemplatePartInfo) => Promise<BusinessResult<Boolean>>;
    deletePart: (websiteId: number, pageId: number, contentId: number) => Promise<BusinessResult<Boolean>>;
    movePartUp: (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number) => Promise<BusinessResult<Boolean>>;
    movePartDown: (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number) => Promise<BusinessResult<Boolean>>;
    getVariable: (websiteId: number, pageId: number, key: string) => Promise<BusinessResult<TemplateVarInfo>>;
    saveVariable: (websiteId: number, pageId: number, variable: TemplateVarInfo) => Promise<BusinessResult<TemplateVarInfo>>;
}
