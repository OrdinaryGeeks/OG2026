import axios from 'axios';
import { api } from '@/api/client';

export type GoalStatus = 'active' | 'completed' | 'archived';
export type Visibility = 'private' | 'friends';

export interface Goal {
  id: string;
  ownerId: string;
  title: string;
  description: string;
  category: string;
  status: GoalStatus;
  isGroup: boolean;
  visibility: Visibility;
  inviteCode?: string | null;
  targetDate?: string | null;
  createdAt: string;
  completedAt?: string | null;
  participantCount: number;
  callerRole?: 'owner' | 'member' | null;
}

export interface Participant {
  id: string;
  goalId: string;
  userId: string;
  displayName?: string | null;
  role: 'owner' | 'member';
  joinedAt: string;
}

export interface Photo {
  id: string;
  updateId: string;
  objectKey: string;
  contentType?: string | null;
  width?: number | null;
  height?: number | null;
  sizeBytes?: number | null;
  createdAt: string;
  url: string;
  urlExpiresAt: string;
}

export interface GoalUpdate {
  id: string;
  goalId: string;
  goalTitle?: string | null;
  authorId: string;
  authorDisplayName?: string | null;
  body: string;
  createdAt: string;
  photos: Photo[];
  commentCount: number;
}

export interface Comment {
  id: string;
  updateId: string;
  authorId: string;
  authorDisplayName?: string | null;
  body: string;
  createdAt: string;
}

export interface Friend {
  userId: string;
  displayName?: string | null;
  email?: string | null;
  friendsSince: string;
}

export interface FriendRequest {
  id: string;
  direction: 'incoming' | 'outgoing';
  userId: string;
  displayName?: string | null;
  email?: string | null;
  createdAt: string;
}

export interface UserSearchResult {
  userId: string;
  displayName?: string | null;
  email?: string | null;
  relationshipStatus: 'none' | 'friends' | 'request_sent' | 'request_received';
}

interface UploadUrlResponse {
  photoId: string;
  objectKey: string;
  uploadUrl: string;
  uploadMethod: string;
  expiresAt: string;
}

export interface CreateGoalBody {
  title: string;
  description?: string;
  category?: string;
  isGroup: boolean;
  visibility?: Visibility;
  targetDate?: string | null;
}

const base = '/api/goals';

export const goalsApi = {
  // Goals
  listGoals: (status?: GoalStatus) =>
    api.get<Goal[]>(base, { params: { status } }).then((r) => r.data),
  getGoal: (id: string) => api.get<Goal>(`${base}/${id}`).then((r) => r.data),
  createGoal: (body: CreateGoalBody) => api.post<Goal>(base, body).then((r) => r.data),
  editGoal: (id: string, body: Omit<CreateGoalBody, 'isGroup'>) =>
    api.post<Goal>(`${base}/${id}/update`, body).then((r) => r.data),
  completeGoal: (id: string) => api.post<Goal>(`${base}/${id}/complete`).then((r) => r.data),
  deleteGoal: (id: string) => api.post<void>(`${base}/${id}/delete`).then((r) => r.data),
  participants: (id: string) =>
    api.get<Participant[]>(`${base}/${id}/participants`).then((r) => r.data),
  joinByCode: (inviteCode: string) =>
    api.post<Goal>(`${base}/join`, { inviteCode }).then((r) => r.data),
  inviteFriend: (id: string, userId: string) =>
    api.post<void>(`${base}/${id}/invite`, { userId }).then((r) => r.data),
  rotateInvite: (id: string) =>
    api.post<Goal>(`${base}/${id}/rotate-invite`).then((r) => r.data),
  leaveGoal: (id: string) => api.post<void>(`${base}/${id}/leave`).then((r) => r.data),

  // Updates (posts)
  listUpdates: (goalId: string, take = 50) =>
    api.get<GoalUpdate[]>(`${base}/${goalId}/updates`, { params: { take } }).then((r) => r.data),
  getUpdate: (updateId: string) =>
    api.get<GoalUpdate>(`${base}/updates/${updateId}`).then((r) => r.data),
  createUpdate: (goalId: string, body: string) =>
    api.post<GoalUpdate>(`${base}/${goalId}/updates`, { body }).then((r) => r.data),
  deleteUpdate: (updateId: string) =>
    api.post<void>(`${base}/updates/${updateId}/delete`).then((r) => r.data),
  deletePhoto: (photoId: string) =>
    api.post<void>(`${base}/photos/${photoId}/delete`).then((r) => r.data),

  // Comments
  listComments: (updateId: string) =>
    api.get<Comment[]>(`${base}/updates/${updateId}/comments`).then((r) => r.data),
  addComment: (updateId: string, body: string) =>
    api.post<Comment>(`${base}/updates/${updateId}/comments`, { body }).then((r) => r.data),
  deleteComment: (updateId: string, commentId: string) =>
    api.post<void>(`${base}/updates/${updateId}/comments/${commentId}/delete`).then((r) => r.data),

  // Friends
  listFriends: () => api.get<Friend[]>(`${base}/friends`).then((r) => r.data),
  listRequests: () => api.get<FriendRequest[]>(`${base}/friends/requests`).then((r) => r.data),
  searchUsers: (q: string) =>
    api.get<UserSearchResult[]>(`${base}/friends/search`, { params: { q } }).then((r) => r.data),
  sendRequest: (addresseeId: string) =>
    api.post<void>(`${base}/friends/request`, { addresseeId }).then((r) => r.data),
  acceptRequest: (id: string) =>
    api.post<void>(`${base}/friends/requests/${id}/accept`).then((r) => r.data),
  declineRequest: (id: string) =>
    api.post<void>(`${base}/friends/requests/${id}/decline`).then((r) => r.data),
  removeFriend: (userId: string) =>
    api.post<void>(`${base}/friends/${userId}/remove`).then((r) => r.data),

  // Feed
  feed: (take = 30, before?: string) =>
    api.get<GoalUpdate[]>(`${base}/feed`, { params: { take, before } }).then((r) => r.data),

  /**
   * Attach a photo to an update: ask for a presigned PUT, upload the bytes
   * straight to R2 (no bearer token — that's not part of the signature), then
   * confirm so the row leaves pending state and shows up on the post.
   */
  async uploadPhoto(updateId: string, file: File): Promise<Photo> {
    const ext = file.name.includes('.') ? file.name.split('.').pop() : undefined;
    const { data: presign } = await api.post<UploadUrlResponse>(
      `${base}/updates/${updateId}/photos/upload-url`,
      { contentType: file.type || 'image/jpeg', extension: ext },
    );
    await axios.put(presign.uploadUrl, file, { headers: { 'Content-Type': file.type || 'image/jpeg' } });
    const { data } = await api.post<Photo>(`${base}/photos/${presign.photoId}/confirm`, {
      sizeBytes: file.size,
    });
    return data;
  },
};
