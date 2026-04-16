"use client";

import { useState, useEffect } from "react";
import { useRouter } from "next/navigation";
import { Search, Plus, ArrowUpDown, Loader2, RefreshCw, Pencil, Trash2, Filter, ShieldOff } from "lucide-react";
import { CrudModal, CrudField } from "@/components/CrudModal";
import { apiFetch } from "@/lib/apiClient";

interface Gun {
  gun_id: number;
  gun_name: string;
  gunType_id: number;
  guntype_name: string;
  manufacturer_id: number;
  manufacturer_name: string;
  caliber_id: number;
  caliber_name: string;
  productionYear_id: number;
  productionYear_date: string;
}

export default function GunsTablePage() {
  const router = useRouter();
  const [data, setData] = useState<Gun[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchTerm, setSearchTerm] = useState("");
  const [accessDenied, setAccessDenied] = useState(false);

  // ── Role guard ──────────────────────────────────────────────────────────────
  useEffect(() => {
    try {
      const user = JSON.parse(localStorage.getItem("user") ?? "{}");
      if (user.userRoleId === 3) {
        setAccessDenied(true);
        router.replace("/dashboard");
      }
    } catch {}
  }, [router]);

  // Relational Data for Dropdowns
  const [manufacturers, setManufacturers] = useState<any[]>([]);
  const [gunTypes, setGunTypes] = useState<any[]>([]);
  const [calibers, setCalibers] = useState<any[]>([]);
  const [prodYears, setProdYears] = useState<any[]>([]);

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingRecord, setEditingRecord] = useState<any>(null);
  const [saving, setSaving] = useState(false);

  const fetchDependencies = async () => {
     try {
       const [mfgs, gtypes, cals, pyrs] = await Promise.all([
           apiFetch("/api/Manufacturer").then(r => r.ok ? r.json() : []),
           apiFetch("/api/Guntype").then(r => r.ok ? r.json() : []),
           apiFetch("/api/Caliber").then(r => r.ok ? r.json() : []),
           apiFetch("/api/ProductionYear").then(r => r.ok ? r.json() : [])
       ]);
       setManufacturers(mfgs || []);
       setGunTypes(gtypes || []);
       setCalibers(cals || []);
       setProdYears(pyrs || []);
     } catch (e) {
       console.error("Failed to load options");
     }
  };

  const fetchGuns = async () => {
    setLoading(true);
    setError("");
    try {
      await fetchDependencies();
      const response = await apiFetch("/api/Guns");
      if (response.ok) {
         setData(await response.json());
      } else {
         setError(`Failed to fetch guns: ${await response.text()}`);
      }
    } catch {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchGuns();
  }, []);

  const handleSave = async (rawFormData: any) => {
      setSaving(true);
      try {
          const isEdit = !!editingRecord;
          const path = isEdit ? `/api/Guns/${rawFormData.gun_id}` : "/api/Guns";
          const method = isEdit ? "PUT" : "POST";
          const payload = {
              ...(isEdit ? { gun_id: rawFormData.gun_id } : {}),
              gun_name: rawFormData.gun_name,
              manufacturer_id: Number(rawFormData.manufacturer_id),
              gunType_id: Number(rawFormData.gunType_id),
              caliber_id: Number(rawFormData.caliber_id),
              productionYear_id: Number(rawFormData.productionYear_id),
          };
          const response = await apiFetch(path, { method, body: JSON.stringify(payload) });
          if (!response.ok) { alert(`Error: ${await response.text()}`); return; }
          setIsModalOpen(false);
          fetchGuns();
      } catch { alert("Network error occurred while saving."); }
      finally { setSaving(false); }
  };

  const handleDelete = async (id: number) => {
      if (!confirm("Are you sure you want to delete this gun?")) return;
      try {
          const response = await apiFetch(`/api/Guns/${id}`, { method: "DELETE" });
          if (!response.ok) { alert(`Cannot delete: ${await response.text()}`); }
          else { fetchGuns(); }
      } catch { alert("Network error occurred."); }
  };

  const openAdd = () => {
      setEditingRecord(null);
      setIsModalOpen(true);
  };

  const openEdit = (record: any) => {
      setEditingRecord(record);
      setIsModalOpen(true);
  };

  const fields: CrudField[] = [
      { name: "gun_name", label: "Gun Name", type: "text", required: true },
      { name: "gunType_id", label: "Gun Type", type: "select", options: gunTypes.map(g => ({ label: g.guntype_name, value: g.gunType_id })), required: true },
      { name: "manufacturer_id", label: "Manufacturer", type: "select", options: manufacturers.map(m => ({ label: m.manufacturer_name, value: m.manufacturer_id })), required: true },
      { name: "caliber_id", label: "Caliber", type: "select", options: calibers.map(c => ({ label: c.caliber_name, value: c.caliber_id })), required: true },
      { name: "productionYear_id", label: "Production Year", type: "select", options: prodYears.map(p => ({ label: p.productionYear_date, value: p.productionYear_id })), required: true },
  ];

  const filteredData = data.filter(item => 
    item.gun_name?.toLowerCase().includes(searchTerm.toLowerCase()) || 
    item.manufacturer_name?.toLowerCase().includes(searchTerm.toLowerCase()) ||
    item.guntype_name?.toLowerCase().includes(searchTerm.toLowerCase()) ||
    item.caliber_name?.toLowerCase().includes(searchTerm.toLowerCase())
  );

  if (accessDenied) return null;

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">Guns Inventory</h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">Manage your catalog of firearms, manufacturers, and specifications.</p>
        </div>
        
        <div className="flex gap-3 w-full sm:w-auto">
          <button 
            onClick={fetchGuns}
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
            Add Gun
          </button>
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm font-medium animate-fade-in flex items-start gap-3">
            <div className="mt-0.5">⚠️</div>
            <div>{error}</div>
        </div>
      )}

      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden animate-slide-up">
        
        <div className="p-4 border-b border-gray-100 dark:border-white/5 flex flex-col sm:flex-row justify-between gap-4">
          <div className="relative max-w-md w-full">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={18} />
            <input 
              type="text" 
              placeholder="Search guns by name, manufacturer, type..." 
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
                    ID & Name <ArrowUpDown size={14} />
                  </div>
                </th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Type</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Manufacturer</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Caliber</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Prod. Year</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr>
                  <td colSpan={6} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    <Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} />
                    Loading guns...
                  </td>
                </tr>
              ) : filteredData.length > 0 ? (
                filteredData.map((gun) => (
                  <tr key={gun.gun_id} className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 transition-colors group">
                    <td className="px-6 py-4 whitespace-nowrap">
                      <div className="flex items-center">
                        <div className="h-10 w-10 flex-shrink-0">
                          <div className="h-10 w-10 rounded-full bg-gradient-to-br from-green-100 to-green-200 dark:from-green-900/50 dark:to-green-800 flex items-center justify-center text-green-700 dark:text-green-300 font-bold border border-green-200 dark:border-green-700/50">
                            {gun.gun_id}
                          </div>
                        </div>
                        <div className="ml-4 flex gap-1 items-center">
                          <div className="text-sm font-medium text-gray-900 dark:text-white capitalize">{gun.gun_name || "N/A"}</div>
                        </div>
                      </div>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                       <div className="text-sm">
                          <span className="text-gray-900 dark:text-gray-200 font-medium">{gun.guntype_name || "N/A"}</span>
                       </div>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                       <div className="text-sm">
                          <span className="text-gray-900 dark:text-gray-200 font-medium">{gun.manufacturer_name || "N/A"}</span>
                       </div>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                       <span className="inline-flex px-2 py-1 text-xs font-semibold rounded-md bg-amber-50 text-amber-700 border border-amber-200 dark:bg-amber-500/10 dark:text-amber-400 dark:border-amber-500/20">
                           {gun.caliber_name || `#${gun.caliber_id}`}
                       </span>
                    </td>
                    <td className="px-6 py-4 whitespace-nowrap">
                       <div className="text-sm text-gray-700 dark:text-gray-300 font-medium">
                         {gun.productionYear_date || `#${gun.productionYear_id}`}
                       </div>
                    </td>
                    <td className="px-6 py-4 text-right">
                       <div className="flex items-center justify-end gap-2 opacity-0 group-hover:opacity-100 transition-opacity">
                         <button onClick={() => openEdit(gun)} className="p-2 text-green-600 hover:bg-green-50 dark:hover:bg-green-500/10 rounded-lg transition"><Pencil size={16} /></button>
                         <button onClick={() => handleDelete(gun.gun_id)} className="p-2 text-red-600 hover:bg-red-50 dark:hover:bg-red-500/10 rounded-lg transition"><Trash2 size={16} /></button>
                       </div>
                    </td>
                  </tr>
                ))
              ) : !error && (
                <tr>
                  <td colSpan={6} className="px-6 py-12 text-center text-gray-500 dark:text-gray-400">
                    No guns found matching "{searchTerm}"
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
        
        {!loading && (
          <div className="p-4 border-t border-gray-100 dark:border-white/5 flex items-center justify-between text-sm">
            <span className="text-gray-500 dark:text-gray-400">Showing 1 to {filteredData.length} of {data.length} results</span>
          </div>
        )}
      </div>

      <CrudModal 
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSave={handleSave}
        title={editingRecord ? "Edit Gun" : "Add Gun"}
        fields={fields}
        initialData={editingRecord}
        loading={saving}
      />
    </div>
  );
}
