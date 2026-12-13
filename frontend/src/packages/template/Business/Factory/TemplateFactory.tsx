import TemplateBusiness from '../Impl/TemplateBusiness';
import ITemplateBusiness from '../Interfaces/ITemplateBusiness';
import TemplateService from '../../Services/Impl/TemplateService';
import IHttpClient from '../../../../Infra/Interface/IHttpClient';

const templateBusinessImpl: ITemplateBusiness = TemplateBusiness;

const TemplateFactory = {
  TemplateBusiness: templateBusinessImpl,
  init: (httpClient: IHttpClient) => {
    TemplateService.init(httpClient);
    templateBusinessImpl.init(TemplateService);
  }
};

export default TemplateFactory;
