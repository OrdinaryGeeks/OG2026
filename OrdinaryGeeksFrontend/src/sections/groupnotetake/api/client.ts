// Thin section-specific wrappers over the shared axios client. The shared
// client (src/api/client.ts) attaches the bearer token; this file only
// builds URLs under the section prefix.
//
// All mutating verbs are POST with sub-segments (no bare PUT/DELETE) so
// IIS WebDAV cannot intercept on WinHost — same rule the backend
// controllers follow. See ARCHITECTURE.md §6.

import { api } from '@/api/client';
import type {
  StudyGroup, GroupMember, Note, Question, QuestionReply,
  QuizAlert, AssignmentUpdate, AssignmentChangeType,
} from '../types';

const base = '/api/groupnotetake';

// ─────────── Groups ───────────

export const groupsApi = {
  listMine: async (): Promise<StudyGroup[]> =>
    (await api.get(`${base}/groups`)).data,

  create: async (name: string): Promise<StudyGroup> =>
    (await api.post(`${base}/groups`, { name })).data,

  join: async (joinCode: string): Promise<StudyGroup> =>
    (await api.post(`${base}/groups/join`, { joinCode })).data,

  leave: async (groupId: string): Promise<void> => {
    await api.post(`${base}/groups/${groupId}/leave`);
  },

  remove: async (groupId: string): Promise<void> => {
    await api.post(`${base}/groups/${groupId}/delete`);
  },

  members: async (groupId: string): Promise<GroupMember[]> =>
    (await api.get(`${base}/groups/${groupId}/members`)).data,
};

// ─────────── Notes ───────────

export const notesApi = {
  list: async (groupId: string, className?: string): Promise<Note[]> => {
    const params = className ? { className } : undefined;
    return (await api.get(`${base}/groups/${groupId}/notes`, { params })).data;
  },

  get: async (groupId: string, noteId: string): Promise<Note> =>
    (await api.get(`${base}/groups/${groupId}/notes/${noteId}`)).data,

  create: async (
    groupId: string,
    payload: { className?: string; title: string; body: string },
  ): Promise<Note> =>
    (await api.post(`${base}/groups/${groupId}/notes`, payload)).data,

  update: async (
    groupId: string,
    noteId: string,
    payload: { className?: string; title: string; body: string },
  ): Promise<Note> =>
    (await api.post(`${base}/groups/${groupId}/notes/${noteId}/edit`, payload)).data,

  remove: async (groupId: string, noteId: string): Promise<void> => {
    await api.post(`${base}/groups/${groupId}/notes/${noteId}/delete`);
  },
};

// ─────────── Questions ───────────

export const questionsApi = {
  list: async (groupId: string): Promise<Question[]> =>
    (await api.get(`${base}/groups/${groupId}/questions`)).data,

  ask: async (groupId: string, payload: { className?: string; body: string }): Promise<Question> =>
    (await api.post(`${base}/groups/${groupId}/questions`, payload)).data,

  replies: async (groupId: string, questionId: string): Promise<QuestionReply[]> =>
    (await api.get(`${base}/groups/${groupId}/questions/${questionId}/replies`)).data,

  reply: async (
    groupId: string,
    questionId: string,
    body: string,
  ): Promise<QuestionReply> =>
    (await api.post(`${base}/groups/${groupId}/questions/${questionId}/replies`, { body })).data,
};

// ─────────── Quiz alerts ───────────

export const quizAlertsApi = {
  list: async (groupId: string): Promise<QuizAlert[]> =>
    (await api.get(`${base}/groups/${groupId}/quiz-alerts`)).data,

  create: async (
    groupId: string,
    payload: { className: string; description: string; expectedAt: string | null },
  ): Promise<QuizAlert> =>
    (await api.post(`${base}/groups/${groupId}/quiz-alerts`, payload)).data,
};

// ─────────── Assignment updates ───────────

export const assignmentUpdatesApi = {
  list: async (groupId: string): Promise<AssignmentUpdate[]> =>
    (await api.get(`${base}/groups/${groupId}/assignment-updates`)).data,

  create: async (
    groupId: string,
    payload: {
      className: string;
      assignmentName: string;
      changeType: AssignmentChangeType;
      description: string;
      newDueDate: string | null;
    },
  ): Promise<AssignmentUpdate> =>
    (await api.post(`${base}/groups/${groupId}/assignment-updates`, payload)).data,
};

// ─────────── Devices (FCM push) ───────────

export const devicesApi = {
  register: async (fcmToken: string, platform: 'ios' | 'android' | 'web' = 'web'): Promise<void> => {
    await api.post(`${base}/devices`, { fcmToken, platform });
  },
  unregister: async (fcmToken: string): Promise<void> => {
    await api.post(`${base}/devices/unregister`, { fcmToken });
  },
};
