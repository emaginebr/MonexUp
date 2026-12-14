import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faFacebook, faInstagram, faTwitter } from '@fortawesome/free-brands-svg-icons';
import { Link, useParams } from "react-router-dom";
import { useContext } from "react";
import AuthContext from "../../Contexts/Auth/AuthContext";
import { useTranslation } from "react-i18next";

export default function Footer() {

    let { networkSlug } = useParams();

    const { t } = useTranslation();

    const authContext = useContext(AuthContext);

    return (
        <footer className="bg-graphite-900 text-mnx-neutral-100 mnx-footer">
            <div className="mx-auto w-full max-w-7xl px-4 py-12">
                <div className="grid grid-cols-1 gap-6 md:grid-cols-12">
                    <div className="md:col-span-3">
                        <div className="lc-block text-sm">
                            <p className="mb-4">{t('footer_description')}</p>
                        </div>
                        <div className="lc-block py-2">
                            <a className="mr-4 no-underline" href="#" aria-label={t('footer_social_facebook')}>
                                <FontAwesomeIcon icon={faFacebook} size="2x" fixedWidth />
                            </a>
                            <a className="mr-4 no-underline" href="#" aria-label={t('footer_social_twitter')}>
                                <FontAwesomeIcon icon={faTwitter} size="2x" fixedWidth />
                            </a>
                            <a className="no-underline" href="#" aria-label={t('footer_social_instagram')}>
                                <FontAwesomeIcon icon={faInstagram} size="2x" fixedWidth />
                            </a>
                        </div>
                    </div>

                    <div className="md:col-span-2 md:col-start-5">
                        <div className="lc-block text-sm">
                            <p className="mb-4"><Link className="hover:underline" to={"/" + networkSlug}>{t("home")}</Link></p>
                            <p className="mb-4"><a className="hover:underline" href="#plans">{t('footer_plans')}</a></p>
                        </div>
                    </div>

                    <div className="md:col-span-2 md:col-start-8">
                        <div className="lc-block text-sm">
                            <p className="mb-4"><Link className="hover:underline" to={"/network"}>{t("create_your_network")}</Link></p>
                            <p className="mb-4">{authContext.sessionInfo ?
                                <Link className="hover:underline" to={"/" + networkSlug + "/request-access"}>{t("be_a_representative")}</Link> 
                                :
                                <Link className="hover:underline" to={"/" + networkSlug + "/new-seller"}>{t("be_a_representative")}</Link>
                            }</p>
                        </div>
                    </div>

                    <div className="md:col-span-2 md:col-start-11">
                        <div className="lc-block text-sm">
                            <p className="mb-4"><Link className="hover:underline" to={"/" + networkSlug + "/account/login?returnUrl=%2Fadmin%2Fdashboard"}>{t('footer_dashboard')}</Link></p>
                        </div>
                    </div>
                </div>
            </div>

            <div className="mx-auto w-full max-w-7xl border-t border-graphite-500 px-4 py-6">
                <div className="grid grid-cols-1 gap-6 md:grid-cols-12">
                    <div className="md:col-span-6 text-sm">
                        <p className="mb-0">{t('footer_copyright_current_year', { year: new Date().getFullYear() })}</p>
                    </div>
                    <div className="md:col-span-6 text-sm md:text-right">
                        <p className="mb-0">{t('footer_all_rights_reserved')}</p>
                    </div>
                </div>
            </div>
        </footer>
    );
}
