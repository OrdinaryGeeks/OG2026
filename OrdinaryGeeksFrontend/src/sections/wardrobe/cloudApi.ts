import { api } from '@/api/client';

/// Server-stored wardrobe photos uploaded from the Flutter app. Distinct from
/// the local-first ClothingItem store in this section — these rows live in
/// the Wardrobe backend module and reference Cloudflare R2 objects.
export interface CloudGarmentPhoto {
  garmentPhotoId: number;
  objectKey: string;
  caption?: string | null;
  category?: string | null;
  colorHex?: string | null;
  width?: number | null;
  height?: number | null;
  sizeBytes?: number | null;
  contentType?: string | null;
  createdAt: string;
  viewUrl: string;
  viewUrlExpiresAt: string;
}

export interface CreateUploadUrlResponse {
  garmentPhotoId: number;
  objectKey: string;
  uploadUrl: string;
  uploadMethod: string;
  expiresAt: string;
}

export interface ConfirmUploadRequest {
  sizeBytes?: number;
  width?: number;
  height?: number;
  caption?: string;
  category?: string;
  colorHex?: string;
}

export const wardrobeCloudApi = {
  list: (category?: string) =>
    api
      .get<CloudGarmentPhoto[]>('/api/wardrobe/photos', { params: category ? { category } : {} })
      .then((r) => r.data),

  getOne: (id: number) =>
    api.get<CloudGarmentPhoto>(`/api/wardrobe/photos/${id}`).then((r) => r.data),

  createUploadUrl: (contentType: string, extension?: string) =>
    api
      .post<CreateUploadUrlResponse>('/api/wardrobe/photos/upload-url', { contentType, extension })
      .then((r) => r.data),

  confirm: (id: number, body: ConfirmUploadRequest) =>
    api.post<CloudGarmentPhoto>(`/api/wardrobe/photos/${id}/confirm`, body).then((r) => r.data),

  update: (id: number, body: { caption?: string; category?: string; colorHex?: string }) =>
    api.patch<CloudGarmentPhoto>(`/api/wardrobe/photos/${id}`, body).then((r) => r.data),

  remove: (id: number) =>
    api.delete(`/api/wardrobe/photos/${id}`).then((r) => r.data),
};

/// Two-step browser upload: ask for a presigned URL, PUT the bytes straight to R2,
/// then call confirm. Mirrors the Flutter R2Uploader on purpose.
export async function uploadGarmentPhoto(file: File, meta: ConfirmUploadRequest): Promise<CloudGarmentPhoto> {
  const ext = file.name.includes('.') ? file.name.split('.').pop() : undefined;
  const presign = await wardrobeCloudApi.createUploadUrl(file.type || 'image/jpeg', ext);

  const put = await fetch(presign.uploadUrl, {
    method: presign.uploadMethod,
    headers: { 'Content-Type': file.type || 'image/jpeg' },
    body: file,
  });
  if (!put.ok) {
    throw new Error(`R2 upload failed: ${put.status} ${await put.text()}`);
  }

  return await wardrobeCloudApi.confirm(presign.garmentPhotoId, {
    sizeBytes: file.size,
    ...meta,
  });
}
