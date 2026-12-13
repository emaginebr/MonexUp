export interface DedaloContentInfo {
    contentId: number;
    websiteId: number;
    pageId: number;
    contentType: string;
    index: number;
    contentSlug: string;
    contentValue: string;
    createdAt: string;
    updatedAt: string;
}

export interface DedaloPagePublicInfo {
    pageId: number;
    websiteId: number;
    pageSlug: string;
    templatePageSlug: string;
    name: string;
    contents: { [key: string]: DedaloContentInfo[] };
    createdAt: string;
    updatedAt: string;
}

export interface DedaloContentInsertInfo {
    websiteId: number;
    pageId: number;
    contentType: string;
    index: number;
    contentSlug: string;
    contentValue: string;
}

export interface DedaloContentUpdateInfo {
    contentId: number;
    contentType: string;
    index: number;
    contentSlug: string;
    contentValue: string;
}

export interface DedaloContentAreaInfo {
    websiteId: number;
    pageId: number;
    contentSlug: string;
    items: DedaloContentAreaItemInfo[];
}

export interface DedaloContentAreaItemInfo {
    contentId: number;
    contentType: string;
    index: number;
    contentValue: string;
}

export interface DedaloWebsiteInfo {
    websiteId: number;
    userId: number;
    websiteSlug: string;
    templateSlug: string;
    name: string;
    domainType: number;
    customDomain: string;
    logoUrl: string;
    css: string;
    status: number;
    createdAt: string;
    updatedAt: string;
}

export interface DedaloPageInfo {
    pageId: number;
    websiteId: number;
    pageSlug: string;
    templatePageSlug: string;
    name: string;
    createdAt: string;
    updatedAt: string;
}
