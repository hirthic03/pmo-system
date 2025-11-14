import { apiClient } from './client';
import { Project, ProjectDashboard, Document } from '@/types';

export const projectsApi = {
  getAll: () => apiClient.get<Project[]>('/projects'),
  
  getById: (id: string) => apiClient.get<Project>(`/projects/${id}`),
  
  create: (data: Partial<Project>) => apiClient.post<Project>('/projects', data),
  
  update: (id: string, data: Partial<Project>) => apiClient.put<Project>(`/projects/${id}`, data),
  
  delete: (id: string) => apiClient.delete<void>(`/projects/${id}`),
  
  getDashboard: (id: string) => apiClient.get<ProjectDashboard>(`/projects/${id}/dashboard`),
  
  getDocuments: (projectId: string) => apiClient.get<Document[]>(`/documents/project/${projectId}`),
};