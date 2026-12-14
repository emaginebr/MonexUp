import UserNetworkInfo from "../DTO/Domain/UserNetworkInfo";
import { LanguageEnum } from "../DTO/Enum/LanguageEnum";
import { UserRoleEnum } from "../DTO/Enum/UserRoleEnum";
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuTrigger } from './ui/dropdown-menu';
import { useTranslation } from 'react-i18next';
import { getLangInfo } from "../i18n";

const showFrequencyMin = (frequency: number, t: (key: string) => string) => {
    switch (frequency) {
        case 0:
            return t("frequency_unique");
        case 7:
            return t("frequency_week");
        case 30:
            return t("frequency_month");
        case 60:
            return t("frequency_bimonthly");
        case 90:
            return t("frequency_quarter");
        case 180:
            return t("frequency_half");
        case 365:
            return t("frequency_year");
        default:
            return String(frequency);
    }
};

const showFrequencyMax = (frequency: number, t: (key: string) => string) => {
    switch (frequency) {
        case 0:
            return t("frequency_unique_payment");
        case 7:
            return t("frequency_weekly_payment");
        case 30:
            return t("frequency_monthly_payment");
        case 60:
            return t("frequency_bimonthly_payment");
        case 90:
            return t("frequency_quarterly_payment");
        case 180:
            return t("frequency_semiannual_payment");
        case 365:
            return t("frequency_annual_payment");
        default:
            return String(frequency);
    }
};

const showProfile = (user: UserNetworkInfo, t: (key: string) => string) => {
    if (!user) {
        return "";
    }
    if (user.profile) {
        return user.profile?.name;
    }
    switch (user.role) {
        case UserRoleEnum.Administrator:
            return t("profile_administrator");
        case UserRoleEnum.NetworkManager:
            return t("profile_network_manager");
        case UserRoleEnum.Seller:
            return t("profile_seller");
        case UserRoleEnum.User:
            return t("profile_user");
        default:
            return "";
    }
};

function formatPhoneNumber(phone: string) {
    // Remove qualquer caractere que não seja número
    const digits = phone.replace(/\D/g, '');

    if (digits.length !== 11) return phone; // Retorna original se não tiver 11 dígitos

    const ddd = digits.slice(0, 2);
    const firstDigit = digits.slice(2, 3);
    const firstPart = digits.slice(3, 7);
    const secondPart = digits.slice(7);

    return (
        <><small>({ddd})</small> {firstDigit} {firstPart}-{secondPart}</>
    );
}

/** Classes do gatilho de dropdown dentro da Navbar (equivale ao nav-link dropdown-toggle). */
const navDropdownTriggerClass =
    'inline-flex items-center gap-1.5 whitespace-nowrap rounded-md px-3 py-2 text-sm font-medium text-inherit transition-colors hover:text-orange-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60 data-[state=open]:text-white';

const MenuLanguage = () => {
    const { i18n, t } = useTranslation();
    const currentLangInfo = getLangInfo(i18n.language);

    const changeLanguage = (lng: string) => {
        i18n.changeLanguage(lng);
    };

    const supportedLanguages = [
        getLangInfo(LanguageEnum.Portuguese), // Default/BR
        getLangInfo(LanguageEnum.English),
        getLangInfo(LanguageEnum.Spanish),
        getLangInfo(LanguageEnum.French),
    ];

    return (
        <DropdownMenu>
            <DropdownMenuTrigger
                className={navDropdownTriggerClass}
                aria-label={t(currentLangInfo.nameKey)}
            >
                <img
                    src={`${import.meta.env.BASE_URL}flags/${currentLangInfo.flag}`}
                    alt={t(currentLangInfo.nameKey)}
                    className="size-[21px]"
                />
            </DropdownMenuTrigger>
            <DropdownMenuContent align="end">
                {supportedLanguages.map(lang => (
                    <DropdownMenuItem key={lang.code} onSelect={() => changeLanguage(lang.code)}>
                        <img
                            src={`${import.meta.env.BASE_URL}flags/${lang.flag}`}
                            alt=""
                            className="size-[21px]"
                        />
                        {t(lang.nameKey)}
                    </DropdownMenuItem>
                ))}
            </DropdownMenuContent>
        </DropdownMenu>
    );
};

const langToStr = (lang: LanguageEnum) => {
    // Use the centralized getLangInfo from i18n.ts
    return getLangInfo(lang).code;
};

export { showFrequencyMin, showFrequencyMax, showProfile, formatPhoneNumber, MenuLanguage, langToStr, navDropdownTriggerClass };

// Note: Functions like showFrequencyMin, showFrequencyMax, showProfile now expect 't' as an argument.
// You'll need to call them like this from your components:
// import { useTranslation } from 'react-i18next';
// const { t } = useTranslation();
// const freqText = showFrequencyMin(frequencyValue, t);