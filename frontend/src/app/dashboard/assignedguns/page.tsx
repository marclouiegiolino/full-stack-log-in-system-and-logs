"use client";

import { useState, useEffect, useCallback } from "react";
import { ShieldCheck, Plus, Trash2, RefreshCw, Loader2, Search, Target, UserRound } from "lucide-react";
import { apiFetch } from "@/lib/apiClient";
import { useSignalR } from "@/lib/useSignalR";
import { useRouter } from "next/navigation";

interface AssignedGun {
  assignment_id: number;
  gun_id: number;
  UserId: number;
  assigned_by: number;
  dateAssigned: string;
  gun_name: string;
  guntype_name: string;
  caliber_name: string;
  UserName: string;
  assigned_by_username: string;
}

interface Gun {
  gun_id: number;
  gun_name: string;
}

interface SystemUser {
  userId: number;
  userName: string;
}

export default function AssignedGunsPage() {
  const router = useRouter();
  const [assignments, setAssignments] = useState<AssignedGun[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [userRole, setUserRole] = useState(1);

  // Form state
  const [showForm, setShowForm] = useState(false);
  const [guns, setGuns] = useState<Gun[]>([]);
  const [users, setUsers] = useState<SystemUser[]>([]);
  const [formGunId, setFormGunId] = useState("");
  const [formUserId, setFormUserId] = useState("");
  const [saving, setSaving] = useState(false);

  // ── Auth & role ───────────────────────────────────────────────────────────
  useEffect(() => {
    try {
      const u = JSON.parse(localStorage.getItem("user") ?? "{}");
      setUserRole(u.userRoleId ?? 1);
    } catch {}
  }, []);

  // ── Fetch all assignments ─────────────────────────────────────────────────
  const fetchAssignments = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const endpoint = userRole === 3 ? "/api/AssignedGun/my" : "/api/AssignedGun";
      const res = await apiFetch(endpoint);
      if (res.ok) {
        setAssignments(await res.json());
      } else {
        setError(`Failed to load assignments: ${await res.text()}`);
      }
    } catch {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  }, [userRole]);

  useEffect(() => { fetchAssignments(); }, [fetchAssignments]);

  // ── Fetch guns + users for the form ──────────────────────────────────────
  const fetchFormData = useCallback(async () => {
    try {
      const [gunsRes, usersRes] = await Promise.all([
        apiFetch("/api/Guns"),
        apiFetch("/api/UserMan"),
      ]);
      if (gunsRes.ok) setGuns(await gunsRes.json());
      if (usersRes.ok) setUsers(await usersRes.json());
    } catch {}
  }, []);

  const handleOpenForm = () => {
    fetchFormData();
    setFormGunId("");
    setFormUserId("");
    setShowForm(true);
  };

  // ── SignalR live updates ───────────────────────────────────────────────────
  useSignalR({
    onReceiveAssignmentUpdate: (assignment: AssignedGun) => {
      setAssignments(prev => {
        const exists = prev.find(a => a.assignment_id === assignment.assignment_id);
        if (exists) return prev.map(a => a.assignment_id === assignment.assignment_id ? assignment : a);
        return [assignment, ...prev];
      });
    },
    onReceiveAssignmentRemoval: (id: number) => {
      setAssignments(prev => prev.filter(a => a.assignment_id !== id));
    },
  });

  // ── Create assignment ─────────────────────────────────────────────────────
  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!formGunId || !formUserId) return;
    setSaving(true);
    try {
      const res = await apiFetch("/api/AssignedGun", {
        method: "POST",
        body: JSON.stringify({
          gun_id: Number(formGunId),
          UserId: Number(formUserId),
          assigned_by: 0, // server fills this from JWT
        }),
      });
      if (res.ok) {
        setShowForm(false);
        fetchAssignments();
      } else {
        alert(`Error: ${await res.text()}`);
      }
    } catch {
      alert("Network error.");
    } finally {
      setSaving(false);
    }
  };

  // ── Delete assignment ─────────────────────────────────────────────────────
  const handleDelete = async (id: number) => {
    if (!confirm("Remove this gun assignment?")) return;
    try {
      const res = await apiFetch(`/api/AssignedGun/${id}`, { method: "DELETE" });
      if (res.ok) {
        setAssignments(prev => prev.filter(a => a.assignment_id !== id));
      } else {
        alert(`Error: ${await res.text()}`);
      }
    } catch {
      alert("Network error.");
    }
  };

  const filtered = assignments.filter(a =>
    a.gun_name?.toLowerCase().includes(search.toLowerCase()) ||
    a.UserName?.toLowerCase().includes(search.toLowerCase()) ||
    a.guntype_name?.toLowerCase().includes(search.toLowerCase()) ||
    a.caliber_name?.toLowerCase().includes(search.toLowerCase())
  );

  const formatDate = (s: string) => {
    try { return new Date(s).toLocaleString(); } catch { return s; }
  };

  return (
    <div className="space-y-6 animate-fade-in">
      {/* Header */}
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight flex items-center gap-3">
            <ShieldCheck className="text-green-500" size={28} />
            {userRole === 3 ? "My Assigned Guns" : "Gun Assignments"}
          </h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">
            {userRole === 3
              ? "Firearms currently assigned to your account."
              : "Manage firearm assignments for all users — live updates enabled."}
          </p>
        </div>
        <div className="flex gap-3">
          <button
            onClick={fetchAssignments}
            className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-zinc-800 transition shadow-sm"
          >
            <RefreshCw size={15} className={loading ? "animate-spin" : ""} />
            Refresh
          </button>
          {userRole !== 3 && (
            <button
              onClick={handleOpenForm}
              className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white rounded-xl text-sm font-medium transition shadow-md shadow-green-600/20"
            >
              <Plus size={15} />
              Assign Gun
            </button>
          )}
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm font-medium">
          ⚠️ {error}
        </div>
      )}

      {/* Assign Gun Form */}
      {showForm && (
        <div className="bg-white dark:bg-zinc-900 rounded-2xl border border-gray-100 dark:border-white/5 shadow-sm p-6 animate-fade-in">
          <h2 className="text-lg font-semibold text-gray-900 dark:text-white mb-4">New Assignment</h2>
          <form onSubmit={handleCreate} className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label className="text-xs uppercase font-bold tracking-widest text-gray-500 mb-1.5 block">Select Gun</label>
              <select
                value={formGunId}
                onChange={e => setFormGunId(e.target.value)}
                required
                className="w-full px-3 py-2.5 bg-gray-50 dark:bg-zinc-800 border border-gray-200 dark:border-white/10 rounded-xl text-sm text-gray-900 dark:text-gray-100 focus:outline-none focus:ring-2 focus:ring-green-500/40"
              >
                <option value="">— Choose a gun —</option>
                {guns.map(g => (
                  <option key={g.gun_id} value={g.gun_id}>{g.gun_name}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="text-xs uppercase font-bold tracking-widest text-gray-500 mb-1.5 block">Assign To</label>
              <select
                value={formUserId}
                onChange={e => setFormUserId(e.target.value)}
                required
                className="w-full px-3 py-2.5 bg-gray-50 dark:bg-zinc-800 border border-gray-200 dark:border-white/10 rounded-xl text-sm text-gray-900 dark:text-gray-100 focus:outline-none focus:ring-2 focus:ring-green-500/40"
              >
                <option value="">— Choose a user —</option>
                {users.map(u => (
                  <option key={u.userId} value={u.userId}>{u.userName}</option>
                ))}
              </select>
            </div>
            <div className="flex items-end gap-2">
              <button
                type="submit"
                disabled={saving}
                className="flex-1 flex items-center justify-center gap-2 px-4 py-2.5 bg-green-600 hover:bg-green-700 disabled:opacity-60 text-white rounded-xl text-sm font-medium transition"
              >
                {saving ? <Loader2 size={15} className="animate-spin" /> : <Plus size={15} />}
                {saving ? "Saving…" : "Assign"}
              </button>
              <button
                type="button"
                onClick={() => setShowForm(false)}
                className="px-4 py-2.5 bg-gray-100 dark:bg-zinc-800 text-gray-600 dark:text-gray-400 hover:bg-gray-200 dark:hover:bg-zinc-700 rounded-xl text-sm transition"
              >
                Cancel
              </button>
            </div>
          </form>
        </div>
      )}

      {/* Search */}
      <div className="relative max-w-md">
        <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={16} />
        <input
          type="text"
          placeholder="Search assignments..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          className="w-full pl-9 pr-4 py-2.5 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-green-500/40 text-gray-900 dark:text-gray-100 placeholder-gray-400"
        />
      </div>

      {/* Table */}
      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                {["Firearm", "Type / Caliber", "Assigned To", "Assigned By", "Date", ...(userRole !== 3 ? ["Actions"] : [])].map(h => (
                  <th key={h} className="px-5 py-3.5 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider whitespace-nowrap">
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr>
                  <td colSpan={6} className="px-6 py-14 text-center text-gray-500">
                    <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                    Loading assignments...
                  </td>
                </tr>
              ) : filtered.length === 0 ? (
                <tr>
                  <td colSpan={6} className="px-6 py-14 text-center">
                    <div className="flex flex-col items-center gap-2 text-gray-400">
                      <ShieldCheck size={36} className="opacity-20" />
                      <p className="text-sm">No gun assignments found.</p>
                    </div>
                  </td>
                </tr>
              ) : (
                filtered.map(a => (
                  <tr key={a.assignment_id} className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors group">
                    {/* Firearm */}
                    <td className="px-5 py-4 whitespace-nowrap">
                      <div className="flex items-center gap-3">
                        <div className="h-9 w-9 rounded-full bg-gradient-to-br from-green-100 to-green-200 dark:from-green-900/50 dark:to-green-800 flex items-center justify-center text-green-700 dark:text-green-300 border border-green-200 dark:border-green-700 flex-shrink-0">
                          <Target size={15} />
                        </div>
                        <div>
                          <div className="text-sm font-semibold text-gray-900 dark:text-white">{a.gun_name || "—"}</div>
                          <div className="text-xs text-gray-400 font-mono">#{a.assignment_id}</div>
                        </div>
                      </div>
                    </td>

                    {/* Type / Caliber */}
                    <td className="px-5 py-4 whitespace-nowrap">
                      <div className="text-sm text-gray-700 dark:text-gray-300">{a.guntype_name || "—"}</div>
                      <span className="inline-flex px-2 py-0.5 text-xs font-semibold rounded-full bg-amber-50 text-amber-700 border border-amber-200 dark:bg-amber-500/10 dark:text-amber-400 dark:border-amber-500/20 mt-0.5">
                        {a.caliber_name || "—"}
                      </span>
                    </td>

                    {/* Assigned To */}
                    <td className="px-5 py-4 whitespace-nowrap">
                      <div className="flex items-center gap-2">
                        <div className="w-7 h-7 rounded-full bg-indigo-100 dark:bg-indigo-900/30 flex items-center justify-center text-indigo-600 dark:text-indigo-400 text-xs font-bold">
                          {a.UserName?.charAt(0).toUpperCase() ?? "?"}
                        </div>
                        <span className="text-sm font-medium text-gray-900 dark:text-white">{a.UserName || `User #${a.UserId}`}</span>
                      </div>
                    </td>

                    {/* Assigned By */}
                    <td className="px-5 py-4 whitespace-nowrap">
                      <span className="text-sm text-gray-500 dark:text-gray-400">{a.assigned_by_username || `User #${a.assigned_by}`}</span>
                    </td>

                    {/* Date */}
                    <td className="px-5 py-4 whitespace-nowrap text-xs text-gray-400 font-mono">
                      {formatDate(a.dateAssigned)}
                    </td>

                    {/* Actions (staff/admin only) */}
                    {userRole !== 3 && (
                      <td className="px-5 py-4 whitespace-nowrap text-right">
                        <div className="opacity-0 group-hover:opacity-100 transition-opacity">
                          <button
                            onClick={() => handleDelete(a.assignment_id)}
                            className="p-2 text-red-500 hover:bg-red-50 dark:hover:bg-red-500/10 rounded-lg transition"
                            title="Remove assignment"
                          >
                            <Trash2 size={15} />
                          </button>
                        </div>
                      </td>
                    )}
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {!loading && (
          <div className="p-4 border-t border-gray-100 dark:border-white/5 text-sm text-gray-500 dark:text-gray-400 flex items-center justify-between">
            <span>{filtered.length} assignment{filtered.length !== 1 ? "s" : ""}</span>
            <span className="flex items-center gap-1.5 text-xs text-green-500 font-medium">
              <span className="w-2 h-2 rounded-full bg-green-500 animate-pulse inline-block" />
              Live updates active
            </span>
          </div>
        )}
      </div>
    </div>
  );
}
