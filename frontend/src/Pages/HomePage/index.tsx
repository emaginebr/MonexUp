import { useContext, useEffect, useState } from "react";
import Hero from "./Hero";
import Footer from "./Footer";
import Features from "./Features";
import Pricing from "./Pricing";
import NetworkPart from "./NetworkPart";
import NetworkContext from "../../Contexts/Network/NetworkContext";
import MessageToast from "../../Components/MessageToast";
import { MessageToastEnum } from "../../DTO/Enum/MessageToastEnum";

/**
 * HomePage — composes the redesigned marketing surface.
 *
 * Section order (per `docs/design/home-redesign.html`):
 *   Header (sticky navbar, dark)
 *   Hero (dark, mesh gradient, headline + dashboard mock)
 *   angular divider (dark → light)
 *   Features (light)
 *   NetworkPart (light)  ← consumes NetworkContext
 *   Pricing (light)
 *   angular divider (light → dark)
 *   Footer (dark)
 */
export default function HomePage() {
  const networkContext = useContext(NetworkContext);

  const [showMessage, setShowMessage] = useState<boolean>(false);
  const [messageText, setMessageText] = useState<string>("");

  const throwError = (message: string) => {
    setMessageText(message);
    setShowMessage(true);
  };

  useEffect(() => {
    // The "top partners" widget is no longer fed: the MonexUp API has no
    // public user-listing endpoint, so only networks are loaded here.
    networkContext.listAll().then((ret) => {
      if (!ret.sucesso) {
        throwError(ret.mensagemErro);
      }
    });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <>
      <MessageToast
        dialog={MessageToastEnum.Error}
        showMessage={showMessage}
        messageText={messageText}
        onClose={() => setShowMessage(false)}
      />
      <Hero />
      <div className="angular-divider" aria-hidden="true" />
      <Features />
      <NetworkPart
        loading={networkContext.loading}
        networks={networkContext.networks}
      />
      <Pricing />
      <div className="angular-divider angular-divider--up" aria-hidden="true" />
      <Footer />
    </>
  );
}
