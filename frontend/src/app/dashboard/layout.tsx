"use client";

import { useState, useEffect, useRef } from "react";
import { useRouter } from "next/navigation";
import {
  LayoutDashboard,
  Users,
  Settings,
  LogOut,
  TableProperties,
  Menu,
  ChevronRight,
  ShieldCheck,
  Factory,
  Crosshair,
  CalendarDays,
  Target,
  UserRound,
  Clock,
  Activity,
} from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { apiFetch, proactiveRefresh, getTokenSecondsRemaining } from "@/lib/apiClient";

export default function DashboardLayout({ children }: { children: React.ReactNode }) {
  const [isExpanded, setIsExpanded] = useState(false);
  const [user, setUser] = useState<any>(null);
  const [sessionWarning, setSessionWarning] = useState(false);   // shows "session expiring soon" banner
  const router = useRouter();
  const pathname = usePathname();

  // Ref so the interval callback always reads the latest state
  const sessionWarningRef = useRef(false);

  // ── Auth init ────────────────────────────────────────────────────────────
  useEffect(() => {
    const token = localStorage.getItem("token");
    const userData = localStorage.getItem("user");

    if (!token) {
      router.push("/login");
      return;
    }

    if (userData) {
      try { setUser(JSON.parse(userData)); } catch {}
    }
  }, [router]);

  // ── Proactive token-refresh timer ─────────────────────────────────────────
  // Checks every 30 s. When < 90 s remain, triggers a silent refresh.
  // When < 30 s remain (and refresh already shown), warns user.
  useEffect(() => {
    if (!user) return;

    const interval = setInterval(async () => {
      const secs = getTokenSecondsRemaining();

      if (secs <= 0) {
        // Token already expired — attempt refresh immediately
        clearInterval(interval);
        const ok = await proactiveRefresh();
        if (ok) {
          const fresh = localStorage.getItem("user");
          if (fresh) try { setUser(JSON.parse(fresh)); } catch {}
          setSessionWarning(false);
          sessionWarningRef.current = false;
        }
        return;
      }

      if (secs < 90) {
        // Silently refresh before expiry
        const ok = await proactiveRefresh();
        if (ok) {
          const fresh = localStorage.getItem("user");
          if (fresh) try { setUser(JSON.parse(fresh)); } catch {}
          setSessionWarning(false);
          sessionWarningRef.current = false;
        } else {
          // Refresh failed — auto-logout happens inside proactiveRefresh
        }
        return;
      }

      if (secs < 180 && !sessionWarningRef.current) {
        setSessionWarning(true);
        sessionWarningRef.current = true;
      } else if (secs >= 180 && sessionWarningRef.current) {
        setSessionWarning(false);
        sessionWarningRef.current = false;
      }
    }, 30_000);  // every 30 s

    return () => clearInterval(interval);
  }, [user]);

  // ── Logout ────────────────────────────────────────────────────────────────
  const handleLogout = async () => {
    try {
      await apiFetch("/api/auth/logout", { method: "POST" });
    } catch {}
    localStorage.removeItem("token");
    localStorage.removeItem("user");
    router.push("/login");
  };

  if (!user) return null;

  // ── Nav items ──────────────────────────────────────────────────────────────
  const menuItems = [
    { icon: LayoutDashboard, label: "Overview",  href: "/dashboard" },
    ...(user?.userRoleId !== 3 ? [
      { icon: Target,       label: "Guns",            href: "/dashboard/guns" },
      { icon: UserRound,    label: "Owners",          href: "/dashboard/owners" },
      { icon: Crosshair,    label: "Gun Types",       href: "/dashboard/guntypes" },
      { icon: Factory,      label: "Manufacturers",   href: "/dashboard/manufacturers" },
      { icon: Settings,     label: "Calibers",        href: "/dashboard/calibers" },
      { icon: CalendarDays, label: "Production Years",href: "/dashboard/productionyears" },
      { icon: Users,        label: "Users",           href: "/dashboard/tables" },
      { icon: Activity,     label: "Activity Logs",   href: "/dashboard/logs" },
    ] : []),
    { icon: ShieldCheck,  label: "Assigned Guns",  href: "/dashboard/assignedguns" },
    { icon: Settings, label: "Settings", href: "/dashboard/settings" },
  ];

  return (
    <div className="flex h-screen bg-gray-50 dark:bg-zinc-950 overflow-hidden font-sans">

      {/* Session expiry warning banner */}
      {sessionWarning && (
        <div className="fixed top-0 inset-x-0 z-50 bg-amber-500 text-black text-xs font-bold text-center py-1.5 flex items-center justify-center gap-2 animate-fade-in shadow-md">
          <Clock size={13} />
          Session expiring soon — refreshing automatically…
        </div>
      )}

      {/* Sidebar Overlay (Mobile) */}
      <div
        className={`fixed inset-0 bg-black/50 z-20 md:hidden transition-opacity duration-300 ${isExpanded ? "opacity-100 block" : "opacity-0 hidden"}`}
        onClick={() => setIsExpanded(false)}
      />

      {/* Sidebar */}
      <aside
        className={`
          fixed md:relative z-30 h-full flex flex-col justify-between
          bg-white dark:bg-zinc-900 border-r border-gray-200 dark:border-white/5
          transition-all duration-300 ease-in-out shadow-lg shadow-black/5
          ${isExpanded ? "w-64" : "w-18 md:w-20 -translate-x-full md:translate-x-0"}
        `}
        onMouseEnter={() => window.innerWidth >= 768 && setIsExpanded(true)}
        onMouseLeave={() => window.innerWidth >= 768 && setIsExpanded(false)}
      >
        <div className="flex flex-col flex-1 min-h-0">
          {/* Header */}
          <div className="h-16 flex-shrink-0 flex items-center justify-center border-b border-gray-100 dark:border-white/5 px-2 bg-black/40">
            <div className={`flex items-center w-full text-green-500 p-2 overflow-hidden transition-all duration-300 ${isExpanded ? "justify-start px-4" : "justify-center"}`}>
              <ShieldCheck className="flex-shrink-0" size={24} />
              <span className={`ml-3 font-heading text-2xl tracking-widest uppercase transition-all duration-300 ${isExpanded ? "opacity-100 w-auto" : "opacity-0 w-0"}`}>
                ARMORY COMMAND
              </span>
            </div>
          </div>

          {/* Nav Items — scrollable */}
          <nav className="flex-1 overflow-y-auto p-3 space-y-1 scrollbar-thin scrollbar-thumb-zinc-700 scrollbar-track-transparent">
            {menuItems.map((item) => {
              const isActive = pathname === item.href;
              const Icon = item.icon;
              return (
                <Link
                  key={item.href}
                  href={item.href}
                  className={`
                    flex items-center w-full p-3 rounded-xl transition-all duration-200 group relative
                    ${isActive
                      ? "bg-green-600 text-white shadow-md shadow-green-600/20"
                      : "text-gray-600 dark:text-gray-400 hover:bg-gray-100 dark:hover:bg-zinc-800/50 hover:text-gray-900 dark:hover:text-gray-100"}
                  `}
                >
                  <Icon size={20} className={`flex-shrink-0 transition-transform ${isActive ? "" : "group-hover:scale-110"}`} />
                  <span className={`ml-4 font-medium whitespace-nowrap transition-all duration-300 ${isExpanded ? "opacity-100 w-auto" : "opacity-0 w-0 hidden md:block"}`}>
                    {item.label}
                  </span>
                  {isExpanded && isActive && (
                    <ChevronRight size={16} className="absolute right-4 opacity-50" />
                  )}
                  {!isExpanded && (
                    <div className="absolute left-14 bg-gray-900 text-white text-xs px-2 py-1 rounded opacity-0 invisible group-hover:opacity-100 group-hover:visible transition-all whitespace-nowrap md:block hidden z-50">
                      {item.label}
                    </div>
                  )}
                </Link>
              );
            })}
          </nav>
        </div>

        {/* Footer: user info + logout */}
        <div className="p-3 border-t border-gray-100 dark:border-white/5 mb-2">
          <div className={`mb-3 px-3 py-2 rounded-lg bg-gray-50 dark:bg-zinc-800/30 flex items-center overflow-hidden transition-all duration-300 ${isExpanded ? "justify-start" : "justify-center"}`}>
            <div className="w-8 h-8 rounded-full bg-green-200 dark:bg-green-900 flex items-center justify-center text-green-700 dark:text-green-300 font-bold flex-shrink-0">
              {user.username?.charAt(0).toUpperCase()}
            </div>
            <div className={`ml-3 flex flex-col whitespace-nowrap transition-all duration-300 ${isExpanded ? "opacity-100 w-auto" : "opacity-0 w-0 hidden md:block"}`}>
              <span className="text-sm font-bold text-gray-900 dark:text-gray-100">{user.username}</span>
              <span className="text-xs text-gray-500 dark:text-gray-500">
                {user.userRoleId === 1 ? "Administrator" : user.userRoleId === 2 ? "Staff" : "User"}
              </span>
            </div>
          </div>

          <button
            onClick={handleLogout}
            className={`
              flex items-center w-full p-3 rounded-xl transition-all duration-200 group text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-500/10
              ${isExpanded ? "justify-start" : "justify-center"}
            `}
          >
            <LogOut size={20} className="flex-shrink-0" />
            <span className={`ml-4 font-medium whitespace-nowrap transition-all duration-300 ${isExpanded ? "opacity-100 w-auto" : "opacity-0 w-0 hidden md:block"}`}>
              Logout
            </span>
          </button>
        </div>
      </aside>

      {/* Main Content */}
      <div className={`flex-1 flex flex-col overflow-hidden min-w-0 ${sessionWarning ? "mt-7" : ""}`}>

        {/* Mobile Header */}
        <header className="h-16 md:hidden flex items-center px-4 bg-white dark:bg-zinc-900 border-b border-gray-200 dark:border-white/5">
          <button
            onClick={() => setIsExpanded(!isExpanded)}
            className="p-2 rounded-lg bg-gray-100 dark:bg-zinc-800 text-gray-600 dark:text-gray-300 hover:bg-gray-200 dark:hover:bg-zinc-700 transition"
          >
            <Menu size={20} />
          </button>
          <span className="ml-4 font-bold text-lg text-gray-900 dark:text-white">Dashboard</span>
        </header>

        {/* Page Content */}
        <main className="flex-1 overflow-x-hidden overflow-y-auto bg-gray-50 dark:bg-zinc-950 p-4 md:p-8">
          <div className="max-w-7xl mx-auto w-full animate-fade-in">
            {children}
          </div>
        </main>
      </div>
    </div>
  );
}
