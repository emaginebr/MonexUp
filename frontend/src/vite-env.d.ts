/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_URL?: string;
  readonly VITE_LOFN_API_URL?: string;
  readonly VITE_DEDALO_API_URL?: string;
  readonly VITE_TENANT_ID?: string;
  readonly VITE_PROXYPAY_API_URL?: string;
  readonly VITE_PROXYPAY_CLIENT_ID?: string;
  readonly VITE_PROXYPAY_TENANT_ID?: string;
  readonly VITE_PROXYPAY_RETURN_URL_BASE?: string;
  readonly VITE_PROXYPAY_COMPLETION_URL_BASE?: string;
  readonly VITE_PRODUCTION?: string;
  readonly VITE_SITE_BASENAME?: string;
  readonly VITE_PROJECT_NAME?: string;
  readonly VITE_WEBSITE_NAME?: string;
  readonly VITE_STRIPE_PUBLISHABLE_KEY?: string;
  readonly VITE_APP_VERSION?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
