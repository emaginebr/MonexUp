/** Form state of the seller signup / edit page (SellerAddPage). */
export default interface UserEditInfo {
    userId: number;
    name: string;
    slug: string;
    email: string;
    iddocument: string;
    phone: string;
    password: string;
    confirmPassword: string;
}
