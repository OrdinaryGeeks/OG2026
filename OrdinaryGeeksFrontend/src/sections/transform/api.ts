import { api } from '@/api/client';

export interface ProgressPhoto {
  progressPhotoId: number;
  objectKey: string;
  pose?: string | null;
  bodyweightLbs?: number | null;
  notes?: string | null;
  width?: number | null;
  height?: number | null;
  sizeBytes?: number | null;
  contentType?: string | null;
  capturedAt?: string | null;
  createdAt: string;
  viewUrl: string;
  viewUrlExpiresAt: string;
}

export interface CreateUploadUrlResponse {
  progressPhotoId: number;
  objectKey: string;
  uploadUrl: string;
  uploadMethod: string;
  expiresAt: string;
}

export interface ConfirmUploadRequest {
  sizeBytes?: number;
  width?: number;
  height?: number;
  pose?: string;
  bodyweightLbs?: number;
  notes?: string;
  capturedAt?: string;
}

export const transformApi = {
  list: (pose?: string) =>
    api
      .get<ProgressPhoto[]>('/api/transform/photos', { params: pose ? { pose } : {} })
      .then((r) => r.data),

  getOne: (id: number) =>
    api.get<ProgressPhoto>(`/api/transform/photos/${id}`).then((r) => r.data),

  createUploadUrl: (contentType: string, extension?: string) =>
    api
      .post<CreateUploadUrlResponse>('/api/transform/photos/upload-url', { contentType, extension })
      .then((r) => r.data),

  confirm: (id: number, body: ConfirmUploadRequest) =>
    api.post<ProgressPhoto>(`/api/transform/photos/${id}/confirm`, body).then((r) => r.data),

  update: (id: number, body: { pose?: string; bodyweightLbs?: number; notes?: string; capturedAt?: string }) =>
    api.patch<ProgressPhoto>(`/api/transform/photos/${id}`, body).then((r) => r.data),

  remove: (id: number) => api.delete(`/api/transform/photos/${id}`).then((r) => r.data),
};

export async function uploadProgressPhoto(file: File, meta: ConfirmUploadRequest): Promise<ProgressPhoto> {
  const ext = file.name.includes('.') ? file.name.split('.').pop() : undefined;
  const presign = await transformApi.createUploadUrl(file.type || 'image/jpeg', ext);

  const put = await fetch(presign.uploadUrl, {
    method: presign.uploadMethod,
    headers: { 'Content-Type': file.type || 'image/jpeg' },
    body: file,
  });
  if (!put.ok) {
    throw new Error(`R2 upload failed: ${put.status} ${await put.text()}`);
  }

  return await transformApi.confirm(presign.progressPhotoId, {
    sizeBytes: file.size,
    ...meta,
  });
}
