import { InputHTMLAttributes } from "react";

interface AuthFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, "onChange" | "value"> {
    id: string;
    label: string;
    value: string;
    onChange: (value: string) => void;
    /** Translated validation message; renders the field in error state. */
    error?: string | null;
    hint?: string;
}

/** Labeled text input with inline error, used by the account screens. */
export default function AuthField({ id, label, value, onChange, error, hint, className, ...rest }: AuthFieldProps) {
    const describedBy = error ? `${id}-error` : hint ? `${id}-hint` : undefined;
    return (
        <div className={className}>
            <label
                htmlFor={id}
                className="block text-xs font-semibold uppercase tracking-wider text-graphite-500 mb-1.5"
            >
                {label}
            </label>
            <input
                id={id}
                value={value}
                onChange={(e) => onChange(e.target.value)}
                aria-invalid={error ? true : undefined}
                aria-describedby={describedBy}
                className={
                    "block w-full h-12 px-3.5 rounded-md border bg-white text-graphite-900 " +
                    "placeholder:text-graphite-400 focus:outline-none transition-colors duration-fast " +
                    "disabled:bg-neutral-100 disabled:text-graphite-500 disabled:cursor-not-allowed " +
                    (error
                        ? "border-red-500 focus:ring-3 focus:ring-red-500/20"
                        : "border-neutral-300 hover:border-graphite-400 focus:border-orange-500 focus:ring-3 focus:ring-orange-500/20")
                }
                {...rest}
            />
            {error ? (
                <p id={`${id}-error`} role="alert" className="mt-1.5 text-xs font-medium text-red-600">
                    {error}
                </p>
            ) : hint ? (
                <p id={`${id}-hint`} className="mt-1.5 text-xs text-graphite-500">
                    {hint}
                </p>
            ) : null}
        </div>
    );
}

export const authPrimaryButton =
    "cta-primary inline-flex items-center justify-center w-full h-12 px-5 rounded-md " +
    "bg-orange-500 hover:bg-orange-600 text-white font-semibold shadow-glow-md " +
    "transition-colors duration-fast disabled:opacity-60 disabled:cursor-not-allowed";

export const authLink =
    "font-semibold text-orange-700 hover:text-orange-600 transition-colors duration-fast";
