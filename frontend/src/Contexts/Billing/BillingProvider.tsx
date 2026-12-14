import { useState } from "react";
import IBillingProvider, { BillingSearchInvoicesResult } from "../../DTO/Contexts/IBillingProvider";
import InvoiceSearchParam from "../../DTO/Domain/InvoiceSearchParam";
import BillingFactory from "../../Business/Factory/BillingFactory";
import BillingContext from "./BillingContext";

export default function BillingProvider(props: any) {
  const [loading, setLoading] = useState<boolean>(false);

  const value: IBillingProvider = {
    loading,

    async searchInvoices(param: InvoiceSearchParam) {
      const ret = {} as BillingSearchInvoicesResult;
      setLoading(true);
      const brt = await BillingFactory.BillingBusiness.searchInvoices(param);
      setLoading(false);
      if (brt.sucesso && brt.dataResult) {
        return {
          ...ret,
          sucesso: true,
          invoices: brt.dataResult.invoices || [],
          pageNum: brt.dataResult.pageNum || 1,
          pageCount: brt.dataResult.totalPages || 1,
          totalCount: brt.dataResult.totalCount || 0,
        };
      }
      return {
        ...ret,
        sucesso: false,
        invoices: [],
        pageNum: param.pageNum,
        pageCount: 1,
        totalCount: 0,
        mensagemErro: brt.mensagem,
      };
    },
  };

  return <BillingContext.Provider value={value}>{props.children}</BillingContext.Provider>;
}
