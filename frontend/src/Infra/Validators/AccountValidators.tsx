/**
 * Client-side validation for account forms. Mirrors the backend validators
 * (RegisterInfoValidator / UserUpdateInfoValidator / ChangePasswordInfoValidator).
 *
 * Every `validate*` function returns `null` when the value is valid, or the
 * i18n key of the error message otherwise.
 */

export function onlyDigits(value?: string | null): string {
    return (value || "").replace(/\D/g, "");
}

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const SLUG_REGEX = /^[a-z0-9-]{3,64}$/;

export function isValidCpf(value: string): boolean {
    const d = onlyDigits(value);
    if (d.length !== 11 || /^(\d)\1{10}$/.test(d)) return false;
    const calc = (len: number): number => {
        let sum = 0;
        for (let i = 0; i < len; i++) sum += Number(d[i]) * (len + 1 - i);
        const mod = (sum * 10) % 11;
        return mod === 10 ? 0 : mod;
    };
    return calc(9) === Number(d[9]) && calc(10) === Number(d[10]);
}

export function isValidCnpj(value: string): boolean {
    const d = onlyDigits(value);
    if (d.length !== 14 || /^(\d)\1{13}$/.test(d)) return false;
    const calc = (len: number): number => {
        const weights = len === 12
            ? [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]
            : [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        let sum = 0;
        for (let i = 0; i < len; i++) sum += Number(d[i]) * weights[i];
        const mod = sum % 11;
        return mod < 2 ? 0 : 11 - mod;
    };
    return calc(12) === Number(d[12]) && calc(13) === Number(d[13]);
}

export function validateName(name?: string | null): string | null {
    return (name || "").trim() ? null : "auth.validation.name_required";
}

export function validateEmail(email?: string | null): string | null {
    const v = (email || "").trim();
    if (!v) return "auth.validation.email_required";
    return EMAIL_REGEX.test(v) ? null : "auth.validation.email_invalid";
}

export function validatePhone(phone?: string | null): string | null {
    const raw = (phone || "").trim();
    if (!raw) return "auth.validation.phone_required";
    if (!/^\d{10,11}$/.test(raw)) return "auth.validation.phone_invalid";
    return null;
}

export function validateIdDocument(doc?: string | null): string | null {
    const d = onlyDigits(doc);
    if (!d) return "auth.validation.id_document_required";
    if (d.length === 11 && isValidCpf(d)) return null;
    if (d.length === 14 && isValidCnpj(d)) return null;
    return "auth.validation.id_document_invalid";
}

export function validatePassword(password?: string | null): string | null {
    const v = password || "";
    if (!v) return "auth.validation.password_required";
    if (v.length < 8 || !/[A-Za-z]/.test(v) || !/\d/.test(v)) {
        return "auth.validation.password_policy";
    }
    return null;
}

export function validateSlug(slug?: string | null): string | null {
    const v = (slug || "").trim();
    if (!v) return "auth.validation.slug_required";
    return SLUG_REGEX.test(v) ? null : "auth.validation.slug_invalid";
}

/** i18n key for a failed `POST /Auth/register`. */
export function registerErrorKey(httpStatus?: string): string {
    switch (httpStatus) {
        case "409": return "auth.errors.email_in_use";
        case "429": return "auth.errors.too_many_attempts";
        case "400": return "auth.errors.validation";
        default: return "auth.errors.generic";
    }
}

/** i18n key for a failed `POST /Auth/login`. */
export function loginErrorKey(httpStatus?: string): string {
    switch (httpStatus) {
        case "401": return "auth.errors.invalid_credentials";
        case "429": return "auth.errors.too_many_attempts";
        default: return "auth.errors.generic";
    }
}

/** i18n key for a failed `PUT /User/update`. */
export function updateErrorKey(httpStatus?: string): string {
    switch (httpStatus) {
        case "409": return "auth.errors.slug_in_use";
        case "400": return "auth.errors.validation";
        default: return "auth.errors.generic";
    }
}

/** i18n key for a failed `POST /User/changePassword`. */
export function changePasswordErrorKey(httpStatus?: string): string {
    switch (httpStatus) {
        case "400": return "auth.errors.change_password_rejected";
        default: return "auth.errors.generic";
    }
}
