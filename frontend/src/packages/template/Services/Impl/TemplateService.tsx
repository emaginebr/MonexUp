import TemplatePageInfo from "../../DTO/TemplatePageInfo";
import TemplatePartInfo from "../../DTO/TemplatePartInfo";
import TemplateVarInfo from "../../DTO/TemplateVarInfo";
import IHttpClient from "../../../../Infra/Interface/IHttpClient";
import ITemplateService from "../Interfaces/ITemplateService";
import ApiResponse from "../../../../DTO/Services/ApiResponse";
import { DedaloPagePublicInfo, DedaloContentInfo, DedaloContentAreaInfo } from "../../DTO/DedaloTypes";
import { StringDictionary } from "../../../../Components/StringDictionary";

const PARTS_SLUG = "parts";

function mapPagePublicToTemplatePageInfo(dedaloPage: DedaloPagePublicInfo): TemplatePageInfo {
    const parts: TemplatePartInfo[] = [];
    const variables: StringDictionary = {};

    if (dedaloPage.contents) {
        // Parts are content items with contentSlug = "parts"
        const partsContent = dedaloPage.contents[PARTS_SLUG] || [];
        for (const content of partsContent) {
            parts.push({
                partId: content.contentId,
                pageId: content.pageId,
                partKey: content.contentType,
                order: content.index
            });
        }
        parts.sort((a, b) => a.order - b.order);

        // Variables are all other content groups (contentSlug != "parts")
        for (const [slug, contentList] of Object.entries(dedaloPage.contents)) {
            if (slug === PARTS_SLUG) continue;
            // Each variable group may have multiple language entries
            // For now, use the first entry's value (multi-language handled via docs)
            for (const content of contentList) {
                const varKey = slug + (content.contentType ? "-" + content.contentType : "");
                variables[varKey] = content.contentValue;
            }
        }
    }

    return {
        pageId: dedaloPage.pageId,
        templateId: dedaloPage.websiteId,
        slug: dedaloPage.pageSlug,
        title: dedaloPage.name,
        parts: parts,
        variables: variables
    };
}

let _httpClient: IHttpClient;

