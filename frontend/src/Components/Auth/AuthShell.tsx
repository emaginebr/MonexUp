import { ReactNode } from "react";
import Footer from "../../Pages/HomePage/Footer";

interface AuthShellProps {
    /** id of the heading that labels the page (`aria-labelledby`). */
    headingId: string;
    eyebrow: string;
    title: string;
    subtitle?: string;
    children: ReactNode;
    /** Content under the card body, separated by a hairline (links, etc.). */
    footer?: ReactNode;
}

/**
 * AuthShell — dark mesh surface + white card shared by login, signup,
 * recovery and reset screens. Pure Tailwind + the existing `bg-mesh-auth`,
 * `auth-grid` and `auth-card` atoms from `styles/globals.css`.
 */
export default function AuthShell({ headingId, eyebrow, title, subtitle, children, footer }: AuthShellProps) {
    return (
        <>
            <main
                className="mnx-surface-dark relative overflow-hidden bg-mesh-auth"
                aria-labelledby={headingId}
            >
                <div className="auth-grid absolute inset-0 pointer-events-none" aria-hidden="true" />

                <div className="relative max-w-container mx-auto px-shell py-16 lg:py-24">
                    <div className="relative max-w-md mx-auto">
                        <div
                            className="absolute -inset-6 bg-orange-500/15 rounded-3xl blur-3xl pointer-events-none"
                            aria-hidden="true"
                        />
                        <article className="auth-card relative p-8 sm:p-10 animate-fade-up">
                            <header className="mb-7">
                                <p className="text-xs font-semibold uppercase tracking-[0.18em] text-orange-700">
                                    {eyebrow}
                                </p>
                                <h1
                                    id={headingId}
                                    className="mt-2 font-display text-3xl font-semibold tracking-tight text-graphite-900"
                                >
                                    {title}
                                </h1>
                                {subtitle && (
                                    <p className="mt-2 text-sm leading-relaxed text-graphite-500">{subtitle}</p>
                                )}
                            </header>

                            {children}

                            {footer && (
                                <div className="mt-6 pt-6 border-t border-neutral-200 text-center text-sm text-graphite-500">
                                    {footer}
                                </div>
                            )}
                        </article>
                    </div>
                </div>
            </main>
            <Footer />
        </>
    );
}
