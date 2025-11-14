import { apiClient } from './client';
import { Document, ExtractedField } from '@/types';

export const documentsApi = {
  upload: (projectId: string, file: File, description?: string, onProgress?: (progress: number) => void) => {
    const formData = new FormData();
    formData.append('projectId', projectId);
    formData.append('file', file);
    if (description) {
      formData.append('description', description);
    }
    
    return apiClient.upload<Document>('/documents/upload', formData, onProgress);
  },
  
  getById: (id: string) => apiClient.get<Document>(`/documents/${id}`),
  
  getExtractedFields: (id: string) => apiClient.get<ExtractedField[]>(`/documents/${id}/fields`),
  
  retry: (id: string) => apiClient.post<void>(`/documents/${id}/retry`),
  
  download: (id: string) => {
    window.open(`${import.meta.env.VITE_API_URL || '/api'}/documents/${id}/download`, '_blank');
  },
};