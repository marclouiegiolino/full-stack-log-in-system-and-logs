"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { Lock, User, Loader2, ArrowRight, ShieldCheck, Mail, UserPlus, KeyRound } from "lucide-react";

export default function LoginPage() {
  const router = useRouter();
  
  // Form modes: "login" | "register" | "reset"
  const [view, setView] = useState<"login" | "register" | "reset">("login");
  
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState(""); // Used for password and newPassword
  const [email, setEmail] = useState("");
  
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError("");
    setSuccess("");

    try {
      let endpoint = "";
      let payload = {};

      if (view === "login") {
          endpoint = "http://localhost:5102/api/auth/login";
          payload = { username, password };
      } else if (view === "register") {
          endpoint = "http://localhost:5102/api/auth/register";
          payload = { username, password, email };
      } else if (view === "reset") {
          endpoint = "http://localhost:5102/api/auth/reset-password";
          payload = { email, newPassword: password };
      }

      const response = await fetch(endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
        credentials: "include",   // allow server to set refresh_token cookie
      });

      if (!response.ok) {
        if (response.status === 401) {
            throw new Error("Incorrect username or password.");
        }
        
        let errorMsg = `An error occurred during ${view}.`;
        try {
            const data = await response.json();
            errorMsg = data.message || data || errorMsg;
        } catch {
            const text = await response.text();
            if (text) errorMsg = text;
        }
        throw new Error(errorMsg);
      }

      const data = await response.json();

      if (view === "reset") {
          setSuccess("Passcode successfully overridden. Return to login.");
          setView("login");
          setPassword("");
          setUsername("");
      } else if (data.token) {
          // Successfully logged in (or registered + auto login)
          localStorage.setItem("token", data.token);
          localStorage.setItem("user", JSON.stringify(data));
          if (data.expiresIn) localStorage.setItem("expiresIn", String(data.expiresIn));
          router.push("/dashboard");
      } else {
          setSuccess("Action successful. Proceed to login.");
          setView("login");
          setPassword("");
      }
    } catch (err: any) {
      if (err instanceof TypeError && err.message === "Failed to fetch") {
          setError("Unable to connect to the server. Please ensure the API is running.");
      } else {
          setError(err.message || "An unexpected error occurred.");
      }
    } finally {
      setLoading(false);
    }
  };

  const switchView = (e: React.MouseEvent, newView: "login" | "register" | "reset") => {
      e.preventDefault();
      setView(newView);
      setError("");
      setSuccess("");
      setPassword("");
  };

  return (
    <div className="min-h-screen w-full flex items-center justify-center bg-zinc-950 relative overflow-hidden font-sans custom-bg-pattern">
      {/* Background decorations */}
      <div className="absolute top-[-20%] left-[-10%] w-[50%] h-[50%] rounded-full bg-green-500/10 blur-[120px] pointer-events-none" />
      <div className="absolute bottom-[-20%] right-[-10%] w-[50%] h-[50%] rounded-full bg-slate-500/10 blur-[120px] pointer-events-none" />

      {/* Main card */}
      <div className="w-full max-w-md p-8 rounded-none border-t-2 border-green-500/50 glass-morphism animate-slide-up z-10 shadow-2xl pb-10">
        
        <div className="text-center mb-8">
          <div className="w-16 h-16 bg-black/50 text-green-500 rounded flex items-center justify-center mx-auto mb-4 border border-green-500/20 smooth-transition hover:scale-105 shadow-inner">
            <ShieldCheck size={36} />
          </div>
          <h1 className="text-4xl font-heading tracking-widest text-white uppercase mt-2">
              {view === "register" ? "CREATE CLEARANCE" : view === "reset" ? "PASSCODE OVERRIDE" : "ARMORY LOGIN"}
          </h1>
          <p className="text-sm text-gray-400 mt-1 uppercase tracking-widest">
              {view === "register" ? "Register new operator identity" : view === "reset" ? "Reset lost authorization code" : "Authenticate to access terminal"}
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-5">
          {error && (
            <div className="p-4 bg-red-950/30 border-l-4 border-red-500 text-red-400 text-sm font-medium animate-fade-in flex items-start gap-3">
               <div className="mt-0.5">⚠️</div>
               <div>{error}</div>
            </div>
          )}

          {success && (
            <div className="p-4 bg-green-950/30 border-l-4 border-green-500 text-green-400 text-sm font-medium animate-fade-in flex items-start gap-3">
               <div className="mt-0.5">✅</div>
               <div>{success}</div>
            </div>
          )}

          {(view === "login" || view === "register") && (
            <div className="space-y-1 animate-fade-in">
              <label className="text-xs uppercase font-bold tracking-widest text-gray-400 ml-1">Username</label>
              <div className="relative group">
                <div className="absolute inset-y-0 left-0 pl-4 flex items-center pointer-events-none text-gray-500 group-focus-within:text-green-500 transition-colors">
                  <User size={18} />
                </div>
                <input
                  type="text"
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  className="w-full pl-11 pr-4 py-3.5 bg-black/40 border border-white/5 rounded-none focus:outline-none focus:ring-0 focus:border-green-500 transition-all text-sm font-mono text-white placeholder-gray-600"
                  placeholder="USERNAME"
                  required
                />
              </div>
            </div>
          )}

          {(view === "register" || view === "reset") && (
             <div className="space-y-1 animate-fade-in">
               <label className="text-xs uppercase font-bold tracking-widest text-gray-400 ml-1">Comm Link (Email)</label>
               <div className="relative group">
                 <div className="absolute inset-y-0 left-0 pl-4 flex items-center pointer-events-none text-gray-500 group-focus-within:text-green-500 transition-colors">
                   <Mail size={18} />
                 </div>
                 <input
                   type="email"
                   value={email}
                   onChange={(e) => setEmail(e.target.value)}
                   className="w-full pl-11 pr-4 py-3.5 bg-black/40 border border-white/5 rounded-none focus:outline-none focus:ring-0 focus:border-green-500 transition-all text-sm font-mono text-white placeholder-gray-600"
                   placeholder="EMAIL ADDRESS"
                   required
                 />
               </div>
             </div>
          )}

          <div className="space-y-1 animate-fade-in">
            <label className="text-xs uppercase font-bold tracking-widest text-gray-400 ml-1">
                {view === "reset" ? "New Passcode" : "Passcode"}
            </label>
            <div className="relative group">
              <div className="absolute inset-y-0 left-0 pl-4 flex items-center pointer-events-none text-gray-500 group-focus-within:text-green-500 transition-colors">
                <Lock size={18} />
              </div>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                className="w-full pl-11 pr-4 py-3.5 bg-black/40 border border-white/5 rounded-none focus:outline-none focus:ring-0 focus:border-green-500 transition-all text-sm font-mono text-white placeholder-gray-600"
                placeholder="••••••••"
                required
              />
            </div>
          </div>

          {view === "login" && (
              <div className="flex items-center justify-between mt-2 px-1 animate-fade-in">
                <label className="flex items-center gap-2 cursor-pointer">
                  <input type="checkbox" className="rounded-none border-gray-600 text-green-500 focus:ring-green-500 bg-black h-4 w-4" />
                  <span className="text-xs uppercase tracking-wider text-gray-400">Remember me</span>
                </label>
                <a href="#" onClick={(e) => switchView(e, "reset")} className="text-xs uppercase tracking-wider text-green-500 hover:text-green-400 font-bold transition-colors">
                  Reset password
                </a>
              </div>
          )}

          <button
            type="submit"
            disabled={loading}
            className="w-full mt-6 flex items-center justify-center gap-2 bg-green-600 hover:bg-green-500 active:bg-green-700 text-black font-bold uppercase tracking-widest py-3.5 px-4 rounded-none transition-all disabled:opacity-70 disabled:cursor-not-allowed group"
          >
            {loading ? (
              <Loader2 className="animate-spin text-black" size={20} />
            ) : view === "register" ? (
              <>
                Register
                <UserPlus size={18} className="group-hover:scale-110 transition-transform" />
              </>
            ) : view === "reset" ? (
              <>
                Override Protocol
                <KeyRound size={18} className="group-hover:scale-110 transition-transform" />
              </>
            ) : (
              <>
                Authenticate
                <ArrowRight size={18} className="group-hover:translate-x-1 transition-transform" />
              </>
            )}
          </button>
        </form>

        <p className="text-center text-xs uppercase tracking-widest text-gray-500 mt-8">
          {view === "register" ? "Existing clearance?" : view === "reset" ? "Aborting override?" : "No authorization code?"}{" "}
          <button 
            type="button" 
            onClick={(e) => switchView(e, view === "login" ? "register" : "login")} 
            className="text-green-500 font-bold hover:underline ml-1"
          >
            {view === "login" ? "Register" : "Return to Login"}
          </button>
        </p>

      </div>
    </div>
  );
}
