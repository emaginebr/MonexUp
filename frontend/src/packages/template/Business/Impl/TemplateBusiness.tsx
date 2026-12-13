import BusinessResult from "../../../../DTO/Business/BusinessResult";
import AuthSession from "../../../../DTO/Domain/AuthSession";
import TemplatePageInfo from "../../DTO/TemplatePageInfo";
import TemplatePartInfo from "../../DTO/TemplatePartInfo";
import TemplateVarInfo from "../../DTO/TemplateVarInfo";
import ITemplateService from "../../Services/Interfaces/ITemplateService";
import AuthFactory from "../../../../Business/Factory/AuthFactory";
import ITemplateBusiness from "../Interfaces/ITemplateBusiness";

let _templateService: ITemplateService;

function getSessionOrFail<T>(): { session: AuthSession | null, error: BusinessResult<T> | null } {
  let session: AuthSession = AuthFactory.AuthBusiness.getSession();
  if (!session) {
    let ret: BusinessResult<T>;
    return {
      session: null,
      error: {
        ...ret,
        sucesso: false,
        mensagem: "Not logged"
      }
    };
  }
  return { session, error: null };
}

const TemplateBusiness: ITemplateBusiness = {
  init: function (templateService: ITemplateService): void {
    _templateService = templateService;
  },
  getNetworkPage: async (websiteSlug: string, pageSlug: string) => {
    let ret: BusinessResult<TemplatePageInfo>;
    let retServ = await _templateService.getNetworkPage(websiteSlug, pageSlug);
    if (retServ.success) {
      return {
        ...ret,
        dataResult: retServ.data,
        sucesso: true
      };
    } else {
      return {
        ...ret,
        sucesso: false,
        mensagem: retServ.messageError
      };
    }
  },
  getPageById: async (websiteId: number, pageId: number) => {
    let ret: BusinessResult<TemplatePageInfo>;
    let retServ = await _templateService.getPageById(websiteId, pageId);
    if (retServ.success) {
      return {
        ...ret,
        dataResult: retServ.data,
        sucesso: true
      };
    } else {
      return {
        ...ret,
        sucesso: false,
        mensagem: retServ.messageError
      };
    }
  },
  insertPart: async (websiteId: number, pageId: number, part: TemplatePartInfo) => {
    let ret: BusinessResult<Boolean>;
    const { session, error } = getSessionOrFail<Boolean>();
    if (error) return error;
    let retServ = await _templateService.insertPart(websiteId, pageId, part, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: true, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  updatePart: async (websiteId: number, pageId: number, part: TemplatePartInfo) => {
    let ret: BusinessResult<Boolean>;
    const { session, error } = getSessionOrFail<Boolean>();
    if (error) return error;
    let retServ = await _templateService.updatePart(websiteId, pageId, part, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: true, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  deletePart: async (websiteId: number, pageId: number, contentId: number) => {
    let ret: BusinessResult<Boolean>;
    const { session, error } = getSessionOrFail<Boolean>();
    if (error) return error;
    let retServ = await _templateService.deletePart(websiteId, pageId, contentId, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: true, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  movePartUp: async (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number) => {
    let ret: BusinessResult<Boolean>;
    const { session, error } = getSessionOrFail<Boolean>();
    if (error) return error;
    let retServ = await _templateService.movePartUp(websiteId, pageId, parts, partId, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: true, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  movePartDown: async (websiteId: number, pageId: number, parts: TemplatePartInfo[], partId: number) => {
    let ret: BusinessResult<Boolean>;
    const { session, error } = getSessionOrFail<Boolean>();
    if (error) return error;
    let retServ = await _templateService.movePartDown(websiteId, pageId, parts, partId, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: true, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  getVariable: async (websiteId: number, pageId: number, key: string) => {
    let ret: BusinessResult<TemplateVarInfo>;
    const { session, error } = getSessionOrFail<TemplateVarInfo>();
    if (error) return error;
    let retServ = await _templateService.getVariable(websiteId, pageId, key, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: retServ.data, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  },
  saveVariable: async (websiteId: number, pageId: number, variable: TemplateVarInfo) => {
    let ret: BusinessResult<TemplateVarInfo>;
    const { session, error } = getSessionOrFail<TemplateVarInfo>();
    if (error) return error;
    let retServ = await _templateService.saveVariable(websiteId, pageId, variable, session.token);
    if (retServ.success) {
      return { ...ret, dataResult: retServ.data, sucesso: true };
    } else {
      return { ...ret, sucesso: false, mensagem: retServ.messageError };
    }
  }
}

export default TemplateBusiness;
