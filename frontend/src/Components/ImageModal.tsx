import { useContext, useRef, useState } from "react";
import { Button } from './ui/button';
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from './ui/dialog';
import ReactCrop, { Crop } from 'react-image-crop';
import 'react-image-crop/dist/ReactCrop.css';
import ImageContext from "../Contexts/Image/ImageContext";

enum ImageTypeEnum {
    User = 1,
    Network = 2,
    Product = 3
}

interface IImageModalParam {
    show: boolean,
    Image: ImageTypeEnum,
    networkId?: number,
    productId?: number,
    onClose: () => void,
    onSuccess?: (url: string) => void,
    onError?: (message: string) => void
};

function ImageModal(param: IImageModalParam) {

    const [src, setSrc] = useState<string | null>(null);
    const [crop, setCrop] = useState<Crop>({
        unit: 'px',
        width: (param.Image === ImageTypeEnum.User) ? 100 : 160,
        height: (param.Image === ImageTypeEnum.User) ? 100 : 90,
        x: 25,
        y: 25
    });
    const [, setCroppedBlob] = useState<Blob | null>(null);
    const imageRef = useRef<HTMLImageElement | null>(null);

    const imageContext = useContext(ImageContext);

    const onSelectFile = (e: React.ChangeEvent<HTMLInputElement>) => {
        if (e.target.files && e.target.files.length > 0) {
            const reader = new FileReader();
            reader.addEventListener('load', () => setSrc(reader.result as string));
            reader.readAsDataURL(e.target.files[0]);
        }
    };

    const onImageLoaded = (e: any) => {
        imageRef.current = e.currentTarget;
    };

    const getCroppedImg = async () => {
        if (!imageRef.current || !crop.width || !crop.height) return;

        const canvas = document.createElement('canvas');
        const scaleX = imageRef.current.naturalWidth / imageRef.current.width;
        const scaleY = imageRef.current.naturalHeight / imageRef.current.height;

        canvas.width = crop.width;
        canvas.height = crop.height;

        const ctx = canvas.getContext('2d');
        if (!ctx) return;

        ctx.drawImage(
            imageRef.current,
            crop.x * scaleX,
            crop.y * scaleY,
            crop.width * scaleX,
            crop.height * scaleY,
            0,
            0,
            crop.width,
            crop.height
        );

        return new Promise<Blob>((resolve) => {
            canvas.toBlob((blob) => {
                if (blob) {
                    setCroppedBlob(blob);
                    resolve(blob);
                }
            }, 'image/jpeg');
        });
    };

    const uploadImage = async () => {
        const blob = await getCroppedImg();
        if (!blob) return;

        /*
        const formData = new FormData();
        formData.append('file', blob, 'cropped.jpg');
        formData.append("networkId", "0");
        */

        switch (param.Image) {
            case ImageTypeEnum.Network:
                var retNetwork = await imageContext.uploadImageNetwork(param.networkId, blob);
                if (retNetwork.sucesso) {
                    if (param.onSuccess) {
                        param.onSuccess(retNetwork.url);
                    }
                }
                else {
                    if (param.onError) param.onError(retNetwork.mensagemErro);
                    return;
                }
                break;
            case ImageTypeEnum.Product:
                var retProduct = await imageContext.uploadImageProduct(param.productId, blob);
                if (retProduct.sucesso) {
                    if (param.onSuccess) {
                        param.onSuccess(retProduct.url);
                    }
                }
                else {
                    if (param.onError) param.onError(retProduct.mensagemErro);
                    return;
                }
                break;
        }
    };


    return (
        <Dialog open={param.show} onOpenChange={(open) => { if (!open) param.onClose(); }}>
            <DialogContent size="lg" aria-describedby={undefined}>
                <DialogHeader>
                    <DialogTitle>Upload Image</DialogTitle>
                </DialogHeader>
                <div className="max-w-full overflow-auto">
                    <input
                        type="file"
                        accept="image/*"
                        onChange={onSelectFile}
                        className="block w-full text-sm text-foreground file:mr-3 file:rounded-md file:border-0 file:bg-secondary file:px-3 file:py-2 file:text-sm file:font-medium file:text-secondary-foreground hover:file:bg-graphite-100"
                    />
                    {src && (
                        <ReactCrop
                            crop={crop}
                            aspect={(param.Image === ImageTypeEnum.User) ? 1 : null}
                            onChange={(newCrop) => setCrop(newCrop)}
                        >
                            <img src={src} onLoad={onImageLoaded} alt="" />
                        </ReactCrop>
                    )}
                </div>
                <DialogFooter>
                    <Button variant="secondary" onClick={param.onClose}>
                        Close
                    </Button>
                    <Button
                        disabled={imageContext.loading}
                        onClick={async (e) => {
                            e.preventDefault();
                            await uploadImage();
                            param.onClose();
                        }}>
                        {imageContext.loading ? "Saving..." : "Upload Photo"}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}

export { ImageModal, ImageTypeEnum };