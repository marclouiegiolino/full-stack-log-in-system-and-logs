"use client";

import { useEffect, useRef, useCallback } from "react";
import * as signalR from "@microsoft/signalr";

type SignalREventHandlers = {
  onReceiveActivityLog?: (log: any) => void;
  onReceiveNotification?: (notification: any) => void;
  onReceiveAssignmentUpdate?: (assignment: any) => void;
  onReceiveAssignmentRemoval?: (id: number) => void;
};

export function useSignalR(handlers: SignalREventHandlers) {
  const connectionRef = useRef<signalR.HubConnection | null>(null);

  useEffect(() => {
    let isMounted = true;
    const token = localStorage.getItem("token");
    if (!token) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl("http://localhost:5102/dashboardHub", {
        accessTokenFactory: () => token,
      })
      .withAutomaticReconnect()
      // Use None to prevent Next.js from showing a giant red error overlay for expected strict-mode aborts
      .configureLogging(signalR.LogLevel.None)
      .build();

    if (handlers.onReceiveActivityLog) {
      connection.on("ReceiveActivityLog", handlers.onReceiveActivityLog);
    }
    if (handlers.onReceiveNotification) {
      connection.on("ReceiveNotification", handlers.onReceiveNotification);
    }
    if (handlers.onReceiveAssignmentUpdate) {
      connection.on("ReceiveAssignmentUpdate", handlers.onReceiveAssignmentUpdate);
    }
    if (handlers.onReceiveAssignmentRemoval) {
      connection.on("ReceiveAssignmentRemoval", handlers.onReceiveAssignmentRemoval);
    }

    connection.start().then(() => {
      if (!isMounted) {
        // Component unmounted while we were starting connection
        connection.stop();
        return;
      }
      connectionRef.current = connection;
    }).catch(err => {
      // Ignore strict-mode aborts
      if (err.message && err.message.includes("stopped during negotiation")) return;
      console.warn("SignalR connection failed:", err);
    });

    return () => {
      isMounted = false;
      if (connectionRef.current) {
        connectionRef.current.stop().catch(() => {});
        connectionRef.current = null;
      } else {
        // Stop any in-progress connection
        connection.stop().catch(() => {});
      }
    };
  }, []); // Empty dependency array, safe if handlers don't change during mount

  return connectionRef;
}
