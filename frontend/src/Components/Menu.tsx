import React, { useContext, useEffect, useState } from 'react';
import { Button } from './ui/button';
import { Navbar, NavbarBrand, NavbarToggle, NavbarCollapse, NavLink } from './ui/navbar';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from './ui/dropdown-menu';
import { Link, useNavigate } from 'react-router-dom';
import AuthContext from '../Contexts/Auth/AuthContext';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faBox, faBuilding, faCancel, faCircleUser, faClose, faCog, faDollar, faFileWord, faHome, faLock, faPencil, faSearch, faSignInAlt, faUser, faUserCog, faUserGear, faUserGroup, faUserMd } from '@fortawesome/free-solid-svg-icons';
import MessageToast from './MessageToast';
import { MessageToastEnum } from '../DTO/Enum/MessageToastEnum';
import { UserRoleEnum } from '../DTO/Enum/UserRoleEnum';
import NetworkContext from '../Contexts/Network/NetworkContext';
import InvoiceContext from '../Contexts/Invoice/InvoiceContext';
import StatementSearchParam from '../DTO/Domain/StatementSearchParam';
import { useTranslation } from 'react-i18next';
import { MenuLanguage, navDropdownTriggerClass } from './Functions';


export default function Menu() {

  const [showMessage, setShowMessage] = useState<boolean>(false);
  const [messageText, setMessageText] = useState<string>("");

  const { t } = useTranslation();

  const throwError = (message: string) => {
    setMessageText(message);
    setShowMessage(true);
  };

  const showRoleText = (role: UserRoleEnum) => {
    switch (role) {
      case UserRoleEnum.NoRole:
        return (
          <span>
            <FontAwesomeIcon icon={faCancel} fixedWidth />&nbsp;{t("no_role")}
          </span>
        );
      case UserRoleEnum.User:
        return (
          <span>
            <FontAwesomeIcon icon={faUser} fixedWidth />&nbsp;{t("user")}
          </span>
        );
      case UserRoleEnum.Seller:
        return (
          <span>
            <FontAwesomeIcon icon={faUserMd} fixedWidth />&nbsp;{t("seller")}
          </span>
        );
      case UserRoleEnum.NetworkManager:
        return (
          <span>
            <FontAwesomeIcon icon={faUserGroup} fixedWidth />&nbsp;{t("network_manager")}
          </span>
        );
      case UserRoleEnum.Administrator:
        return (
          <span>
            <FontAwesomeIcon icon={faUserGear} fixedWidth />&nbsp;{t("administrator")}
          </span>
        );
      default:
        return null;
    }
  };

  let navigate = useNavigate();

  const authContext = useContext(AuthContext);
  const networkContext = useContext(NetworkContext);
  const invoiceContext = useContext(InvoiceContext);

  useEffect(() => {
    if (!authContext.loading && authContext.sessionInfo) {
      networkContext.listByUser().then((ret) => {
        if (!ret.sucesso) {
          throwError(ret.mensagemErro);
        }
      });
    }
  }, [authContext.loading]);
  return (
    <>
      <MessageToast
        dialog={MessageToastEnum.Error}
        showMessage={showMessage}
        messageText={messageText}
        onClose={() => setShowMessage(false)}
      ></MessageToast>
      <Navbar expand="lg">
          <NavbarBrand asChild><Link to="/">
            <img src={import.meta.env.BASE_URL + 'logo.png'} alt="MonexUp" className="h-8" />
          </Link></NavbarBrand>
          <NavbarToggle />
          <NavbarCollapse>
            <div className="flex flex-col gap-1 lg:mr-auto lg:flex-row lg:items-center"> {/* Apply t() to link texts */}
              <NavLink asChild><Link to="/"><FontAwesomeIcon icon={faHome} fixedWidth /> {t('home')}</Link></NavLink>
              {!authContext.sessionInfo &&
                <NavLink asChild><Link to="/new-seller"><FontAwesomeIcon icon={faUser} fixedWidth /> {t('be_a_representative')}</Link></NavLink>
              }
              <NavLink asChild><Link to="/network"><FontAwesomeIcon icon={faBuilding} fixedWidth /> {t('create_your_network')}</Link></NavLink>
              {authContext.sessionInfo && networkContext.currentRole >= UserRoleEnum.Seller &&
                <DropdownMenu>
<DropdownMenuTrigger className={navDropdownTriggerClass}>{
                  <>
                    <FontAwesomeIcon icon={faUserGroup} />&nbsp;{t('my_network')}
                  </>
                }</DropdownMenuTrigger>
<DropdownMenuContent align="end">
                  {networkContext.currentRole === UserRoleEnum.NetworkManager &&
                    <>
                      <DropdownMenuLabel className="normal-case tracking-normal">{t('network_manager')}</DropdownMenuLabel> {/* Or a more generic "Network" key */}
                      <DropdownMenuItem onSelect={() => {
                        navigate("/admin/network");
                      }}><FontAwesomeIcon icon={faCog} fixedWidth />&nbsp;{t('preferences')}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => {
                        navigate("/admin/team-structure");
                      }}><FontAwesomeIcon icon={faUserCog} fixedWidth />&nbsp;{t('team_structure')}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => {
                        navigate("/admin/teams");
                      }}><FontAwesomeIcon icon={faUserGroup} fixedWidth />&nbsp;{t('teams')}</DropdownMenuItem>
                      <DropdownMenuSeparator />
                    </>
                  }
                  {networkContext.currentRole >= UserRoleEnum.Seller &&
                    <>
                      <DropdownMenuLabel className="normal-case tracking-normal">{t('finances')}</DropdownMenuLabel>
                      <DropdownMenuItem onSelect={() => {
                        navigate("/admin/orders");
                      }}><FontAwesomeIcon icon={faFileWord} fixedWidth />&nbsp;{t('orders')}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => {
                        navigate("/admin/products");
                      }}><FontAwesomeIcon icon={faBox} fixedWidth />&nbsp;{t('products.title')}</DropdownMenuItem>
                    </>
                  }
                </DropdownMenuContent>
