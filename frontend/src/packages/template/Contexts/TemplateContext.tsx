import React from 'react';
import ITemplateProvider from '../DTO/ITemplateProvider';

const TemplateContext = React.createContext<ITemplateProvider>(null);

export default TemplateContext;