"use client";

import { useState, useEffect, useCallback } from "react";
import { Activity, RefreshCw, Loader2, Filter, Search, ChevronDown } from "lucide-react";
import { apiFetch } from "@/lib/apiClient";
import { useSignalR } from "@/lib/useSignalR";
import { useRouter } from "next/navigation";

interface ActivityLog {
  activity_id: number;
  UserId: number | null;
  UserRole: string;
  activity: string;
  modules: string;
  description: string;
  targetUser_id: number | null;
  targetGun_id: number | null;
  UserAgent: string;
  visibility_level: string;
  activityDate: string;
}

const MODULE_COLORS: Record<string, string> = {
  Guns:        "bg-green-100 text-green-700 dark:bg-green-500/10 dark:text-green-400",
  Owners:      "bg-indigo-100 text-indigo-700 dark:bg-indigo-500/10 dark:text-indigo-400",
  Users:       "bg-sky-100 text-sky-700 dark:bg-sky-500/10 dark:text-sky-400",
  AssignedGuns:"bg-amber-100 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400",
  Auth:        "bg-rose-100 text-rose-700 dark:bg-rose-500/10 dark:text-rose-400",
  GunTypes:    "bg-emerald-100 text-emerald-700 dark:bg-emerald-500/10 dark:text-emerald-400",
  Calibers:    "bg-violet-100 text-violet-700 dark:bg-violet-500/10 dark:text-violet-400",
  Manufacturers:"bg-orange-100 text-orange-700 dark:bg-orange-500/10 dark:text-orange-400",
};

const ROLE_BADGE: Record<string, string> = {
  Admin: "bg-rose-100 text-rose-700 dark:bg-rose-500/10 dark:text-rose-400",
  Staff: "bg-amber-100 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400",
  User:  "bg-emerald-100 text-emerald-700 dark:bg-emerald-500/10 dark:text-emerald-400",
};

