"use client";

import { useState, useEffect } from "react";
import { Loader2, Save, Mail, Lock, User, ShieldCheck } from "lucide-react";
import { useRouter } from "next/navigation";

export default function SettingsPage() {
  const router = useRouter();
  
  const [loading, setLoading] = useState(true);
  const [accountInfo, setAccountInfo] = useState<any>(null);

  // Email form state
  const [emailSaving, setEmailSaving] = useState(false);
  const [newEmail, setNewEmail] = useState("");
  const [emailStatus, setEmailStatus] = useState<{ type: 'success' | 'error' | '', message: string }>({ type: '', message: '' });

  // Password form state
  const [passwordSaving, setPasswordSaving] = useState(false);
  const [passwordData, setPasswordData] = useState({ currentPassword: "", newPassword: "", confirmPassword: "" });
  const [passwordStatus, setPasswordStatus] = useState<{ type: 'success' | 'error' | '', message: string }>({ type: '', message: '' });

  useEffect(() => {
    fetchProfile();
  }, []);

  const fetchProfile = async () => {
    try {
      const token = localStorage.getItem("token");
      if (!token) return router.push("/login");

      const response = await fetch("http://localhost:5102/api/auth/me", {
        headers: { "Authorization": `Bearer ${token}` }
      });

      if (response.status === 401) {
        localStorage.removeItem("token");
        return router.push("/login");
      }

      const data = await response.json();
      setAccountInfo(data);
      setNewEmail(data.userEmail || "");
    } catch (err) {
      console.error("Failed to load profile", err);
    } finally {
      setLoading(false);
    }
  };

  const handleUpdateEmail = async (e: React.FormEvent) => {
    e.preventDefault();
    setEmailSaving(true);
    setEmailStatus({ type: '', message: '' });

    try {
      const token = localStorage.getItem("token");
      const response = await fetch("http://localhost:5102/api/auth/change-email", {
        method: "POST",
        headers: { 
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        },
        body: JSON.stringify({ newEmail })
      });

      if (response.ok) {
          const resData = await response.json();
          setEmailStatus({ type: 'success', message: resData.message });
          setAccountInfo((prev: any) => ({ ...prev, userEmail: newEmail }));
          // Update localstorage so sidebar might reflect it if needed
          const up = JSON.parse(localStorage.getItem("user") || "{}");
          localStorage.setItem("user", JSON.stringify({...up, userEmail: newEmail}));
      } else {
          setEmailStatus({ type: 'error', message: await response.text() });
      }
    } catch (err) {
        setEmailStatus({ type: 'error', message: "Network connection failed." });
    } finally {
        setEmailSaving(false);
    }
  };

  const handleUpdatePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    setPasswordSaving(true);
    setPasswordStatus({ type: '', message: '' });

    if (passwordData.newPassword !== passwordData.confirmPassword) {
        setPasswordStatus({ type: 'error', message: "New passwords do not match." });
        setPasswordSaving(false);
        return;
    }

    try {
      const token = localStorage.getItem("token");
      const response = await fetch("http://localhost:5102/api/auth/change-password", {
        method: "POST",
        headers: { 
            "Authorization": `Bearer ${token}`,
            "Content-Type": "application/json"
        },
        body: JSON.stringify({ 
            currentPassword: passwordData.currentPassword, 
            newPassword: passwordData.newPassword 
        })
      });

      if (response.ok) {
          const resData = await response.json();
          setPasswordStatus({ type: 'success', message: resData.message });
          setPasswordData({ currentPassword: "", newPassword: "", confirmPassword: "" });
      } else {
          setPasswordStatus({ type: 'error', message: await response.text() });
      }
    } catch (err) {
        setPasswordStatus({ type: 'error', message: "Network connection failed." });
    } finally {
        setPasswordSaving(false);
    }
  };

  const getRoleName = (roleId?: number) => {
    if (roleId === 1) return "System Administrator";
    if (roleId === 2) return "Staff Account";
    if (roleId === 3) return "Standard User";
    return "Unknown Role";
  };

  if (loading) {
      return (
          <div className="flex h-64 items-center justify-center">
              <Loader2 className="animate-spin text-green-600" size={32} />
          </div>
      );
  }

  return (
    <div className="space-y-6 animate-fade-in max-w-5xl mx-auto">
      <div>
        <h1 className="text-3xl font-bold text-gray-900 dark:text-white tracking-tight">Account Settings</h1>
        <p className="text-gray-500 dark:text-gray-400 mt-1">Manage your identity mappings and security credentials.</p>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        
        {/* Account Info Profile Card */}
        <div className="lg:col-span-1 space-y-6">
            <div className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 overflow-hidden">
                <div className="h-24 bg-gradient-to-r from-green-500 to-violet-600 relative overflow-hidden">
                    <div className="absolute inset-0 bg-white/10 opacity-20 bg-[radial-gradient(#fff_1px,transparent_1px)] [background-size:16px_16px]" />
                </div>
                <div className="px-6 pb-6 relative">
                    <div className="w-20 h-20 bg-white dark:bg-zinc-900 p-1.5 rounded-full -mt-10 mb-4 shadow-lg">
                        <div className="w-full h-full bg-green-100 dark:bg-green-900/50 rounded-full flex items-center justify-center text-2xl font-bold text-green-600 dark:text-green-400">
                            {accountInfo?.username?.charAt(0).toUpperCase() || "U"}
                        </div>
                    </div>
                    <h2 className="text-xl font-bold text-gray-900 dark:text-white capitalize">{accountInfo?.username}</h2>
                    <p className="text-sm text-gray-500 dark:text-gray-400 mb-4">{accountInfo?.userEmail || "No email assigned"}</p>
                    
                    <div className="space-y-3 py-4 border-t border-gray-100 dark:border-white/5">
                        <div className="flex items-center text-sm text-gray-600 dark:text-gray-400">
                            <ShieldCheck size={16} className="mr-3 text-green-500" />
                            <span className="font-medium text-gray-900 dark:text-gray-200">
                                {getRoleName(accountInfo?.userRoleId)}
                            </span>
                        </div>
                        <div className="flex items-center text-sm text-gray-600 dark:text-gray-400">
                            <User size={16} className="mr-3 text-green-500" />
                            Registry ID: #{accountInfo?.userId}
                        </div>
                    </div>
                </div>
            </div>
        </div>

        {/* Security & Config Forms */}
        <div className="lg:col-span-2 space-y-6">
            
            {/* Update Email Form */}
            <form onSubmit={handleUpdateEmail} className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 p-6 animate-slide-up">
                <h3 className="text-lg font-bold text-gray-900 dark:text-white mb-1 flex items-center gap-2">
                    <Mail size={18} className="text-green-500" /> Update Email Address
                </h3>
                <p className="text-sm text-gray-500 dark:text-gray-400 mb-6 border-b border-gray-100 dark:border-white/5 pb-4">
                    Change the email address used for accounting notifications and identity recovery.
                </p>

                {emailStatus.message && (
                    <div className={`p-3 rounded-lg text-sm mb-4 font-medium ${emailStatus.type === 'success' ? 'bg-emerald-50 text-emerald-600 dark:bg-emerald-500/10 dark:text-emerald-400' : 'bg-red-50 text-red-600 dark:bg-red-500/10 dark:text-red-400'}`}>
                        {emailStatus.message}
                    </div>
                )}

                <div className="max-w-md space-y-4">
                    <div className="space-y-1.5">
                        <label className="text-sm font-semibold text-gray-700 dark:text-gray-300 ml-1">New Email Address</label>
                        <input
                            type="email"
                            value={newEmail}
                            onChange={(e) => setNewEmail(e.target.value)}
                            required
                            className="w-full px-4 py-2.5 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl focus:outline-none focus:ring-2 focus:ring-green-500/50 focus:border-green-500 transition-all text-sm text-gray-900 dark:text-white"
                            placeholder="Enter your new email"
                        />
                    </div>
                    <button
                        type="submit"
                        disabled={emailSaving}
                        className="flex items-center gap-2 px-5 py-2.5 bg-green-600 hover:bg-green-700 active:bg-green-800 text-white font-medium rounded-xl transition shadow-md shadow-green-600/20 disabled:opacity-70"
                    >
                        {emailSaving ? <Loader2 className="animate-spin" size={18} /> : <Save size={18} />} Update Email
                    </button>
                </div>
            </form>

            {/* Change Password Form */}
            <form onSubmit={handleUpdatePassword} className="bg-white dark:bg-zinc-900 rounded-2xl shadow-sm border border-gray-100 dark:border-white/5 p-6 animate-slide-up" style={{ animationDelay: '50ms' }}>
                <h3 className="text-lg font-bold text-gray-900 dark:text-white mb-1 flex items-center gap-2">
                    <Lock size={18} className="text-green-500" /> Change Password
                </h3>
                <p className="text-sm text-gray-500 dark:text-gray-400 mb-6 border-b border-gray-100 dark:border-white/5 pb-4">
                    Ensure your account is using a long, random password to stay secure.
                </p>

                {passwordStatus.message && (
                    <div className={`p-3 rounded-lg text-sm mb-4 font-medium ${passwordStatus.type === 'success' ? 'bg-emerald-50 text-emerald-600 dark:bg-emerald-500/10 dark:text-emerald-400' : 'bg-red-50 text-red-600 dark:bg-red-500/10 dark:text-red-400'}`}>
                        {passwordStatus.message}
                    </div>
                )}

                <div className="max-w-md space-y-4">
                    <div className="space-y-1.5">
                        <label className="text-sm font-semibold text-gray-700 dark:text-gray-300 ml-1">Current Password</label>
                        <input
                            type="password"
                            value={passwordData.currentPassword}
                            onChange={(e) => setPasswordData(prev => ({...prev, currentPassword: e.target.value}))}
                            required
                            className="w-full px-4 py-2.5 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl focus:outline-none focus:ring-2 focus:ring-green-500/50 focus:border-green-500 transition-all text-sm text-gray-900 dark:text-white"
                        />
                    </div>
                    <div className="space-y-1.5">
                        <label className="text-sm font-semibold text-gray-700 dark:text-gray-300 ml-1">New Password</label>
                        <input
                            type="password"
                            value={passwordData.newPassword}
                            onChange={(e) => setPasswordData(prev => ({...prev, newPassword: e.target.value}))}
                            required
                            className="w-full px-4 py-2.5 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl focus:outline-none focus:ring-2 focus:ring-green-500/50 focus:border-green-500 transition-all text-sm text-gray-900 dark:text-white"
                        />
                    </div>
                    <div className="space-y-1.5">
                        <label className="text-sm font-semibold text-gray-700 dark:text-gray-300 ml-1">Confirm New Password</label>
                        <input
                            type="password"
                            value={passwordData.confirmPassword}
                            onChange={(e) => setPasswordData(prev => ({...prev, confirmPassword: e.target.value}))}
                            required
                            className="w-full px-4 py-2.5 bg-gray-50 dark:bg-zinc-950 border border-gray-200 dark:border-white/10 rounded-xl focus:outline-none focus:ring-2 focus:ring-green-500/50 focus:border-green-500 transition-all text-sm text-gray-900 dark:text-white"
                        />
                    </div>
                    <button
                        type="submit"
                        disabled={passwordSaving}
                        className="flex items-center gap-2 px-5 py-2.5 bg-green-600 hover:bg-green-700 active:bg-green-800 text-white font-medium rounded-xl transition shadow-md shadow-green-600/20 disabled:opacity-70 mt-4"
                    >
                        {passwordSaving ? <Loader2 className="animate-spin" size={18} /> : <Save size={18} />} Update Password
                    </button>
                </div>
            </form>

        </div>
      </div>
    </div>
  );
}