const TemplateService: ITemplateService = {
    init: function (httpClient: IHttpClient): void {
        _httpClient = httpClient;
    },
    getNetworkPage: async (websiteSlug: string, pageSlug: string) => {
        let url: string = "/page/" + pageSlug + "?websiteSlug=" + websiteSlug;
        let response = await _httpClient.doGet<DedaloPagePublicInfo>(url, {});
        if (response.success) {
            let ret: ApiResponse<TemplatePageInfo>;
            return {
                ...ret,
                data: mapPagePublicToTemplatePageInfo(response.data),
                httpStatus: response.httpStatus,
                success: true
            };
        }
        return response as unknown as ApiResponse<TemplatePageInfo>;
    },
    getPageById: async (websiteId: number, pageId: number) => {
        let url: string = "/website/" + websiteId + "/page/" + pageId;
        let response = await _httpClient.doGet<DedaloPagePublicInfo>(url, {});
        if (response.success) {
            let ret: ApiResponse<TemplatePageInfo>;
            return {
                ...ret,
                data: mapPagePublicToTemplatePageInfo(response.data),
                httpStatus: response.httpStatus,
                success: true
            };
        }
        return response as unknown as ApiResponse<TemplatePageInfo>;
    },
    insertPart: async (websiteId: number, pageId: number, part: TemplatePartInfo, token: string) => {
        let body = {
            websiteId: websiteId,
            pageId: pageId,
            contentType: part.partKey,
            index: part.order,
            contentSlug: PARTS_SLUG,
            contentValue: ""
        };
        return await _httpClient.doPostAuth<void>(
            "/website/" + websiteId + "/page/" + pageId + "/content",
            body,
            token
        );
    },
    updatePart: async (websiteId: number, pageId: number, part: TemplatePartInfo, token: string) => {
        let body = {
            contentId: part.partId,
            contentType: part.partKey,
            index: part.order,
            contentSlug: PARTS_SLUG,
            contentValue: ""
        };
        return await _httpClient.doPutAuth<void>(
            "/website/" + websiteId + "/page/" + pageId + "/content/" + part.partId,
            body,
            token
        );
    },
    deletePart: async (websiteId: number, pageId: number, contentId: number, token: string) => {
        return await _httpClient.doDeleteAuth<void>(
            "/website/" + websiteId + "/page/" + pageId + "/content/" + contentId,
            token
        );
    },
    movePartUp: async (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number, token: string) => {
        const reordered = reorderParts(parts, partId, -1);
        const area: DedaloContentAreaInfo = {
            websiteId,
            pageId,
            contentSlug: PARTS_SLUG,
            items: reordered.map(p => ({
                contentId: p.partId,
                contentType: p.partKey,
                index: p.order,
                contentValue: ""
            }))
        };
        return await _httpClient.doPutAuth<void>(
            "/website/" + websiteId + "/page/" + pageId + "/content/area",
            area,
            token
        );
    },
    movePartDown: async (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number, token: string) => {
        const reordered = reorderParts(parts, partId, 1);
        const area: DedaloContentAreaInfo = {
            websiteId,
            pageId,
            contentSlug: PARTS_SLUG,
            items: reordered.map(p => ({
                contentId: p.partId,
                contentType: p.partKey,
                index: p.order,
                contentValue: ""
            }))
        };
        return await _httpClient.doPutAuth<void>(
            "/website/" + websiteId + "/page/" + pageId + "/content/area",
            area,
            token
        );
    },
    getVariable: async (websiteId: number, pageId: number, key: string, token: string) => {
        // Fetch all content for the page, filter by slug = key
        let response = await _httpClient.doGetAuth<DedaloContentInfo[]>(
            "/website/" + websiteId + "/page/" + pageId + "/content",
            token
        );
        if (response.success) {
            const contents = (response.data || []).filter(c => c.contentSlug === key);
            const varInfo: TemplateVarInfo = {
                pageId: pageId,
                key: key,
                english: contents.find(c => c.contentType === "en")?.contentValue || "",
                french: contents.find(c => c.contentType === "fr")?.contentValue || "",
                spanish: contents.find(c => c.contentType === "es")?.contentValue || "",
                portuguese: contents.find(c => c.contentType === "pt")?.contentValue || ""
            };
            let ret: ApiResponse<TemplateVarInfo>;
            return {
                ...ret,
                data: varInfo,
                httpStatus: response.httpStatus,
                success: true
            };
        }
        return response as unknown as ApiResponse<TemplateVarInfo>;
    },
    saveVariable: async (websiteId: number, pageId: number, variable: TemplateVarInfo, token: string) => {
        const languages = [
            { type: "en", value: variable.english },
            { type: "fr", value: variable.french },
            { type: "es", value: variable.spanish },
            { type: "pt", value: variable.portuguese }
        ];

        const area: DedaloContentAreaInfo = {
            websiteId,
            pageId,
            contentSlug: variable.key,
            items: languages.map((lang, index) => ({
                contentId: 0,
                contentType: lang.type,
                index: index,
                contentValue: lang.value || ""
            }))
        };

        let response = await _httpClient.doPutAuth<DedaloContentInfo[]>(
            "/website/" + websiteId + "/page/" + pageId + "/content/area",
            area,
            token
        );

        if (response.success) {
            let ret: ApiResponse<TemplateVarInfo>;
            return {
                ...ret,
                data: variable,
                httpStatus: response.httpStatus,
                success: true
            };
        }
        return response as unknown as ApiResponse<TemplateVarInfo>;
    }
};

function reorderParts(parts: TemplatePartInfo[], partId: number, direction: number): TemplatePartInfo[] {
    const sorted = [...parts].sort((a, b) => a.order - b.order);
    const idx = sorted.findIndex(p => p.partId === partId);
    if (idx < 0) return sorted;

    const targetIdx = idx + direction;
    if (targetIdx < 0 || targetIdx >= sorted.length) return sorted;

    // Swap
    [sorted[idx], sorted[targetIdx]] = [sorted[targetIdx], sorted[idx]];

    // Reassign order
    return sorted.map((p, i) => ({ ...p, order: i }));
}

export default TemplateService;
