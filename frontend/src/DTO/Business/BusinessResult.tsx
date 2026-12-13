import StatusRequest from "../Services/StatusRequest";

interface BusinessResult<T> extends StatusRequest {
  dataResult: T;
  /** HTTP status of the failed API call, when known. */
  httpStatus?: string;
}

export default BusinessResult;