import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faEnvelope, faUserCircle } from '@fortawesome/free-solid-svg-icons';
import { faWhatsapp } from '@fortawesome/free-brands-svg-icons';
import { Link, useParams } from "react-router-dom";
import Skeleton from "react-loading-skeleton";
import UserNetworkInfo from "../../../DTO/Domain/UserNetworkInfo";
import { showProfile } from "../../../Components/Functions";
import { StringDictionary } from "../../../Components/StringDictionary";
import EditMode from "../Components/EditMode";
import { useTranslation } from "react-i18next";

interface ITeamParam {
    loading: boolean,
    teams?: UserNetworkInfo[],
    isEditing: boolean,
    variables: StringDictionary
};

export default function TeamPart(param: ITeamParam) {

    let { networkSlug } = useParams();

    const { t } = useTranslation();

    return (
        <>
            <div className="mx-auto w-full max-w-7xl px-4 mb-4">
                <div className="flex flex-wrap">
                    <div className="w-full text-center">
                        <div className="lc-block mb-1">
                            <h2 className="mb-0 text-5xl sm:text-6xl lg:text-7xl">
                                <b>{param.loading ?
                                    <Skeleton />
                                    :
                                    <>
                                        <EditMode.Text
                                            name="TEAM_TITLE"
                                            value={param.variables["TEAM_TITLE"]}
                                            isEditing={param.isEditing}
                                        />
                                    </>
                                }</b>
                            </h2>
                            <p>{param.loading ?
                                <Skeleton />
                                :
                                <>
                                    <EditMode.Text
                                        name="TEAM_DESCRIPTION"
                                        value={param.variables["TEAM_DESCRIPTION"]}
                                        isEditing={param.isEditing}
                                    />
                                </>
                            }</p>
                        </div>
                    </div>
                </div>
                <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 pt-6">
                    {param.loading ?
                        <>
                            {[1, 2, 3, 4]?.map((index) => {
                                return (
                                    <div key={index} className="text-center py-6">
                                        <div className="lc-block">
                                            <Skeleton circle={true} className="mb-4" style={{ width: "10rem", height: "10rem" }} />
                                            <h5 className="text-xl font-medium"><Skeleton /></h5>
                                            <small className="text-muted-foreground"><Skeleton /></small>
                                        </div>
                                        <div className="lc-block mt-2 border-t border-mnx-neutral-200">
                                            <a className="text-graphite-900 no-underline" href="#">
                                                <FontAwesomeIcon icon={faEnvelope} />
                                            </a>
                                            &nbsp;
                                            <a className="text-graphite-900 no-underline" href="#">
                                                <FontAwesomeIcon icon={faWhatsapp} />
                                            </a>
                                        </div>
                                    </div>
                                );
                            })}
                        </>
                        :
                        <>
                            {param.teams?.map((user, index) => {
                                return (
                                    <div key={index} className="text-center py-6">
                                        <div className="lc-block">
                                            {user.user?.imageUrl ?
                                                <Link to={"/" + networkSlug + "/@/" + user.user?.slug}>
                                                    <img alt="" src={user.user?.imageUrl} className="rounded-full mb-4" style={{ width: "10rem", height: "10rem" }} />
                                                </Link>
                                                :
                                                <Link to={"/" + networkSlug + "/@/" + user.user?.slug}>
                                                    <FontAwesomeIcon icon={faUserCircle} size="8x" className="rounded-full mb-4" style={{ height: "10rem" }} />
                                                </Link>
                                            }
                                            <h5 className="text-xl font-medium">
                                                <Link to={"/" + networkSlug + "/@/" + user.user?.slug}>
                                                    <strong>{user.user?.name}</strong>
                                                </Link>
                                            </h5>
                                            <small className="text-muted-foreground" style={{ letterSpacing: "1px" }}>{showProfile(user, t)}</small>
                                        </div>
                                        <div className="lc-block mt-2 border-t border-mnx-neutral-200">
                                            <a className="text-graphite-900 no-underline" href="#">
                                                <FontAwesomeIcon icon={faEnvelope} />
                                            </a>
                                            &nbsp;
                                            <a className="text-graphite-900 no-underline" href="#">
                                                <FontAwesomeIcon icon={faWhatsapp} />
                                            </a>
                                        </div>
                                    </div>
                                );
                            })}
                        </>
                    }
                </div>
            </div>
        </>
    );
}