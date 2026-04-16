"use client";

import { useState, useEffect, useCallback } from "react";
import {
  Search,
  Filter,
  Pencil,
  Trash2,
  Plus,
  ArrowUpDown,
  Loader2,
  RefreshCw,
  UserRound,
  Crosshair,
  Shield,
} from "lucide-react";
import { CrudModal, CrudField } from "@/components/CrudModal";
import { apiFetch } from "@/lib/apiClient";
import Link from "next/link";

// ─── Types ────────────────────────────────────────────────────────────────────

interface Owner {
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
  UserRole: string;
}

interface Gun {
  gun_id: number;
  gun_name: string;
}

interface SystemUser {
  userId: number;
  userName: string;
  userRoleId: number;
}

// ─── Component ────────────────────────────────────────────────────────────────

export default function OwnersPage() {
  const [data, setData] = useState<Owner[]>([]);
  const [guns, setGuns] = useState<Gun[]>([]);
  const [users, setUsers] = useState<SystemUser[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchTerm, setSearchTerm] = useState("");

  // CRUD modal state
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingRecord, setEditingRecord] = useState<any>(null);
  const [saving, setSaving] = useState(false);

  // ── Fetch helpers ──────────────────────────────────────────────────────────

  const fetchOwners = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const res = await apiFetch("/api/Owner");
      if (res.ok) {
        setData(await res.json());
      } else {
        setError(`Failed to fetch owners: ${await res.text()}`);
      }
    } catch {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  }, []);

  const fetchGuns = useCallback(async () => {
    try {
      const res = await apiFetch("/api/Guns");
      if (res.ok) setGuns(await res.json());
    } catch { }
  }, []);

  const fetchUsers = useCallback(async () => {
    try {
      const res = await apiFetch("/api/UserMan");
      if (res.ok) setUsers(await res.json());
    } catch { }
  }, []);

  useEffect(() => {
    fetchOwners();
    fetchGuns();
    fetchUsers();
  }, [fetchOwners, fetchGuns, fetchUsers]);

  // ── CRUD handlers ──────────────────────────────────────────────────────────

  const handleSave = async (form: any) => {
    setSaving(true);
    try {
      const isEdit = !!editingRecord;
      const body = {
        owner_id: isEdit ? editingRecord.owner_id : 0,
        first_name: form.first_name,
        last_name: form.last_name,
        department: form.department,
        UserId: form.UserId ? Number(form.UserId) : null,
        UserName:
          form.UserId
            ? users.find((u) => u.userId === Number(form.UserId))?.userName ?? ""
            : "",
        UserRole:
          form.UserId
            ? (() => {
              const r = users.find((u) => u.userId === Number(form.UserId))?.userRoleId;
              return r === 1 ? "Admin" : r === 2 ? "Staff" : r === 3 ? "User" : "";
            })()
            : "",
      };

      const res = isEdit
        ? await apiFetch(`/api/Owner/${editingRecord.owner_id}`, {
          method: "PUT",
          body: JSON.stringify(body),
        })
        : await apiFetch("/api/Owner", {
          method: "POST",
          body: JSON.stringify(body),
        });

      if (!res.ok) {
        alert(`Operation failed: ${await res.text()}`);
        return;
      }

      setIsModalOpen(false);
      fetchOwners();
    } catch {
      alert("Network error occurred while saving.");
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async (id: number) => {
    if (!confirm("Permanently remove this owner record?")) return;
    try {
      const res = await apiFetch(`/api/Owner/${id}`, { method: "DELETE" });
      if (!res.ok) {
        alert(`Cannot delete: ${await res.text()}`);
      } else {
        fetchOwners();
      }
    } catch {
      alert("Network error occurred.");
    }
  };

  const openAdd = () => {
    setEditingRecord(null);
    setIsModalOpen(true);
  };

  const openEdit = (record: Owner) => {
    setEditingRecord({
      owner_id: record.owner_id,
      first_name: record.first_name,
      last_name: record.last_name,
      department: record.department,
      department: record.department,
      UserId: record.UserId ?? "",
    });
    setIsModalOpen(true);
  };

  // ── Field definitions ──────────────────────────────────────────────────────

  const fields: CrudField[] = [
    { name: "first_name", label: "First Name", type: "text", required: true },
    { name: "last_name", label: "Last Name", type: "text", required: true },
    { name: "department", label: "Department", type: "text", required: true },

    {
      name: "UserId",
      label: "Linked System User",
      type: "select",
      options: [
        { label: "— None —", value: "" },
        ...users.map((u) => ({
          label: `${u.userName} (${u.userRoleId === 1 ? "Admin" : u.userRoleId === 2 ? "Staff" : "User"})`,
          value: u.userId,
        })),
      ],
    },
  ];

  // ── Filter ─────────────────────────────────────────────────────────────────

  const filtered = data.filter((o) => {
    const q = searchTerm.toLowerCase();
    return (
      o.first_name?.toLowerCase().includes(q) ||
      o.last_name?.toLowerCase().includes(q) ||
      o.department?.toLowerCase().includes(q) ||
      o.department?.toLowerCase().includes(q) ||
      o.UserName?.toLowerCase().includes(q) ||
      o.UserRole?.toLowerCase().includes(q)
    );
  });

  // ── Render ─────────────────────────────────────────────────────────────────

  return (
    <div className="space-y-6 animate-fade-in">
      {/* Header */}
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">
            Firearm Owners
          </h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">
            Manage gun registration records and linked system accounts.
          </p>
        </div>

        <div className="flex gap-3 w-full sm:w-auto">
          <button
            onClick={fetchOwners}
            className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-zinc-800 transition-colors shadow-sm"
          >
            <RefreshCw size={16} className={loading ? "animate-spin" : ""} />
            Refresh
          </button>
          <button
            onClick={openAdd}
            className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white rounded-xl text-sm font-medium transition-colors shadow-md shadow-green-600/20"
          >
            <Plus size={16} />
            Add Owner
          </button>
        </div>
      </div>

      {/* Error */}
      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm font-medium">
          ⚠️ {error}
        </div>
      )}

      {/* Table card */}
      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
        {/* Toolbar */}
        <div className="p-4 border-b border-gray-100 dark:border-white/5 flex flex-col sm:flex-row justify-between gap-4">
          <div className="relative max-w-md w-full">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={18} />
            <input
              type="text"
              placeholder="Search owners, guns, users…"
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="w-full pl-10 pr-4 py-2 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl text-sm focus:outline-none focus:ring-2 focus:ring-green-500/50 text-gray-900 dark:text-gray-100 placeholder-gray-400"
            />
          </div>
          <button className="flex items-center gap-2 px-4 py-2 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-zinc-800 transition-colors shrink-0">
            <Filter size={16} />
            Filters
          </button>
        </div>

        {/* Table */}
        <div className="overflow-x-auto min-h-[300px]">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                {[
                  { label: "Owner", icon: <UserRound size={13} /> },
                  { label: "Department" },

                  { label: "Linked User", icon: <Shield size={13} /> },
                  { label: "Actions", right: true },
                ].map(({ label, icon, right }) => (
                  <th
                    key={label}
                    className={`px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider ${right ? "text-right" : ""}`}
                  >
                    <div className={`flex items-center gap-1.5 ${right ? "justify-end" : ""}`}>
                      {icon}
                      {label}
                      {!right && <ArrowUpDown size={12} className="opacity-50" />}
                    </div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr>
                  <td colSpan={4} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                    Loading owner records…
                  </td>
                </tr>
              ) : filtered.length > 0 ? (
                filtered.map((o) => (
                  <tr
                    key={o.owner_id}
                    className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors group"
                  >
                    {/* Owner name */}
                    <td className="px-6 py-4 whitespace-nowrap">
                      <div className="flex items-center gap-3">
                        <div className="h-9 w-9 rounded-full bg-gradient-to-br from-green-100 to-green-200 dark:from-green-900/50 dark:to-green-800 flex items-center justify-center text-green-700 dark:text-green-300 font-bold text-sm border border-green-200 dark:border-green-700 flex-shrink-0">
                          {o.first_name?.charAt(0).toUpperCase() ?? "?"}
                        </div>
                        <div>
                          <div className="text-sm font-semibold text-gray-900 dark:text-white">
                            {o.first_name} {o.last_name}
                          </div>
                          <div className="text-xs text-gray-400">ID #{o.owner_id}</div>
                        </div>
                      </div>
                    </td>

                    {/* Department */}
                    <td className="px-6 py-4 whitespace-nowrap">
                      <span className="text-sm text-gray-700 dark:text-gray-300 font-medium">
                        {o.department || "—"}
                      </span>
                    </td>

                    {/* Linked user */}
                    <td className="px-6 py-4 whitespace-nowrap">
                      {o.UserName ? (
                        <Link 
                          href="/dashboard/assignedguns"
                          className="flex items-center gap-2 group/user hover:opacity-80 transition-opacity"
                        >
                          <div className="h-7 w-7 rounded-full bg-indigo-100 dark:bg-indigo-900/40 flex items-center justify-center text-indigo-700 dark:text-indigo-300 font-bold text-xs flex-shrink-0 group-hover/user:bg-indigo-200 dark:group-hover/user:bg-indigo-800 transition-colors">
                            {o.UserName.charAt(0).toUpperCase()}
                          </div>
                          <div>
                            <div className="text-sm font-medium text-gray-900 dark:text-white group-hover/user:text-indigo-600 dark:group-hover/user:text-indigo-400 transition-colors">
                              {o.UserName}
                            </div>
                            <div className="text-xs text-gray-400">{o.UserRole || "—"}</div>
                          </div>
                        </Link>
                      ) : (
                        <span className="text-sm text-gray-400 italic">No user linked</span>
                      )}
                    </td>

                    {/* Actions */}
                    <td className="px-6 py-4 whitespace-nowrap text-right text-sm">
                      <div className="flex items-center justify-end gap-2 opacity-0 group-hover:opacity-100 transition-opacity">
                        <button
                          onClick={() => openEdit(o)}
                          className="p-2 text-green-600 hover:bg-green-50 dark:hover:bg-green-500/10 rounded-lg transition"
                          title="Edit"
                        >
                          <Pencil size={16} />
                        </button>
                        <button
                          onClick={() => handleDelete(o.owner_id)}
                          className="p-2 text-red-600 hover:bg-red-50 dark:hover:bg-red-500/10 rounded-lg transition"
                          title="Delete"
                        >
                          <Trash2 size={16} />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              ) : !error ? (
                <tr>
                  <td colSpan={4} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    {searchTerm
                      ? `No results for "${searchTerm}"`
                      : "No owner records found. Add one to get started."}
                  </td>
                </tr>
              ) : null}
            </tbody>
          </table>
        </div>

        {/* Footer */}
        {!loading && (
          <div className="p-4 border-t border-gray-100 dark:border-white/5 flex items-center justify-between text-sm">
            <span className="text-gray-500 dark:text-gray-400">
              {filtered.length} record{filtered.length !== 1 ? "s" : ""} found
              {searchTerm && ` for "${searchTerm}"`}
            </span>
          </div>
        )}
      </div>

      {/* CRUD Modal */}
      <CrudModal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSave={handleSave}
        title={editingRecord ? "Edit Owner Record" : "Register New Owner"}
        fields={fields}
        initialData={editingRecord}
        loading={saving}
      />
    </div>
  );
}
