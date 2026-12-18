import { useCallback, useEffect, useState } from "react";

/**
 * useSidebarCollapsed — collapsed/expanded state of the admin sidebar.
 *
 * Owned by `AdminLayout`, which passes it to `AdminSidebar` (width) and uses
 * it for the content column's left padding, so both always agree.
 *
 * Initial value: the persisted choice in localStorage (`"1"` = collapsed),
 * otherwise collapsed on narrow viewports (`max-width: 1023.98px`) and
 * expanded on desktop. Every change is persisted.
 */
export const SIDEBAR_COLLAPSED_STORAGE_KEY = "mnx.adminSidebar.collapsed";

export interface SidebarCollapsedState {
  collapsed: boolean;
  toggle: () => void;
}

const readInitialCollapsed = (): boolean => {
  if (typeof window === "undefined") return false;
  try {
    const stored = window.localStorage.getItem(SIDEBAR_COLLAPSED_STORAGE_KEY);
    if (stored !== null) return stored === "1";
  } catch (error) {
    console.warn("useSidebarCollapsed: could not read the persisted sidebar state", error);
  }
  return window.matchMedia("(max-width: 1023.98px)").matches;
};

export function useSidebarCollapsed(): SidebarCollapsedState {
  const [collapsed, setCollapsed] = useState<boolean>(readInitialCollapsed);

  useEffect(() => {
    try {
      window.localStorage.setItem(SIDEBAR_COLLAPSED_STORAGE_KEY, collapsed ? "1" : "0");
    } catch (error) {
      console.warn("useSidebarCollapsed: could not persist the sidebar state", error);
    }
  }, [collapsed]);

  const toggle = useCallback(() => setCollapsed((current) => !current), []);

  return { collapsed, toggle };
}

export default useSidebarCollapsed;