export default function ActivityLogsPage() {
  const router = useRouter();
  const [logs, setLogs] = useState<ActivityLog[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [filterModule, setFilterModule] = useState("");
  const [liveCount, setLiveCount] = useState(0); // new live events since last fetch

  // ── Auth guard: staff/admin only ─────────────────────────────────────────
  useEffect(() => {
    try {
      const u = JSON.parse(localStorage.getItem("user") ?? "{}");
      if (u.userRoleId === 3) router.replace("/dashboard");
    } catch {}
  }, [router]);

  // ── Fetch logs ────────────────────────────────────────────────────────────
  const fetchLogs = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const res = await apiFetch("/api/ActivityLog/recent?count=100");
      if (res.ok) {
        const data: ActivityLog[] = await res.json();
        setLogs(data);
        setLiveCount(0);
      } else {
        setError(`Failed to load logs: ${await res.text()}`);
      }
    } catch {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { fetchLogs(); }, [fetchLogs]);

  // ── SignalR live feed ─────────────────────────────────────────────────────
  useSignalR({
    onReceiveActivityLog: (log: ActivityLog) => {
      setLogs(prev => [log, ...prev]);
      setLiveCount(c => c + 1);
    }
  });

  // ── Filtered data ─────────────────────────────────────────────────────────
  const filtered = logs.filter(l => {
    const matchSearch =
      l.activity?.toLowerCase().includes(search.toLowerCase()) ||
      l.description?.toLowerCase().includes(search.toLowerCase()) ||
      l.modules?.toLowerCase().includes(search.toLowerCase()) ||
      l.UserRole?.toLowerCase().includes(search.toLowerCase());
    const matchModule = !filterModule || l.modules === filterModule;
    return matchSearch && matchModule;
  });

  const uniqueModules = [...new Set(logs.map(l => l.modules).filter(Boolean))];

  const formatDate = (s: string) => {
    try {
      return new Date(s).toLocaleString();
    } catch { return s; }
  };

  return (
    <div className="space-y-6 animate-fade-in">
      {/* Header */}
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight flex items-center gap-3">
            <Activity className="text-green-500" size={28} />
            Activity Logs
            {liveCount > 0 && (
              <span className="text-xs bg-green-500 text-white font-bold px-2 py-0.5 rounded-full animate-pulse">
                +{liveCount} live
              </span>
            )}
          </h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">
            Real-time feed of system actions across all modules.
          </p>
        </div>
        <button
          onClick={fetchLogs}
          className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-zinc-800 transition shadow-sm"
        >
          <RefreshCw size={15} className={loading ? "animate-spin" : ""} />
          Refresh
        </button>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm font-medium">
          ⚠️ {error}
        </div>
      )}

      {/* Filters */}
      <div className="flex flex-col sm:flex-row gap-3">
        <div className="relative flex-1 max-w-md">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={16} />
          <input
            type="text"
            placeholder="Search logs..."
            value={search}
            onChange={e => setSearch(e.target.value)}
            className="w-full pl-9 pr-4 py-2.5 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-green-500/40 text-gray-900 dark:text-gray-100 placeholder-gray-400"
          />
        </div>
        <div className="relative">
          <Filter className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400 pointer-events-none" size={15} />
          <select
            value={filterModule}
            onChange={e => setFilterModule(e.target.value)}
            className="pl-9 pr-8 py-2.5 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm text-gray-700 dark:text-gray-300 focus:outline-none focus:ring-2 focus:ring-green-500/40 appearance-none cursor-pointer"
          >
            <option value="">All Modules</option>
            {uniqueModules.map(m => (
              <option key={m} value={m}>{m}</option>
            ))}
          </select>
          <ChevronDown size={14} className="absolute right-3 top-1/2 -translate-y-1/2 text-gray-400 pointer-events-none" />
        </div>
      </div>

      {/* Log Table */}
      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                {["Time", "User / Role", "Action", "Module", "Description", "Target"].map(h => (
                  <th key={h} className="px-5 py-3.5 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider whitespace-nowrap">
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr>
                  <td colSpan={6} className="px-6 py-14 text-center text-gray-500 dark:text-gray-400">
                    <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                    Loading activity logs...
                  </td>
                </tr>
              ) : filtered.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-6 py-14 text-center text-gray-400 text-sm">
                    No activity logs found.
                  </td>
                </tr>
              ) : (
                filtered.map((log, idx) => (
                  <tr
                    key={log.activity_id ?? idx}
                    className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors group"
                  >
                    {/* Time */}
                    <td className="px-5 py-3.5 whitespace-nowrap text-xs text-gray-500 dark:text-gray-400 font-mono">
                      {formatDate(log.activityDate)}
                    </td>

                    {/* User / Role */}
                    <td className="px-5 py-3.5 whitespace-nowrap">
                      <div className="flex flex-col">
                        <span className="text-sm font-medium text-gray-900 dark:text-white">
                          {log.UserId ? `#${log.UserId}` : "System"}
                        </span>
                        <span className={`text-xs px-1.5 py-0.5 rounded font-semibold w-fit mt-0.5 ${ROLE_BADGE[log.UserRole] ?? "bg-gray-100 text-gray-600 dark:bg-white/5 dark:text-gray-400"}`}>
                          {log.UserRole || "—"}
                        </span>
                      </div>
                    </td>

                    {/* Action */}
                    <td className="px-5 py-3.5 whitespace-nowrap">
                      <span className="text-sm font-bold text-gray-800 dark:text-gray-100 font-mono tracking-tight">
                        {log.activity}
                      </span>
                    </td>

                    {/* Module */}
                    <td className="px-5 py-3.5 whitespace-nowrap">
                      <span className={`inline-flex px-2.5 py-1 text-xs font-semibold rounded-full ${MODULE_COLORS[log.modules] ?? "bg-gray-100 text-gray-600 dark:bg-white/5 dark:text-gray-400"}`}>
                        {log.modules || "—"}
                      </span>
                    </td>

                    {/* Description */}
                    <td className="px-5 py-3.5 max-w-xs">
                      <span className="text-sm text-gray-600 dark:text-gray-400 line-clamp-2">
                        {log.description || "—"}
                      </span>
                    </td>

                    {/* Target */}
                    <td className="px-5 py-3.5 whitespace-nowrap text-xs text-gray-500 dark:text-gray-400">
                      {log.targetUser_id && <div>User #{log.targetUser_id}</div>}
                      {log.targetGun_id && <div>Gun #{log.targetGun_id}</div>}
                      {!log.targetUser_id && !log.targetGun_id && "—"}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {!loading && (
          <div className="p-4 border-t border-gray-100 dark:border-white/5 text-sm text-gray-500 dark:text-gray-400 flex items-center justify-between">
            <span>Showing {filtered.length} of {logs.length} logs</span>
            <span className="flex items-center gap-1.5 text-xs text-green-500 font-medium">
              <span className="w-2 h-2 rounded-full bg-green-500 animate-pulse inline-block" />
              Live feed active
            </span>
          </div>
        )}
      </div>
    </div>
  );
}
