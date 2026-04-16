"use client";

import { useState, useEffect } from "react";
import { Search, Filter, Pencil, Trash2, Plus, ArrowUpDown, Loader2, RefreshCw } from "lucide-react";
import { CrudModal, CrudField } from "@/components/CrudModal";
import { apiFetch } from "@/lib/apiClient";

interface User {
  userId: number;
  userName: string;
  userEmail: string;
  userRoleId: number;
}

export default function TablesPage() {
  const [data, setData] = useState<User[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchTerm, setSearchTerm] = useState("");
  const [currentUserRole, setCurrentUserRole] = useState<number>(1);

  // CRUD state
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingRecord, setEditingRecord] = useState<any>(null);
  const [saving, setSaving] = useState(false);

  const fetchUsers = async () => {
    setLoading(true);
    setError("");
    try {
      const response = await apiFetch("/api/UserMan");
      if (response.ok) {
         setData(await response.json());
      } else {
         setError(`Failed to fetch users: ${await response.text()}`);
      }
    } catch {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    try {
      const user = JSON.parse(localStorage.getItem("user") ?? "{}");
      setCurrentUserRole(user.userRoleId ?? 1);
    } catch {}
    fetchUsers();
  }, []);

  const handleSave = async (rawFormData: any) => {
      setSaving(true);
      try {
          const isEdit = !!editingRecord;
          if (!isEdit) {
              const res = await apiFetch("/api/auth/register-admin", {
                  method: "POST",
                  body: JSON.stringify({
                      username: rawFormData.userName,
                      password: rawFormData.userPass,
                      email: rawFormData.userEmail,
                      userRoleId: Number(rawFormData.userRoleId)
                  })
              });
              if (!res.ok) { alert(`Cannot create user: ${await res.text()}`); return; }
          } else {
              const res = await apiFetch(`/api/UserMan/${rawFormData.userId}`, {
                  method: "PUT",
                  body: JSON.stringify({
                      username: rawFormData.userName,
                      userRoleId: Number(rawFormData.userRoleId),
                      password: rawFormData.userPass || ""
                  })
              });
              if (!res.ok) { alert(`Cannot update: ${await res.text()}`); return; }
          }
          setIsModalOpen(false);
          fetchUsers();
      } catch { alert("Network error occurred while saving."); }
      finally { setSaving(false); }
  };

  const handleDelete = async (id: number) => {
      if (!confirm("Are you critically sure you want to completely delete this user?")) return;
      try {
          const res = await apiFetch(`/api/UserMan/${id}`, { method: "DELETE" });
          if (!res.ok) { alert(`Cannot delete: ${await res.text()}`); }
          else { fetchUsers(); }
      } catch { alert("Network error occurred."); }
  };

  const openAdd = () => {
      setEditingRecord(null);
      setIsModalOpen(true);
  };

  const openEdit = (record: any) => {
      setEditingRecord({
          ...record,
          userPass: "" // Always blank out password intentionally on edit open
      });
      setIsModalOpen(true);
  };

  // Shared generic field maps
  const fields: CrudField[] = [
      { name: "userName", label: "Username", type: "text", required: true },
      { name: "userEmail", label: "Email Address", type: "text", required: !editingRecord }, 
      { name: "userRoleId", label: "Account Role", type: "select", options: [
          { label: "Admin", value: 1 },
          { label: "Staff", value: 2 },
          { label: "User", value: 3 },
      ], required: true },
      { name: "userPass", label: editingRecord ? "New Password (Leave blank to keep existing)" : "Password", type: "password", required: !editingRecord },
  ];

  const getRoleName = (roleId?: number) => {
    if (roleId === 1) return "Admin";
    if (roleId === 2) return "Staff";
    if (roleId === 3) return "User";
    return "Unknown";
  };

  const getRoleColor = (roleId?: number) => {
      if (roleId === 1) return "bg-rose-50 text-rose-700 border-rose-200 dark:bg-rose-500/10 dark:text-rose-400 dark:border-rose-500/20";
      if (roleId === 2) return "bg-amber-50 text-amber-700 border-amber-200 dark:bg-amber-500/10 dark:text-amber-400 dark:border-amber-500/20";
      return "bg-emerald-50 text-emerald-700 border-emerald-200 dark:bg-emerald-500/10 dark:text-emerald-400 dark:border-emerald-500/20";
  };

  const filteredData = data.filter(user => 
    user.userName?.toLowerCase().includes(searchTerm.toLowerCase()) || 
    user.userEmail?.toLowerCase().includes(searchTerm.toLowerCase()) ||
    getRoleName(user.userRoleId).toLowerCase().includes(searchTerm.toLowerCase())
  );

  return (
    <div className="space-y-6 animate-fade-in">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">System Users</h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">Manage platform accounts and authorization bounds.</p>
        </div>
        
        <div className="flex gap-3 w-full sm:w-auto">
          <button onClick={fetchUsers} className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 hover:bg-gray-50 dark:hover:bg-zinc-800 transition-colors shadow-sm">
            <RefreshCw size={16} className={loading ? "animate-spin" : ""} />
            Refresh
          </button>
          <button onClick={openAdd} className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white rounded-xl text-sm font-medium transition-colors shadow-md shadow-green-600/20">
            <Plus size={16} />
            Add Account
          </button>
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm font-medium">
            ⚠️ {error}
        </div>
      )}

      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
        
        <div className="p-4 border-b border-gray-100 dark:border-white/5 flex flex-col sm:flex-row justify-between gap-4">
          <div className="relative max-w-md w-full">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={18} />
            <input 
              type="text" 
              placeholder="Query accounts..." 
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

        <div className="overflow-x-auto min-h-[300px]">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">
                  <div className="flex items-center gap-1 cursor-pointer hover:text-gray-700 dark:hover:text-gray-200">
                    Identity <ArrowUpDown size={14} />
                  </div>
                </th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Authorization Role</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Status</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr>
                  <td colSpan={4} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                    Calculating configurations...
                  </td>
                </tr>
              ) : filteredData.length > 0 ? (
                filteredData.map((user) => (
                  <tr key={user.userId || Math.random()} className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors group">
                    <td className="px-6 py-4 whitespace-nowrap">
                      <div className="flex items-center">
                        <div className="h-10 w-10 flex-shrink-0">
                          <div className="h-10 w-10 rounded-full bg-gradient-to-br from-green-100 to-green-200 dark:from-green-900/50 dark:to-green-800 flex items-center justify-center text-green-700 dark:text-green-300 font-bold border border-green-200 dark:border-green-700">
                            {user.userName ? user.userName.charAt(0).toUpperCase() : '?'}
                          </div>
                        </div>
                        <div className="ml-4">
                          <div className="text-sm font-medium text-gray-900 dark:text-white capitalize">{user.userName || "Unknown"}</div>
                          <div className="text-sm text-gray-500 dark:text-gray-400">{user.userEmail || "No Email Bound"}</div>
                        </div>
                      </div>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                      <span className={`inline-flex px-2.5 py-1 text-xs font-semibold rounded-full border ${getRoleColor(user.userRoleId)}`}>
                        {getRoleName(user.userRoleId)}
                      </span>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                       <span className="text-sm text-emerald-600 dark:text-emerald-400 font-medium tracking-tight">Active Node</span>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap text-right text-sm">
                       <div className="flex items-center justify-end gap-2 opacity-0 group-hover:opacity-100 transition-opacity">
                          {currentUserRole === 1 && (
                            <button onClick={() => openEdit(user)} className="p-2 text-green-600 hover:bg-green-50 dark:hover:bg-green-500/10 rounded-lg transition" title="Edit"><Pencil size={16} /></button>
                          )}
                         <button onClick={() => handleDelete(user.userId)} className="p-2 text-red-600 hover:bg-red-50 dark:hover:bg-red-500/10 rounded-lg transition"><Trash2 size={16} /></button>
                       </div>
                    </td>
                  </tr>
                ))
              ) : !error && (
                <tr>
                  <td colSpan={4} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    No directory matches isolated for "{searchTerm}"
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        
        {!loading && (
          <div className="p-4 border-t border-gray-100 dark:border-white/5 flex items-center justify-between text-sm">
            <span className="text-gray-500 dark:text-gray-400">Total accounts retrieved: {filteredData.length}</span>
          </div>
        )}

      </div>
      
      <CrudModal 
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSave={handleSave}
        title={editingRecord ? "Reconfigure User Details" : "Provision New Identity"}
        fields={fields}
        initialData={editingRecord}
        loading={saving}
      />
    </div>
  );
}
