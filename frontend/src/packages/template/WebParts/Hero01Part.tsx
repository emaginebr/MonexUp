import { useNavigate, useParams } from "react-router-dom";
import { useContext } from "react";
import AuthContext from "../../../Contexts/Auth/AuthContext";
import Skeleton from "react-loading-skeleton";
import EditMode from "../Components/EditMode";
import { StringDictionary } from "../../../Components/StringDictionary";

interface IHeroParam {
    loading: boolean,
    isEditing: boolean,
    variables: StringDictionary
};

export default function Hero01Part(param: IHeroParam) {

    let navigate = useNavigate();

    const authContext = useContext(AuthContext);

    let { networkSlug } = useParams();

    return (
        <>
            <div className="w-full px-6 py-12 my-12 text-center">
                <div className="lc-block mb-6">
                    <div>
                        <h2 className="text-5xl sm:text-6xl lg:text-7xl font-bold">
                            {param.loading ?
                                <Skeleton />
                                :
                                <>
                                    <EditMode.Text
                                        name="HERO_TITLE"
                                        value={param.variables["HERO_TITLE"]}
                                        isEditing={param.isEditing}
                                    />
                                </>
                            }

                        </h2>
                    </div>
                </div>
                <div className="lc-block w-full lg:w-1/2 mx-auto mb-12">
                    <div>
                        <p className="text-xl font-light">
                            {param.loading ?
                                <Skeleton />
                                :
                                <>
                                    <EditMode.Text
                                        name="HERO_SLOGAN"
                                        value={param.variables["HERO_SLOGAN"]}
                                        isEditing={param.isEditing}
                                    />
                                </>
                            }
                        </p>
                    </div>
                </div>

                <div className="lc-block grid gap-2 sm:flex sm:justify-center mb-12">
                    <EditMode.Btn
                        name="HERO_LINK_TO_PLANS"
                        value={param.variables["HERO_LINK_TO_PLANS"]}
                        size="lg"
                        className="px-6 gap-4"
                        isEditing={param.isEditing}
                        href="#plans"
                    />
                    <EditMode.Btn
                        name="HERO_BECOME_A_SELLER"
                        value={param.variables["HERO_BECOME_A_SELLER"]}
                        variant="outline-secondary"
                        size="lg"
                        className="px-6"
                        isEditing={param.isEditing}
                        onClick={(e) => {
                            e.preventDefault();
                            if (authContext.sessionInfo) {
                                navigate("/" + networkSlug + "/request-access");
                            }
                            else {
                                navigate("/" + networkSlug + "/new-seller");
                            }
                        }}
                    />
                </div>
                <div className="lc-block grid gap-2 sm:flex sm:justify-center">
                    <EditMode.Img
                        name="HERO_IMAGE"
                        className="max-w-full h-auto"
                        defaultSrc="https://emagine.nyc3.digitaloceanspaces.com/monexup/fixed/hero01.svg"
                        style={{width: "auto", height: "783px"}}
                        isEditing={param.isEditing}
                    />
                </div>
            </div>
        </>
    );
}