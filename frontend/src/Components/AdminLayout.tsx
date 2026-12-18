import AdminSidebar from "./AdminSidebar";
import HomeHeader from "../Pages/HomePage/Header";
import { useSidebarCollapsed } from "../Hooks/useSidebarCollapsed";

interface AdminLayoutProps {
  children: React.ReactNode;
}

/**
 * AdminLayout — shell for the `/admin/**` routes that own a sidebar
 * (same pattern as the Viralt panel).
 *
 * - `<AdminSidebar />` is `fixed inset-y-0 left-0`, full viewport height; its
 *   top strip (same height as the header) carries the brand logo and its
 *   footer carries the collapse toggle.
 * - The content column gets `padding-left` equal to the sidebar width
 *   (`pl-16` collapsed / `pl-[260px]` expanded) with the same width
 *   transition, and hosts the sticky `<HomeHeader hideBrand />` (so the
 *   header starts after the sidebar and renders no logo) plus the page.
 * - Collapsed state lives in `useSidebarCollapsed` (persisted in localStorage).
 */
export default function AdminLayout({ children }: AdminLayoutProps) {
  const { collapsed, toggle } = useSidebarCollapsed();

  return (
    <div className="min-h-screen bg-mnx-neutral-50">
      <AdminSidebar collapsed={collapsed} onToggle={toggle} />
      <div
        className={[
          "min-h-screen min-w-0 transition-[padding] duration-normal ease-standard motion-reduce:transition-none",
          collapsed ? "pl-16" : "pl-[260px]",
        ].join(" ")}
      >
        <HomeHeader hideBrand />
        {children}
      </div>
    </div>
  );
}
