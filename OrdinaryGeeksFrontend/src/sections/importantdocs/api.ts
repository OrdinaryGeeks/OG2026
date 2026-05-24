import { api } from '@/api/client';

export interface DocumentSummary {
  id: number;
  description: string;
  contentType: string;
  fileName?: string | null;
  sizeBytes: number;
  hasPassword: boolean;
  createdAt: string;
  updatedAt: string;
}

export const importantDocsApi = {
  list: () => api.get<DocumentSummary[]>('/api/important-docs').then((r) => r.data),

  getOne: (id: number) =>
    api.get<DocumentSummary>(`/api/important-docs/${id}`).then((r) => r.data),

  upload: async (
    file: File | Blob,
    fileName: string,
    description: string,
    password?: string,
  ): Promise<DocumentSummary> => {
    const form = new FormData();
    form.append('file', file, fileName);
    form.append('description', description);
    form.append('fileName', fileName);
    if (password) form.append('password', password);
    const res = await api.post<DocumentSummary>('/api/important-docs', form, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  unlock: (id: number, password?: string) =>
    api.post(`/api/important-docs/${id}/unlock`, { password }).then((r) => r.status === 200),

  /**
   * Downloads decrypted bytes. Returns a Blob the caller can render or
   * present as a download. Throws with status 401 when the password is
   * missing or wrong — caller should re-prompt.
   */
  download: async (id: number, password?: string): Promise<{ blob: Blob; contentType: string }> => {
    const res = await api.post(`/api/important-docs/${id}/content`, { password }, {
      responseType: 'blob',
    });
    const blob = res.data as Blob;
    const contentType = (res.headers['content-type'] as string | undefined) ?? blob.type ?? 'application/octet-stream';
    return { blob, contentType };
  },

  updateDescription: (id: number, description: string) =>
    api.patch<DocumentSummary>(`/api/important-docs/${id}`, { description }).then((r) => r.data),

  remove: (id: number) => api.delete(`/api/important-docs/${id}`).then((r) => r.data),
};
