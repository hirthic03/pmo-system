import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { projectsApi } from '@/api/projects';
import { useSignalR } from './useSignalR';
import toast from 'react-hot-toast';

export const useProjectDashboard = (projectId: string) => {
  const queryClient = useQueryClient();
  const signalR = useSignalR();

  const query = useQuery({
    queryKey: ['projectDashboard', projectId],
    queryFn: () => projectsApi.getDashboard(projectId),
    enabled: !!projectId,
    refetchInterval: 60000, // Refresh every minute
  });

  useEffect(() => {
    if (projectId) {
      signalR.subscribeToProject(projectId);

      signalR.onProjectUpdated((data) => {
        queryClient.invalidateQueries({ queryKey: ['projectDashboard', projectId] });
        toast.success('Dashboard updated');
      });

      signalR.onMetricsRecalculated((data) => {
        queryClient.invalidateQueries({ queryKey: ['projectDashboard', projectId] });
      });
    }

    return () => {
      if (projectId) {
        signalR.unsubscribeFromProject(projectId);
      }
    };
  }, [projectId, signalR, queryClient]);

  return query;
};