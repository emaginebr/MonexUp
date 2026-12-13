import TemplatePageInfo from "../../DTO/TemplatePageInfo";
import TemplatePartInfo from "../../DTO/TemplatePartInfo";
import TemplateVarInfo from "../../DTO/TemplateVarInfo";
import ApiResponse from "../../../../DTO/Services/ApiResponse";
import IHttpClient from "../../../../Infra/Interface/IHttpClient";

export default interface ITemplateService {
    init: (httpClient: IHttpClient) => void;
    getNetworkPage: (websiteSlug: string, pageSlug: string) => Promise<ApiResponse<TemplatePageInfo>>;
    getPageById: (websiteId: number, pageId: number) => Promise<ApiResponse<TemplatePageInfo>>;
    insertPart: (websiteId: number, pageId: number, part: TemplatePartInfo, token: string) => Promise<ApiResponse<void>>;
    updatePart: (websiteId: number, pageId: number, part: TemplatePartInfo, token: string) => Promise<ApiResponse<void>>;
    deletePart: (websiteId: number, pageId: number, contentId: number, token: string) => Promise<ApiResponse<void>>;
    movePartUp: (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number, token: string) => Promise<ApiResponse<void>>;
    movePartDown: (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number, token: string) => Promise<ApiResponse<void>>;
    getVariable: (websiteId: number, pageId: number, key: string, token: string) => Promise<ApiResponse<TemplateVarInfo>>;
    saveVariable: (websiteId: number, pageId: number, variable: TemplateVarInfo, token: string) => Promise<ApiResponse<TemplateVarInfo>>;
}
