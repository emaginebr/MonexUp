import { useEffect, useRef } from 'react';
import { toast } from 'sonner';
import { useTranslation } from 'react-i18next';
import { MessageToastEnum } from '../DTO/Enum/MessageToastEnum';
import { Button } from './ui/button';

/**
 * MessageToast — fachada declarativa sobre o `sonner` (o `<Toaster />` fica em App.tsx).
 * Mantem a API historica: ao `showMessage` virar true dispara o toast; `onClose`
 * e chamado quando o toast e dispensado (fechar/timeout/Yes/No).
 */
interface IMessageToastParam {
  dialog: MessageToastEnum;
  showMessage: boolean;
  messageText: string;
  onClose: () => void;
  onYes?: () => void;
  onNo?: () => void;
}

const AUTO_CLOSE_MS = 10000;

export default function MessageToast(param: IMessageToastParam): null {
  const { t } = useTranslation();
  const paramRef = useRef(param);
  paramRef.current = param;

  useEffect(() => {
    if (!param.showMessage) {
      return;
    }
    const { dialog, messageText } = paramRef.current;
    let active = true;
    const handleClose = () => {
      if (active) {
        paramRef.current.onClose();
      }
    };
    let id: string | number;

    if (dialog === MessageToastEnum.Confirmation) {
      id = toast(messageText, {
        duration: Infinity,
        onDismiss: handleClose,
        onAutoClose: handleClose,
        action: (
          <div className="flex gap-2">
            <Button
              size="sm"
              className="h-8 px-3"
              onClick={() => {
                paramRef.current.onYes?.();
                toast.dismiss(id);
              }}
            >
              {t('toast_yes')}
            </Button>
            <Button
              size="sm"
              variant="outline"
              className="h-8 px-3"
              onClick={() => {
                paramRef.current.onNo?.();
                toast.dismiss(id);
              }}
            >
              {t('toast_no')}
            </Button>
          </div>
        ),
      });
      return () => {
        active = false;
        toast.dismiss(id);
      };
    }

    const options = { duration: AUTO_CLOSE_MS, onDismiss: handleClose, onAutoClose: handleClose };
    switch (dialog) {
      case MessageToastEnum.Error:
        id = toast.error(messageText, options);
        break;
      case MessageToastEnum.Success:
        id = toast.success(messageText, options);
        break;
      default:
        id = toast.info(messageText, options);
        break;
    }
    return () => {
      active = false;
      toast.dismiss(id);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [param.showMessage, param.messageText, param.dialog]);

  return null;
}
