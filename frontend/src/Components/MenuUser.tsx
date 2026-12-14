import React, { useContext, useEffect, useState } from 'react';
import { Button } from './ui/button';
import { Navbar, NavbarBrand, NavbarToggle, NavbarCollapse, NavLink } from './ui/navbar';
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from './ui/dropdown-menu';
import { Link, useNavigate, useParams } from 'react-router-dom';
import AuthContext from '../Contexts/Auth/AuthContext';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import { faCheckCircle, faCircle, faCircleUser, faClose, faHome, faLock, faPencil, faSignInAlt } from '@fortawesome/free-solid-svg-icons';
import MessageToast from './MessageToast';
import { MessageToastEnum } from '../DTO/Enum/MessageToastEnum';
import { Skeleton } from './ui/skeleton';
import UserContext from '../Contexts/User/UserContext';
import { TemplateContext } from '../packages/template';
import { MenuLanguage, navDropdownTriggerClass } from './Functions';
import { useTranslation } from 'react-i18next';


export default function MenuUser() {

  const [showMessage, setShowMessage] = useState<boolean>(false);
  const [messageText, setMessageText] = useState<string>("");

  const { t } = useTranslation();

  const throwError = (message: string) => {
    setMessageText(message);
    setShowMessage(true);
  };

  let navigate = useNavigate();

  let { sellerSlug } = useParams();

  const authContext = useContext(AuthContext);
  const userContext = useContext(UserContext);
  const templateContext = useContext(TemplateContext);

  useEffect(() => {
    authContext.loadUserSession();
    if (sellerSlug) {
        userContext.getBySlug(sellerSlug).then((ret) => {
            if (!ret.sucesso) {
                throwError(ret.mensagemErro);
            }
        });        
    }
  }, []);
  return (
    <>
      <MessageToast
        dialog={MessageToastEnum.Error}
        showMessage={showMessage}
        messageText={messageText}
        onClose={() => setShowMessage(false)}
      ></MessageToast>
      <Navbar expand="lg">
          <NavbarBrand asChild><Link to={"/"}>
            {userContext.loading ? <Skeleton className="h-5 w-36" /> : userContext.user?.name}
          </Link></NavbarBrand>
          <NavbarToggle />
          <NavbarCollapse>
            <div className="flex flex-col gap-1 lg:mr-auto lg:flex-row lg:items-center">
              <NavLink asChild><Link to={"/@/" + sellerSlug}><FontAwesomeIcon icon={faHome} fixedWidth /> {t('home')}</Link></NavLink>
              {/*
              <NavLink asChild><Link to={
                authContext.sessionInfo ?
                  sellerSlug ?
                    "/" + networkSlug + "/@/" + sellerSlug + "/request-access"
                    :
                    "/" + networkSlug + "/request-access"
                  :
                  sellerSlug ?
                    "/" + networkSlug + "/@/" + sellerSlug + "/new-seller"
                    :
                    "/" + networkSlug + "/new-seller"
              }><FontAwesomeIcon icon={faUser} fixedWidth /> Seja um representante</Link></NavLink>
              */}
            </div>
          

            <div className="flex flex-col gap-1 lg:ml-auto lg:flex-row lg:items-center lg:justify-end">
              {authContext.sessionInfo && authContext.sessionInfo?.userId === userContext.user?.userId &&
                <>
                  <DropdownMenu>
<DropdownMenuTrigger className={navDropdownTriggerClass}>{
                    <>
                      {templateContext.editMode ?
                        <><FontAwesomeIcon icon={faCheckCircle} />&nbsp;{t('edit_mode_on')}</>
                        :
                        <><FontAwesomeIcon icon={faCircle} />&nbsp;{t('edit_mode_off')}</>
                      }
                    </>
                  }</DropdownMenuTrigger>
<DropdownMenuContent align="end">
                    <DropdownMenuLabel className="normal-case tracking-normal">{t('role_description')}</DropdownMenuLabel>
                    <DropdownMenuSeparator />
                    <DropdownMenuItem onSelect={() => {
                      templateContext.setEditMode(true);
                    }}><FontAwesomeIcon icon={faCheckCircle} />&nbsp;{t('edit_mode_on')}</DropdownMenuItem>
                    <DropdownMenuItem onSelect={() => {
                      templateContext.setEditMode(false);
                    }}><FontAwesomeIcon icon={faCircle} />&nbsp;{t('edit_mode_off')}</DropdownMenuItem>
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
                      navigate("/@/" + sellerSlug + "/account/edit-account"); // Apply t() to texts
                    }}><FontAwesomeIcon icon={faPencil} fixedWidth /> {t('edit_account')}</DropdownMenuItem>
                    <DropdownMenuItem onSelect={async () => {
                      navigate("/@/" + sellerSlug + "/account/change-password"); // Apply t() to texts
                    }}><FontAwesomeIcon icon={faLock} fixedWidth /> {t('change_password')}</DropdownMenuItem>
                    <DropdownMenuSeparator />
                    <DropdownMenuItem onSelect={async () => {
                      let ret = authContext.logout();
                      if (!ret.sucesso) {
                        throwError(ret.mensagemErro);
                      }
                      navigate("/@/" + sellerSlug); // Apply t() to texts
                    }}><FontAwesomeIcon icon={faClose} fixedWidth /> {t('logout')}</DropdownMenuItem>
                  </DropdownMenuContent>
</DropdownMenu>
                  :
                  <>
                    <div>
                      <Button onClick={async () => {
                        navigate("/@/" + sellerSlug + "/account/login");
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