</DropdownMenu>
              }
            </div>
          

            <div className="flex flex-col gap-1 lg:ml-auto lg:flex-row lg:items-center lg:justify-end">
              {authContext.sessionInfo &&
                <>
                  {networkContext.userNetworks && networkContext.userNetworks.length > 0 &&
                    <DropdownMenu>
<DropdownMenuTrigger className={navDropdownTriggerClass}>{
                      <>
                        {networkContext.userNetwork ?
                          <>
                            <FontAwesomeIcon icon={faUserGroup} />&nbsp;{networkContext.userNetwork?.network.name}
                          </>
                          :
                          <>
                            <FontAwesomeIcon icon={faCancel} />&nbsp;{t('no_network_selected')}
                          </>
                        }
                      </>
                    }</DropdownMenuTrigger>
<DropdownMenuContent align="end"> {/* Use t() for texts */}
                      <DropdownMenuLabel className="normal-case tracking-normal">{t('select_network_to_connect')}</DropdownMenuLabel>
                      <DropdownMenuSeparator />
                      {networkContext.userNetworks.map((network) => {
                        return (
                          <DropdownMenuItem onSelect={() => {
                            networkContext.setUserNetwork(network);
                            navigate("/admin/dashboard");
                          }}><FontAwesomeIcon icon={faUserGroup} />&nbsp;{network.network.name}</DropdownMenuItem>
                        )
                      })}
                      <DropdownMenuSeparator />
                      <DropdownMenuItem onSelect={() => {
                        navigate("/network/search"); // This text also needs translation
                      }}><FontAwesomeIcon icon={faSearch} />&nbsp;{t('search_for_a_network')}</DropdownMenuItem>
                    </DropdownMenuContent>
</DropdownMenu>
                  }
                  <DropdownMenu>
<DropdownMenuTrigger className={navDropdownTriggerClass}>{showRoleText(networkContext.currentRole)}</DropdownMenuTrigger>
<DropdownMenuContent align="end">
                    <DropdownMenuLabel className="normal-case tracking-normal">{t('role_description')}</DropdownMenuLabel>
                    <DropdownMenuSeparator />
                    {networkContext.userNetwork?.role >= UserRoleEnum.User &&
                      <DropdownMenuItem onSelect={() => {
                        networkContext.setCurrentRole(UserRoleEnum.User);
                        navigate("/admin/dashboard");
                      }}>{showRoleText(UserRoleEnum.User)}</DropdownMenuItem>
                    }
                    {networkContext.userNetwork?.role >= UserRoleEnum.Seller &&
                      <DropdownMenuItem onSelect={async () => {
                        networkContext.setCurrentRole(UserRoleEnum.Seller);
                        var retBal = await invoiceContext.getBalance();
                        if (!retBal.sucesso) {
                          throwError(retBal.mensagemErro);
                        }
                        var retABal = await invoiceContext.getAvailableBalance();
                        if (!retABal.sucesso) {
                          throwError(retBal.mensagemErro);
                        }
                        let param: StatementSearchParam;
                        param = {
                          ...param,
                          userId: networkContext.userNetwork.userId,
                          pageNum: 1
                        };
                        var ret = await invoiceContext.searchStatement(param);
                        if (!ret.sucesso) {
                          throwError(ret.mensagemErro);
                        }
                        navigate("/admin/dashboard");
                      }}>{showRoleText(UserRoleEnum.Seller)}</DropdownMenuItem>
                    }
                    {networkContext.userNetwork?.role >= UserRoleEnum.NetworkManager &&
                      <DropdownMenuItem onSelect={async () => {
                        networkContext.setCurrentRole(UserRoleEnum.NetworkManager);
                        var retBal = await invoiceContext.getBalance(networkContext.userNetwork.networkId);
                        if (!retBal.sucesso) {
                          throwError(retBal.mensagemErro);
                        }

                        let param: StatementSearchParam;
                        param = {
                          ...param,
                          networkId: networkContext.userNetwork.networkId,
                          pageNum: 1
                        };
                        var ret = await invoiceContext.searchStatement(param);
                        if (!ret.sucesso) {
                          throwError(ret.mensagemErro);
                        }

                        navigate("/admin/dashboard");
                      }}>{showRoleText(UserRoleEnum.NetworkManager)}</DropdownMenuItem>
                    }
                    {networkContext.userNetwork?.role >= UserRoleEnum.Administrator &&
                      <DropdownMenuItem onSelect={() => {
                        networkContext.setCurrentRole(UserRoleEnum.Administrator);
                        navigate("/admin/dashboard");
                      }}>{showRoleText(UserRoleEnum.Administrator)}</DropdownMenuItem>
                    }
                  </DropdownMenuContent>
</DropdownMenu>
                </>
              }
              <MenuLanguage />
              {
                authContext.sessionInfo ?
                  <DropdownMenu>
<DropdownMenuTrigger className={navDropdownTriggerClass}>{
                    <>
                      <FontAwesomeIcon icon={faCircleUser} />&nbsp;
                      <span>{authContext.sessionInfo.name}</span>
                    </>
                  }</DropdownMenuTrigger>
<DropdownMenuContent align="end">
                    <DropdownMenuItem onSelect={async () => {
                      navigate("/admin/edit-account");
                    }}><FontAwesomeIcon icon={faPencil} fixedWidth /> {t('edit_account')}</DropdownMenuItem>
                    <DropdownMenuItem onSelect={async () => {
                      navigate("/account/change-password");
                    }}><FontAwesomeIcon icon={faLock} fixedWidth /> {t('change_password')}</DropdownMenuItem>
                    <DropdownMenuSeparator />
                    <DropdownMenuItem onSelect={async () => {
                      let ret = authContext.logout();
                      if (!ret.sucesso) {
                        throwError(ret.mensagemErro);
                      }
                      navigate(0);
                    }}><FontAwesomeIcon icon={faClose} fixedWidth /> {t('logout')}</DropdownMenuItem>
                  </DropdownMenuContent>
</DropdownMenu>
                  :
                  <>
                    <div>
                      <Button onClick={async () => {
                        navigate("/account/login");
                      }}>
                        <FontAwesomeIcon icon={faSignInAlt} fixedWidth /> {t('sign_in')}
                      </Button>
                    </div>
                  </>
              }
            </div>
          </NavbarCollapse>
      </Navbar>
    </>
  );
}
