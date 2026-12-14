import { ReactNode } from "react";

interface EmptyStateProps {
    title: string;
    message?: string;
    icon?: ReactNode;
}

export default function EmptyState({ title, message, icon }: EmptyStateProps) {
    return (
        <div className="text-center py-12">
            {icon && <div className="mb-4 text-4xl text-muted-foreground">{icon}</div>}
            <h4 className="mb-2 text-xl font-semibold">{title}</h4>
            {message && <p className="text-muted-foreground mb-0">{message}</p>}
        </div>
    );
}
