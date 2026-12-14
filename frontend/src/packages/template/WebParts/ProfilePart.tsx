import { FontAwesomeIcon } from "@fortawesome/react-fontawesome";
import { faUserCircle } from '@fortawesome/free-solid-svg-icons';
import { faWhatsapp } from "@fortawesome/free-brands-svg-icons";
import { formatPhoneNumber, showProfile } from "../../../Components/Functions";
import Skeleton from "react-loading-skeleton";
import UserInfo from "../../../DTO/Domain/UserInfo";
import UserNetworkInfo from "../../../DTO/Domain/UserNetworkInfo";
import EditMode from "../Components/EditMode";
import { StringDictionary } from "../../../Components/StringDictionary";
import { useTranslation } from "react-i18next";

interface IProfilePartParam {
    loading: boolean;
    user?: UserInfo;
    userNetwork?: UserNetworkInfo;
    isEditing: boolean,
    variables: StringDictionary
};

export default function ProfilePart(param: IProfilePartParam) {

  const { t } = useTranslation();

    return (
        <>
            <div className="relative">
                <div style={{ position: "absolute", top: "0px", width: "100%" }}>
                    <div className="mx-auto w-full max-w-7xl px-4 text-right">
                        <h1 className="mt-6 text-4xl font-medium text-white" style={{ textShadow: "2px 2px 5px rgba(0, 0, 0, 0.7)" }}>
                            {param.loading ?
                                <Skeleton width={400} />
                                :
                                param.user?.phone &&
                                <>
                                    <FontAwesomeIcon icon={faWhatsapp} /> &nbsp;{formatPhoneNumber(param.user.phone)}
                                </>
                            }
                        </h1>
                    </div>
                </div>
                <div className="w-full">
                    <img alt="" style={{ maxHeight: "400px", objectFit: "cover" }} className="h-auto w-full max-w-full" src="https://images.unsplash.com/photo-1457388497438-b12745cbc24f?crop=entropy&amp;cs=tinysrgb&amp;fit=crop&amp;fm=webp&amp;ixid=M3wzNzg0fDB8MXxzZWFyY2h8NjJ8fHdvbWFuJTIwc2l0dGluZyUyMG9uJTIwZ3JhcyUyMFdhbGtpbmclMjBhcm91bmR8ZW58MHwwfHx8MTcwMzA5MTYyNXww&amp;ixlib=rb-4.0.3&amp;q=80&amp;w=1080&amp;h=768" />
                </div>
                <div className="relative mx-auto w-full max-w-7xl px-4" style={{ marginTop: "-15rem", zIndex: 500 }}>
                    <div className="flex flex-wrap">
                        <div className="w-full md:w-2/3">
                            {param.loading ?
                                <Skeleton circle={true} style={{
                                    float: "left",
                                    marginRight: "1rem",
                                    borderWidth: "5px",
                                    borderColor: "#fff",
                                    borderStyle: "solid",
                                    width: "10rem",
                                    height: "10rem"
                                }} />
                                :
                                <>
                                    {param.user?.imageUrl ?
                                        <img alt="" src={param.user.imageUrl} className="rounded-full mb-4" style={{
                                            float: "left",
                                            marginRight: "1rem",
                                            borderWidth: "5px",
                                            borderColor: "#fff",
                                            borderStyle: "solid",
                                            width: "10rem",
                                            height: "10rem"
                                        }} />
                                        :
                                        <FontAwesomeIcon icon={faUserCircle} size="10x" style={{
                                            float: "left",
                                            marginRight: "1rem",
                                            width: "10rem",
                                            height: "10rem",
                                            textShadow: "2px 2px 5px rgba(0, 0, 0, 0.7)"
                                        }} />
                                    }
                                </>
                            }
                            <h1 className="text-4xl font-light text-white sm:text-5xl" style={{
                                marginTop: "2.4rem",
                                textShadow: "2px 2px 5px rgba(0, 0, 0, 0.7)"
                            }}>{
                                    param.loading ?
                                        <Skeleton width={400} />
                                        :
                                        param.user?.name
                                }</h1>
                            {param.userNetwork &&
                                <h3 className="mt-2 text-3xl font-medium">{
                                    param.loading ?
                                        <Skeleton width={400} />
                                        :
                                        <>
                                            &nbsp;{showProfile(param.userNetwork, t)}
                                        </>
                                }</h3>
                            }
                        </div>
                    </div>
                </div>
            </div>
            <div className="relative mx-auto w-full max-w-7xl rounded bg-background p-12" style={{ marginTop: "-4rem" }}>
                <div className="flex flex-wrap">
                    <div className="w-full self-center text-center md:w-1/3">
                        <div className="lc-block border-mnx-neutral-200 lg:border-r-2">
                            <div>
                                <p className="text-4xl font-light text-muted-foreground sm:text-5xl">
                                    {param.loading ?
                                        <Skeleton />
                                        :
                                        <>
                                            <EditMode.Text
                                                name="PROFILE_SLOGAN"
                                                value={param.variables["PROFILE_SLOGAN"]}
                                                isEditing={param.isEditing}
                                            />
                                        </>
                                    }
                                </p>
                            </div>
                        </div>
                    </div>
                    <div className="w-full md:w-2/3">
                        <div className="lc-block ">
                            <div>
                                <p className="text-4xl font-light sm:text-5xl">
                                    {param.loading ?
                                        <Skeleton />
                                        :
                                        <>
                                            <EditMode.Text
                                                name="PROFILE_DESCRIPTION"
                                                value={param.variables["PROFILE_DESCRIPTION"]}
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
        </>
    );
}