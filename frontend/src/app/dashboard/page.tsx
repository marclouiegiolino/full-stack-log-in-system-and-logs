"use client";

import {
  Activity,
  Target,
  Factory,
  Users,
  Crosshair,
  CalendarDays,
  Loader2,
  UserRound,
  RefreshCw,
  ShieldCheck,
} from "lucide-react";
import { useEffect, useState, useCallback } from "react";
import { apiFetch } from "@/lib/apiClient";

interface AssignedGun {
  owner_id: number;
  first_name: string;
  last_name: string;
  department: string;
  gun_id: number | null;
  gun_name: string;
  guntype_name: string;
  caliber_name: string;
  UserId: number | null;
  UserName: string;
  UserRoleId: number | null;
  UserRole: string;
}

export default function DashboardOverview() {
  const [counts, setCounts] = useState({
    guns: 0,
    gunTypes: 0,
    manufacturers: 0,
    calibers: 0,
    productionYears: 0,
    users: 0,
    owners: 0,
  });
  const [loading, setLoading] = useState(true);
  const [userRole, setUserRole] = useState(1);
  const [currentUserId, setCurrentUserId] = useState<number | null>(null);
  const [currentUserName, setCurrentUserName] = useState("");

  // Assigned guns state (for regular users)
  const [assignedGuns, setAssignedGuns] = useState<AssignedGun[]>([]);
  const [gunsLoading, setGunsLoading] = useState(false);

  // ── Fetch assigned guns for the logged-in user via /api/Owner/my ─────────
  const fetchAssignedGuns = useCallback(async (_userId?: number) => {
    setGunsLoading(true);
    try {
      const res = await apiFetch("/api/Owner/my");
      if (res.ok) {
        const records: AssignedGun[] = await res.json();
        // Only show records that actually have a gun assigned
        setAssignedGuns(records.filter((o) => o.gun_id != null && Number(o.gun_id) > 0));
      }
    } catch {
      setAssignedGuns([]);
    } finally {
      setGunsLoading(false);
    }
  }, []);

  // ── Fetch dashboard counts (admin/staff) ─────────────────────────────────
  useEffect(() => {
    async function fetchAllTotals() {
      const userRaw = localStorage.getItem("user");
      let uRole = 1;
      let uId: number | null = null;
      let uName = "";

      if (userRaw) {
        try {
          const parsed = JSON.parse(userRaw);
          uRole = parsed.userRoleId ?? 1;
          uId = parsed.userId ?? null;
          uName = parsed.username ?? "";
        } catch {}
      }

      setUserRole(uRole);
      setCurrentUserId(uId);
      setCurrentUserName(uName);

      // Regular users just need their assigned guns
      if (uRole === 3) {
        if (uId) fetchAssignedGuns(uId);
        setLoading(false);
        return;
      }

      try {
        const endpoints = [
          { key: "guns",            url: "/api/Guns" },
          { key: "gunTypes",        url: "/api/Guntype" },
          { key: "manufacturers",   url: "/api/Manufacturer" },
          { key: "calibers",        url: "/api/Caliber" },
          { key: "productionYears", url: "/api/ProductionYear" },
          { key: "users",           url: "/api/UserMan" },
          { key: "owners",          url: "/api/Owner" },
        ];

        const results = await Promise.all(
          endpoints.map((ep) =>
            apiFetch(ep.url)
              .then((r) => r.ok ? r.json() : [])
              .then((data) => ({ key: ep.key, count: data.length ?? data.totalCount ?? 0 }))
              .catch(() => ({ key: ep.key, count: 0 }))
          )
        );

        const newCounts: any = {};
        results.forEach((r) => { newCounts[r.key] = r.count; });
        setCounts(newCounts);
      } catch {
        console.error("Failed to load dashboard metrics");
      } finally {
        setLoading(false);
      }
    }

    fetchAllTotals();
  }, [fetchAssignedGuns]);

  // ── Stat cards (admin/staff only) ─────────────────────────────────────────
  const stats = [
    { label: "Total Guns",       value: counts.guns,            icon: Target,      color: "green" },
    { label: "Owners",           value: counts.owners,          icon: UserRound,   color: "indigo" },
    { label: "Gun Types",        value: counts.gunTypes,        icon: Crosshair,   color: "emerald" },
    { label: "Manufacturers",    value: counts.manufacturers,   icon: Factory,     color: "amber" },
    { label: "Caliber Types",    value: counts.calibers,        icon: Activity,    color: "rose" },
    { label: "Prod. Years",      value: counts.productionYears, icon: CalendarDays,color: "violet" },
    { label: "System Users",     value: counts.users,           icon: Users,       color: "sky" },
  ];

  const getColorClasses = (color: string) => {
    const map: Record<string, string> = {
      green:   "text-green-500 bg-green-50 dark:bg-green-500/10",
      indigo:  "text-indigo-500 bg-indigo-50 dark:bg-indigo-500/10",
      emerald: "text-emerald-500 bg-emerald-50 dark:bg-emerald-500/10",
      amber:   "text-amber-500 bg-amber-50 dark:bg-amber-500/10",
      rose:    "text-rose-500 bg-rose-50 dark:bg-rose-500/10",
      violet:  "text-violet-500 bg-violet-50 dark:bg-violet-500/10",
      sky:     "text-sky-500 bg-sky-50 dark:bg-sky-500/10",
    };
    return map[color] ?? map.green;
  };

  // ════════════════════════════════════════════════════════════════════════════
  // REGULAR USER VIEW (role === 3)
  // ════════════════════════════════════════════════════════════════════════════
  if (userRole === 3) {
    return (
      <div className="space-y-6 animate-fade-in">
        {/* Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
          <div>
            <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">
              My Firearms
            </h1>
            <p className="text-gray-500 dark:text-gray-400 mt-1">
              Guns currently registered and assigned to your account.
            </p>
          </div>
          <div className="flex items-center gap-3">
            {/* Identity pill */}
            <div className="hidden sm:flex items-center gap-2 px-3 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl shadow-sm">
              <div className="w-7 h-7 rounded-full bg-green-200 dark:bg-green-900 flex items-center justify-center text-green-700 dark:text-green-300 font-bold text-xs">
                {currentUserName?.charAt(0).toUpperCase()}
              </div>
              <span className="text-sm font-medium text-gray-700 dark:text-gray-300">
                {currentUserName}
              </span>
              <span className="text-xs px-2 py-0.5 rounded-full bg-emerald-100 dark:bg-emerald-500/10 text-emerald-700 dark:text-emerald-400 font-semibold">
                User
              </span>
            </div>
            <button
              onClick={() => currentUserId && fetchAssignedGuns(currentUserId)}
              className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-zinc-800 transition-colors shadow-sm"
            >
              <RefreshCw size={15} className={gunsLoading ? "animate-spin" : ""} />
              Refresh
            </button>
          </div>
        </div>

        {/* Assigned guns table */}
        <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
          <div className="overflow-x-auto min-h-[280px]">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                  {["Firearm", "Type", "Caliber", "Department", "Registration"].map((h) => (
                    <th
                      key={h}
                      className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider"
                    >
                      {h}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 dark:divide-white/5">
                {gunsLoading ? (
                  <tr>
                    <td colSpan={5} className="px-6 py-14 text-center text-gray-400">
                      <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                      Loading your firearms…
                    </td>
                  </tr>
                ) : assignedGuns.length > 0 ? (
                  assignedGuns.map((rec) => (
                    <tr
                      key={rec.owner_id}
                      className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors"
                    >
                      {/* Firearm */}
                      <td className="px-6 py-4 whitespace-nowrap">
                        <div className="flex items-center gap-3">
                          <div className="h-9 w-9 rounded-full bg-gradient-to-br from-green-100 to-green-200 dark:from-green-900/50 dark:to-green-800 flex items-center justify-center text-green-700 dark:text-green-300 border border-green-200 dark:border-green-700 flex-shrink-0">
                            <Target size={15} />
                          </div>
                          <div>
                            <div className="text-sm font-semibold text-gray-900 dark:text-white">
                              {rec.gun_name || "—"}
                            </div>
                            <div className="text-xs text-gray-400">Gun ID #{rec.gun_id}</div>
                          </div>
                        </div>
                      </td>

                      {/* Type */}
                      <td className="px-6 py-4 whitespace-nowrap">
                        <span className="text-sm text-gray-700 dark:text-gray-300 font-medium">
                          {rec.guntype_name || "—"}
                        </span>
                      </td>

                      {/* Caliber */}
                      <td className="px-6 py-4 whitespace-nowrap">
                        <span className="inline-flex px-2.5 py-1 text-xs font-semibold rounded-full bg-amber-50 text-amber-700 border border-amber-200 dark:bg-amber-500/10 dark:text-amber-400 dark:border-amber-500/20">
                          {rec.caliber_name || "—"}
                        </span>
                      </td>

                      {/* Department */}
                      <td className="px-6 py-4 whitespace-nowrap">
                        <span className="text-sm text-gray-700 dark:text-gray-300">
                          {rec.department || "—"}
                        </span>
                      </td>

                      {/* Registration ID */}
                      <td className="px-6 py-4 whitespace-nowrap">
                        <span className="text-xs font-mono text-gray-400">#{rec.owner_id}</span>
                      </td>
                    </tr>
                  ))
                ) : (
                  <tr>
                    <td colSpan={5} className="px-6 py-14 text-center">
                      <div className="flex flex-col items-center gap-2 text-gray-400">
                        <ShieldCheck size={36} className="opacity-20" />
                        <p className="text-sm">No firearms are currently assigned to your account.</p>
                        <p className="text-xs opacity-60">Contact an administrator to register a firearm.</p>
                      </div>
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          {/* Footer */}
          {!gunsLoading && (
            <div className="p-4 border-t border-gray-100 dark:border-white/5 text-sm text-gray-500 dark:text-gray-400">
              {assignedGuns.length} firearm{assignedGuns.length !== 1 ? "s" : ""} registered to your account
            </div>
          )}
        </div>
      </div>
    );
  }

  // ════════════════════════════════════════════════════════════════════════════
  // ADMIN / STAFF VIEW
  // ════════════════════════════════════════════════════════════════════════════
  return (
    <div className="space-y-6">
      <div className="flex flex-col md:flex-row items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">
            Dashboard Overview
          </h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">
            Welcome back. Here's a snapshot of your system.
          </p>
        </div>
      </div>

      {/* Stat grid */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-7 gap-4">
        {stats.map((stat, index) => {
          const Icon = stat.icon;
          return (
            <div
              key={index}
              className="p-5 rounded-2xl bg-white dark:bg-zinc-900 border border-gray-100 dark:border-white/5 shadow-sm hover:shadow-lg hover:shadow-green-500/10 transition-all duration-300 dark:shadow-none relative overflow-hidden group animate-slide-up hover:-translate-y-1 hover:scale-105"
              style={{ animationDelay: `${index * 50}ms` }}
            >
              <div className="absolute top-0 right-0 p-4 opacity-5 group-hover:opacity-10 transition-opacity">
                <Icon size={80} />
              </div>
              <div className="flex items-center justify-between pb-4">
                <h3 className="tracking-tight text-sm font-medium text-gray-500 dark:text-gray-400 whitespace-nowrap overflow-hidden text-ellipsis group-hover:whitespace-normal group-hover:overflow-visible transition-all duration-300 mr-2">
                  {stat.label}
                </h3>
                <div className={`p-2 rounded-lg ${getColorClasses(stat.color)} shadow-inner`}>
                  <Icon size={16} />
                </div>
              </div>
              <div>
                <div className="text-3xl font-bold text-gray-900 dark:text-white flex items-center">
                  {loading ? <Loader2 className="animate-spin text-gray-400" size={24} /> : stat.value}
                </div>
                <p className="text-xs mt-2 font-medium text-gray-400 dark:text-zinc-500 uppercase tracking-wider">
                  Total Records
                </p>
              </div>
            </div>
          );
        })}
      </div>

      {/* Charts row */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 mt-6">
        {/* Catalog Growth bar chart */}
        <div className="h-80 rounded-2xl bg-white dark:bg-zinc-900 border border-gray-100 dark:border-white/5 p-6 shadow-sm flex flex-col justify-between group overflow-hidden">
          <div className="flex justify-between items-center z-10">
            <h3 className="font-semibold text-gray-800 dark:text-gray-100">Catalog Growth</h3>
            <span className="text-emerald-500 text-xs font-bold bg-emerald-500/10 px-2 py-1 rounded">Active</span>
          </div>
          <div className="flex-1 w-full flex items-end gap-2 mt-4 opacity-70">
            {[40, 70, 45, 90, 65, 55, 80, 50, 60, 100, 75, 85].map((h, i) => (
              <div key={i} className="flex-1 bg-green-500/10 dark:bg-green-500/20 rounded-t-sm group-hover:bg-green-500/20 transition-colors" style={{ height: `${h}%` }}>
                <div className="w-full bg-green-500 rounded-t-sm transition-all duration-1000 origin-bottom hover:bg-green-400" style={{ height: `${h}%` }} />
              </div>
            ))}
          </div>
        </div>

        {/* System Status */}
        <div className="h-80 rounded-2xl bg-gradient-to-br from-green-500 to-violet-600 p-6 shadow-lg shadow-green-500/20 text-white relative overflow-hidden group">
          <div className="absolute top-0 right-0 -mr-20 -mt-20 w-64 h-64 rounded-full bg-white/10 blur-[50px] pointer-events-none group-hover:blur-[60px] group-hover:bg-white/20 transition-all duration-1000" />
          <div className="absolute bottom-0 left-0 -ml-20 -mb-20 w-48 h-48 rounded-full bg-black/10 blur-[40px] pointer-events-none" />
          <h3 className="font-semibold text-white text-lg tracking-tight z-10 relative">System Status</h3>
          <div className="mt-8 z-10 relative">
            {[
              { label: "API Gateway",       status: "Operational" },
              { label: "Primary Database",  status: "Connected" },
              { label: "Authentication",    status: "Secured" },
            ].map(({ label, status }) => (
              <div key={label} className="flex justify-between items-center py-4 border-b border-white/10 last:border-0 hover:bg-white/5 px-2 -mx-2 rounded transition-colors">
                <span className="text-green-100 font-medium tracking-wide">{label}</span>
                <span className="px-3 py-1 bg-emerald-400/20 text-emerald-100 border border-emerald-400/30 rounded-full text-xs font-semibold backdrop-blur-sm shadow-sm flex items-center gap-2">
                  <div className="w-1.5 h-1.5 rounded-full bg-emerald-400 animate-pulse" />
                  {status}
                </span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
