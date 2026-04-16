"use client";

import { useState, useEffect } from "react";
import { Search, Plus, Loader2, RefreshCw, Pencil, Trash2 } from "lucide-react";
import { useRouter } from "next/navigation";
import { CrudModal, CrudField } from "@/components/CrudModal";

export default function ProductionYearPage() {
  const [data, setData] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [searchTerm, setSearchTerm] = useState("");
  const router = useRouter();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingRecord, setEditingRecord] = useState<any>(null);
  const [saving, setSaving] = useState(false);

  const fetchData = async () => {
    setLoading(true);
    setError("");
    try {
      const token = localStorage.getItem("token");
      if (!token) return router.push("/login");
      
      const response = await fetch("http://localhost:5102/api/ProductionYear", {
        headers: { "Authorization": `Bearer ${token}` }
      });
      if (response.status === 401) return router.push("/login");
      
      if (response.ok) {
         setData(await response.json());
      } else {
         setError(`Failed to fetch: ${await response.text()}`);
      }
    } catch (err: any) {
      setError("Unable to connect to the API.");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { fetchData(); }, []);

  const handleSave = async (formData: any) => {
      setSaving(true);
      try {
          const token = localStorage.getItem("token");
          const isEdit = !!editingRecord;
          const url = isEdit 
              ? `http://localhost:5102/api/ProductionYear/${formData.productionYear_id}`
              : "http://localhost:5102/api/ProductionYear";
          
          const method = isEdit ? "PUT" : "POST";
          
          const response = await fetch(url, {
              method,
              headers: { 
                  "Authorization": `Bearer ${token}`,
                  "Content-Type": "application/json"
              },
              body: JSON.stringify(formData)
          });

          if (!response.ok) {
              const text = await response.text();
              alert(`Error: ${text}`);
              return;
          }

          setIsModalOpen(false);
          fetchData();
      } catch (err) {
          alert("Network error occurred while saving.");
      } finally {
          setSaving(false);
      }
  };

  const handleDelete = async (id: number) => {
      if (!confirm("Are you sure you want to delete this production year?")) return;
      try {
          const token = localStorage.getItem("token");
          const response = await fetch(`http://localhost:5102/api/ProductionYear/${id}`, {
              method: "DELETE",
              headers: { "Authorization": `Bearer ${token}` },
          });

          if (!response.ok) {
              const text = await response.text();
              alert(`Cannot delete: ${text}`);
          } else {
              fetchData();
          }
      } catch (err) {
          alert("Network error occurred.");
      }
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
      { name: "productionYear_date", label: "Year/Date", type: "text", required: true }
  ];

  const filteredData = data.filter(item => 
    item.productionYear_date?.toLowerCase().includes(searchTerm.toLowerCase()) ||
    item.productionYear_id?.toString().includes(searchTerm)
  );

  return (
    <div className="space-y-6 animate-fade-in">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
        <div>
          <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">Production Years</h1>
          <p className="text-gray-500 dark:text-gray-400 mt-1">Manage production year dates.</p>
        </div>
        <div className="flex gap-3">
          <button onClick={fetchData} className="flex items-center gap-2 px-4 py-2 bg-white dark:bg-zinc-900 border border-gray-200 dark:border-white/10 rounded-xl text-sm font-medium text-gray-700 dark:text-gray-200 shadow-sm transition hover:bg-gray-50 dark:hover:bg-zinc-800">
            <RefreshCw size={16} className={loading ? "animate-spin" : ""} /> Refresh
          </button>
          <button onClick={openAdd} className="flex items-center gap-2 px-4 py-2 bg-green-600 hover:bg-green-700 text-white rounded-xl text-sm font-medium shadow-md shadow-green-600/20 transition">
            <Plus size={16} /> Add Year
          </button>
        </div>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/20 text-red-600 dark:text-red-400 text-sm">{error}</div>
      )}

      <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
        <div className="p-4 border-b border-gray-100 dark:border-white/5">
          <div className="relative max-w-md w-full">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" size={18} />
            <input type="text" placeholder="Search production years..." value={searchTerm} onChange={(e) => setSearchTerm(e.target.value)} className="w-full pl-10 pr-4 py-2 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl text-sm text-gray-900 dark:text-gray-100" />
          </div>
        </div>

        <div className="overflow-x-auto min-h-[200px]">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-gray-50 dark:bg-zinc-950/50 border-b border-gray-100 dark:border-white/5">
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">ID</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider">Date/Year</th>
                <th className="px-6 py-4 text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-white/5">
              {loading ? (
                <tr><td colSpan={3} className="px-6 py-12 text-center text-gray-500"><Loader2 className="animate-spin mx-auto text-green-500 mb-2" size={24} /> Loading...</td></tr>
              ) : filteredData.length > 0 ? (
                filteredData.map((item) => (
                  <tr key={item.productionYear_id} className="hover:bg-gray-50 dark:hover:bg-zinc-800/30 group">
                    <td className="px-6 py-4 font-mono text-sm text-gray-500 dark:text-gray-400">#{item.productionYear_id}</td>
                    <td className="px-6 py-4 font-medium text-gray-900 dark:text-white capitalize">{item.productionYear_date}</td>
                    <td className="px-6 py-4 text-right">
                       <div className="flex items-center justify-end gap-2 opacity-0 group-hover:opacity-100 transition-opacity">
                         <button onClick={() => openEdit(item)} className="p-2 text-green-600 hover:bg-green-50 dark:hover:bg-green-500/10 rounded-lg transition"><Pencil size={16} /></button>
                         <button onClick={() => handleDelete(item.productionYear_id)} className="p-2 text-red-600 hover:bg-red-50 dark:hover:bg-red-500/10 rounded-lg transition"><Trash2 size={16} /></button>
                       </div>
                    </td>
                  </tr>
                ))
              ) : !error && (
                <tr><td colSpan={3} className="px-6 py-12 text-center text-gray-500">No results found.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
      
      <CrudModal 
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        onSave={handleSave}
        title={editingRecord ? "Edit Production Year" : "Add Production Year"}
        fields={fields}
        initialData={editingRecord}
        loading={saving}
      />
    </div>
  );
}
