import type { Metadata } from "next";
import { Inter, Teko, JetBrains_Mono } from "next/font/google";
import "./globals.css";

const inter = Inter({ subsets: ["latin"], variable: "--font-sans" });
const teko = Teko({ subsets: ["latin"], weight: ["400", "500", "600", "700"], variable: "--font-teko" });
const jbMono = JetBrains_Mono({ subsets: ["latin"], variable: "--font-mono" });

export const metadata: Metadata = {
  title: "Guns API | Tactical Dashboard",
  description: "Secure Command Center for Firearms Inventory Management",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="en" className="dark">
      <body className={`${inter.variable} ${teko.variable} ${jbMono.variable} font-sans antialiased bg-zinc-950 text-gray-100 min-h-screen custom-bg-pattern`}>
        {children}
      </body>
    </html>
  );
}
