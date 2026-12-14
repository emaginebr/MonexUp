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

export default function Hero02Part(param: IHeroParam) {

    let navigate = useNavigate();

    const authContext = useContext(AuthContext);

    let { networkSlug } = useParams();

    return (
        <>
            <div className="overflow-hidden">
                <div className="mx-auto w-full px-3 min-[1400px]:w-2/3">
                    <div className="flex flex-wrap lg:flex-nowrap items-center gap-12">
                        <div className="w-full lg:order-1">
                            <EditMode.Img
                                name="HERO_IMAGE"
                                className="block lg:mx-auto max-w-full h-auto"
                                defaultSrc="https://images.unsplash.com/photo-1618004912476-29818d81ae2e?crop=entropy&amp;cs=tinysrgb&amp;fit=crop&amp;fm=jpg&amp;ixid=MnwzNzg0fDB8MXxzZWFyY2h8NzV8fHB1cnBsZXxlbnwwfDB8fHwxNjQ3NDcxNjY4&amp;ixlib=rb-1.2.1&amp;q=80&amp;w=1080&amp;h=768"
                                style={{ width: "2160px", height: "768px", clipPath: "polygon(25% 0%, 100% 0%, 100% 99%, 0% 100%)" }}
                                isEditing={param.isEditing}
                            />
                        </div>
                        <div className="w-full lg:w-1/2 xl:w-5/12 lg:shrink-0 text-center lg:text-left lg:pt-12 xl:mt-6">
                            <div className="lc-block mb-6">
                                <div>
                                    <h1 className="font-bold text-4xl sm:text-5xl lg:text-6xl">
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
                                    </h1>
                                </div>
                            </div>

                            <div className="lc-block mb-12">
                                <div>
                                    <p>
                                        {param.loading ?
                                            <Skeleton />
                                            :
                                            <>
                                                <EditMode.Text
                                                    name="HERO_RESUME"
                                                    value={param.variables["HERO_RESUME"]}
                                                    isEditing={param.isEditing}
                                                />
                                            </>
                                        }
                                    </p>
                                </div>
                            </div>

                            <div className="lc-block mb-12">
                                <EditMode.Btn
                                    name="HERO_BECOME_A_SELLER"
                                    value={param.variables["HERO_BECOME_A_SELLER"]}
                                    variant="primary"
                                    size="lg"
                                    className="px-6 md:mr-2"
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

                            <div className="lc-block">
                                <div>
                                    <p className="font-bold">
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
                        </div>
                    </div>
                </div>
            </div>
        </>
    );
}