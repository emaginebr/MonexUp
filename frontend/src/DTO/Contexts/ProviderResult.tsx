export default interface ProviderResult {
  sucesso: boolean;
  mensagemErro: string;
  mensagemSucesso: string;
  /** HTTP status of the failed API call (e.g. "401", "409", "429", "503"), when known. */
  httpStatus?: string;
};