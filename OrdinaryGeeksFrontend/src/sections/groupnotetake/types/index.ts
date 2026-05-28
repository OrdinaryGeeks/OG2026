// Mirror of the C# DTOs in OrdinaryGeeks.Api/Controllers/GroupNoteTake/*.
// Keep field names exactly in sync — the API serializes with camelCase
// (configured in Program.cs), so types match what comes off the wire.

export interface StudyGroup {
  id: string;
  name: string;
  joinCode: string;
  role: 'owner' | 'member';
  memberCount: number;
  createdAt: string;
}

export interface GroupMember {
  userId: string;
  displayName: string;
  role: 'owner' | 'member';
  joinedAt: string;
}

export interface Note {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string;
  className: string | null;
  title: string;
  body: string;
  createdAt: string;
  updatedAt: string;
}

export interface Question {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string;
  className: string | null;
  body: string;
  createdAt: string;
  replyCount: number;
}

export interface QuestionReply {
  id: string;
  questionId: string;
  authorId: string;
  authorDisplayName: string;
  body: string;
  createdAt: string;
}

export interface QuizAlert {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string;
  className: string;
  description: string;
  expectedAt: string | null;
  createdAt: string;
}

export type AssignmentChangeType = 'due_date' | 'scope' | 'other';

export interface AssignmentUpdate {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string;
  className: string;
  assignmentName: string;
  changeType: AssignmentChangeType;
  description: string;
  newDueDate: string | null;
  createdAt: string;
}
