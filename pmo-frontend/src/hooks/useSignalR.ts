import { useEffect } from 'react';
import { signalRService } from '@/services/signalr.service';
import { useAuthStore } from '@/stores/auth.store';

export const useSignalR = () => {
  const isAuthenticated = useAuthStore((state) => state.isAuthenticated);

  useEffect(() => {
    if (isAuthenticated) {
      signalRService.connectToProjectHub();
      signalRService.connectToDocumentHub();
    }

    return () => {
      signalRService.disconnect();
    };
  }, [isAuthenticated]);

  return signalRService;
};