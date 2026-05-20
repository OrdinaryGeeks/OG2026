import axios, { AxiosInstance, AxiosError } from 'axios';
import { useAuthStore } from '../../../auth/authStore';
import type {
  AuthInfo,
  CreateFoodItemRequest,
  CreateGroupRequest,
  CreatePostRequest,
  CreateReportRequest,
  ExerciseEntryDto,
  FoodItemDto,
  FullBackup,
  GroceryListDto,
  GroceryListItemDto,
  GroupChatMessage,
  GroupComment,
  GroupDetail,
  GroupJoinRequestDto,
  GroupMember,
  GroupPost,
  GroupSummary,
  ImportResult,
  MealEntryDto,
  MealPlanDetailDto,
  BrainTeaserDetail,
  BrainTeaserSummary,
  CrosswordCompletionResult,
  CrosswordDraft,
  CrosswordHintResponse,
  CrosswordHintWordResponse,
  CrosswordPlay,
  CrosswordPuzzleSummary,
  GenerateCrosswordResult,
  MealPlanSummaryDto,
  MindStats,
  MindWordList,
  PagedResponse,
  PlacedWord,
  ScrambleResult,
  SteepleEnrollment,
  SteepleLessonDetail,
  SteepleTrackDetail,
  SteepleTradition,
  SteepleTrackSummary,
  WordScramblePuzzle,
  WordSearchPuzzle,
  UpdateGroupRequest,
  UserMealPlan,
  UserSummary,
  WorkoutSessionDto,
} from '../types';

/**
 * Single source of truth for talking to the .NET API.
 *
 * Reads the base URL and JWT from localStorage so the app survives
 * browser refreshes; both are written by the auth context after login.
 */
class ApiClient {
  private http: AxiosInstance;

  constructor() {
    this.http = axios.create({
      timeout: 60_000,
      headers: { 'Content-Type': 'application/json' },
    });

    // Inject the shared session token on every request. Requests use relative
    // URLs so Vite's dev proxy (or the same origin in prod) handles routing.
    this.http.interceptors.request.use((config) => {
      const token = useAuthStore.getState().token;
      if (token) {
        config.headers = config.headers ?? {};
        config.headers['Authorization'] = `Bearer ${token}`;
      }
      return config;
    });

    // Surface 401s clearly so the auth context can drop the user back to login.
    this.http.interceptors.response.use(
      (r) => r,
      (err: AxiosError) => {
        if (err.response?.status === 401) {
          window.dispatchEvent(new Event('tlife:unauthorized'));
        }
        return Promise.reject(err);
      },
    );
  }

  // ── Auth ──────────────────────────────────────────────────────────────────

  async register(email: string, password: string, displayName?: string)
    : Promise<AuthInfo> {
    const { data } = await this.http.post<AuthInfo>('/api/tlife/auth/register', {
      email, password, displayName,
    });
    return data;
  }

  async login(email: string, password: string): Promise<AuthInfo> {
    const { data } = await this.http.post<AuthInfo>('/api/tlife/auth/login', {
      email, password,
    });
    return data;
  }

  async me(): Promise<AuthInfo> {
    const { data } = await this.http.get<AuthInfo>('/api/tlife/auth/me');
    return data;
  }

  // ── My foods ──────────────────────────────────────────────────────────────

  async listMyFoods(query?: string, page = 1, pageSize = 200) {
    const { data } = await this.http.get<PagedResponse<FoodItemDto>>(
      '/api/tlife/foods', {
        params: { q: query || undefined, page, pageSize },
      });
    return data;
  }

  async listGlobalFoods(query?: string, page = 1, pageSize = 200) {
    const { data } = await this.http.get<PagedResponse<FoodItemDto>>(
      '/api/tlife/foods/global', {
        params: { q: query || undefined, page, pageSize },
      });
    return data;
  }

  async createFood(req: CreateFoodItemRequest) {
    const { data } = await this.http.post<FoodItemDto>('/api/tlife/foods', req);
    return data;
  }

  async updateFood(id: string, req: CreateFoodItemRequest) {
    const { data } = await this.http.put<FoodItemDto>(
      `/api/tlife/foods/${id}`, req);
    return data;
  }

  async deleteFood(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/foods/${id}`);
  }

  // ── Workouts ──────────────────────────────────────────────────────────────

  async listSessions(from?: string, to?: string) {
    const { data } = await this.http.get<WorkoutSessionDto[]>(
      '/api/tlife/workouts/sessions', { params: { from, to } });
    return data;
  }

  async listExercises(name?: string, from?: string, to?: string) {
    const { data } = await this.http.get<ExerciseEntryDto[]>(
      '/api/tlife/workouts/exercises', { params: { name, from, to } });
    return data;
  }

  async deleteSession(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/workouts/sessions/${id}`);
  }

  async deleteExercise(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/workouts/exercises/${id}`);
  }

  // ── Meals ─────────────────────────────────────────────────────────────────

  async listMeals(from?: string, to?: string) {
    const { data } = await this.http.get<MealEntryDto[]>(
      '/api/tlife/meals', { params: { from, to } });
    return data;
  }

  async deleteMeal(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/meals/${id}`);
  }

  // ── Admin ─────────────────────────────────────────────────────────────────

  async listUsers(): Promise<UserSummary[]> {
    const { data } = await this.http.get<UserSummary[]>('/api/tlife/admin/users');
    return data;
  }

  async listUserFoods(userId: string, query?: string) {
    const { data } = await this.http.get<PagedResponse<FoodItemDto>>(
      `/api/tlife/admin/users/${userId}/foods`, {
        params: { q: query || undefined, pageSize: 500 },
      });
    return data;
  }

  async promoteFood(userFoodId: string): Promise<FoodItemDto> {
    const { data } = await this.http.post<FoodItemDto>(
      `/api/tlife/admin/promote/${userFoodId}`);
    return data;
  }

  async createGlobalFood(req: CreateFoodItemRequest) {
    const { data } = await this.http.post<FoodItemDto>(
      '/api/tlife/admin/global-foods', req);
    return data;
  }

  async updateGlobalFood(id: string, req: CreateFoodItemRequest) {
    const { data } = await this.http.put<FoodItemDto>(
      `/api/tlife/admin/global-foods/${id}`, req);
    return data;
  }

  async deleteGlobalFood(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/admin/global-foods/${id}`);
  }

  // ── Backup / Restore ──────────────────────────────────────────────────────

  /** Returns the raw JSON Blob so the browser can offer it as a download. */
  async exportBackup(): Promise<Blob> {
    const r = await this.http.get('/api/tlife/backup/export', {
      responseType: 'blob',
    });
    return r.data as Blob;
  }

  async exportUserBackup(userId: string): Promise<Blob> {
    const r = await this.http.get(`/api/tlife/backup/admin/${userId}`, {
      responseType: 'blob',
    });
    return r.data as Blob;
  }

  async importBackup(
    backup: FullBackup,
    options: { overwriteExisting?: boolean; replaceAll?: boolean } = {}
  ): Promise<ImportResult> {
    const params = new URLSearchParams();
    if (options.overwriteExisting !== undefined)
      params.set('overwriteExisting', String(options.overwriteExisting));
    if (options.replaceAll !== undefined)
      params.set('replaceAll', String(options.replaceAll));
    const { data } = await this.http.post<ImportResult>(
      `/api/tlife/backup/import?${params.toString()}`, backup);
    return data;
  }

  async adminImportBackup(
    userId: string,
    backup: FullBackup,
    options: { overwriteExisting?: boolean; replaceAll?: boolean } = {}
  ): Promise<ImportResult> {
    const params = new URLSearchParams();
    if (options.overwriteExisting !== undefined)
      params.set('overwriteExisting', String(options.overwriteExisting));
    if (options.replaceAll !== undefined)
      params.set('replaceAll', String(options.replaceAll));
    const { data } = await this.http.post<ImportResult>(
      `/api/tlife/backup/admin/${userId}?${params.toString()}`, backup);
    return data;
  }

  // ── Meal plans ────────────────────────────────────────────────────────────

  async listMealPlans(goal?: string): Promise<MealPlanSummaryDto[]> {
    const { data } = await this.http.get<MealPlanSummaryDto[]>(
      '/api/tlife/meal-plans', { params: { goal: goal || undefined } });
    return data;
  }

  async getMealPlan(id: string): Promise<MealPlanDetailDto> {
    const { data } = await this.http.get<MealPlanDetailDto>(
      `/api/tlife/meal-plans/${id}`);
    return data;
  }

  async getMealPlanSubstitutions(itemId: string): Promise<FoodItemDto[]> {
    const { data } = await this.http.get<FoodItemDto[]>(
      `/api/tlife/meal-plans/items/${itemId}/substitutions`);
    return data;
  }

  async getMyEnrollment(): Promise<UserMealPlan | null> {
    const { data } = await this.http.get<UserMealPlan | null>(
      '/api/tlife/meal-plans/enrollment');
    return data;
  }

  async enrollInPlan(req: {
    mealPlanId: string; startDate: string; targetCalories?: number;
  }): Promise<UserMealPlan> {
    const { data } = await this.http.post<UserMealPlan>(
      '/api/tlife/meal-plans/enroll', req);
    return data;
  }

  async unenrollFromPlan(): Promise<void> {
    await this.http.post('/api/tlife/meal-plans/unenroll');
  }

  async generateGroceryList(req: {
    mealPlanId: string; save?: boolean; name?: string;
  }): Promise<GroceryListDto> {
    const { data } = await this.http.post<GroceryListDto>(
      '/api/tlife/meal-plans/grocery-list', req);
    return data;
  }

  // ── Grocery lists ────────────────────────────────────────────────────────

  async listGroceryLists(): Promise<GroceryListDto[]> {
    const { data } = await this.http.get<GroceryListDto[]>(
      '/api/tlife/grocery-lists');
    return data;
  }

  async getGroceryList(id: string): Promise<GroceryListDto> {
    const { data } = await this.http.get<GroceryListDto>(
      `/api/tlife/grocery-lists/${id}`);
    return data;
  }

  async updateGroceryItem(
    listId: string, itemId: string,
    patch: { purchased?: boolean; notes?: string;
             quantity?: number; unit?: string; }
  ): Promise<GroceryListItemDto> {
    const { data } = await this.http.patch<GroceryListItemDto>(
      `/api/tlife/grocery-lists/${listId}/items/${itemId}`, patch);
    return data;
  }

  async deleteGroceryList(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/grocery-lists/${id}`);
  }

  // ── Accountability groups ───────────────────────────────────────────────

  async listGroups(opts: { q?: string; focus?: string; mine?: boolean } = {})
    : Promise<GroupSummary[]> {
    const { data } = await this.http.get<GroupSummary[]>('/api/tlife/groups', {
      params: opts,
    });
    return data;
  }

  async getGroup(id: string): Promise<GroupDetail> {
    const { data } = await this.http.get<GroupDetail>(`/api/tlife/groups/${id}`);
    return data;
  }

  async createGroup(body: CreateGroupRequest): Promise<GroupDetail> {
    const { data } = await this.http.post<GroupDetail>('/api/tlife/groups', body);
    return data;
  }

  async updateGroup(id: string, body: UpdateGroupRequest): Promise<GroupDetail> {
    const { data } = await this.http.patch<GroupDetail>(`/api/tlife/groups/${id}`, body);
    return data;
  }

  async deleteGroup(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/groups/${id}`);
  }

  async listGroupMembers(id: string): Promise<GroupMember[]> {
    const { data } = await this.http.get<GroupMember[]>(
      `/api/tlife/groups/${id}/members`);
    return data;
  }

  /**
   * Join an open group, or open a join-request on a request-only group.
   * The server returns either a GroupMember (immediate join) or a
   * GroupJoinRequestDto with HTTP 202 (pending review).
   */
  async joinGroup(id: string, message?: string)
    : Promise<GroupMember | GroupJoinRequestDto> {
    const { data } = await this.http.post<GroupMember | GroupJoinRequestDto>(
      `/api/tlife/groups/${id}/join`, { message });
    return data;
  }

  async leaveGroup(id: string): Promise<void> {
    await this.http.post(`/api/tlife/groups/${id}/leave`);
  }

  async removeMember(groupId: string, userId: string): Promise<void> {
    await this.http.delete(`/api/tlife/groups/${groupId}/members/${userId}`);
  }

  async listJoinRequests(groupId: string): Promise<GroupJoinRequestDto[]> {
    const { data } = await this.http.get<GroupJoinRequestDto[]>(
      `/api/tlife/groups/${groupId}/requests`);
    return data;
  }

  async decideJoinRequest(
    groupId: string, requestId: string, decision: 'approve' | 'deny'
  ): Promise<void> {
    await this.http.post(
      `/api/tlife/groups/${groupId}/requests/${requestId}/decision`,
      { decision });
  }

  // Feed
  async listPosts(groupId: string, before?: string, take = 30): Promise<GroupPost[]> {
    const { data } = await this.http.get<GroupPost[]>(
      `/api/tlife/groups/${groupId}/posts`, { params: { before, take } });
    return data;
  }

  async createPost(groupId: string, body: CreatePostRequest): Promise<GroupPost> {
    const { data } = await this.http.post<GroupPost>(
      `/api/tlife/groups/${groupId}/posts`, body);
    return data;
  }

  async deletePost(groupId: string, postId: string): Promise<void> {
    await this.http.delete(`/api/tlife/groups/${groupId}/posts/${postId}`);
  }

  async listComments(groupId: string, postId: string): Promise<GroupComment[]> {
    const { data } = await this.http.get<GroupComment[]>(
      `/api/tlife/groups/${groupId}/posts/${postId}/comments`);
    return data;
  }

  async addComment(groupId: string, postId: string, body: string): Promise<GroupComment> {
    const { data } = await this.http.post<GroupComment>(
      `/api/tlife/groups/${groupId}/posts/${postId}/comments`, { body });
    return data;
  }

  async deleteComment(groupId: string, postId: string, commentId: string): Promise<void> {
    await this.http.delete(
      `/api/tlife/groups/${groupId}/posts/${postId}/comments/${commentId}`);
  }

  async cheerPost(groupId: string, postId: string): Promise<void> {
    await this.http.post(`/api/tlife/groups/${groupId}/posts/${postId}/cheer`);
  }

  async uncheerPost(groupId: string, postId: string): Promise<void> {
    await this.http.delete(`/api/tlife/groups/${groupId}/posts/${postId}/cheer`);
  }

  // Chat
  async chatHistory(groupId: string, before?: string, take = 50): Promise<GroupChatMessage[]> {
    const { data } = await this.http.get<GroupChatMessage[]>(
      `/api/tlife/groups/${groupId}/chat`, { params: { before, take } });
    return data;
  }

  async sendChat(groupId: string, body: string): Promise<GroupChatMessage> {
    const { data } = await this.http.post<GroupChatMessage>(
      `/api/tlife/groups/${groupId}/chat`, { body });
    return data;
  }

  // Reports / blocks
  async reportInGroup(groupId: string, body: CreateReportRequest): Promise<void> {
    await this.http.post(`/api/tlife/groups/${groupId}/reports`, body);
  }

  async blockUser(userId: string): Promise<void> {
    await this.http.post('/api/tlife/blocks', { userId });
  }

  async unblockUser(userId: string): Promise<void> {
    await this.http.delete(`/api/tlife/blocks/${userId}`);
  }

  // ── The Steeple ─────────────────────────────────────────────────────────

  async listTraditions(): Promise<SteepleTradition[]> {
    const { data } = await this.http.get<SteepleTradition[]>(
      '/api/tlife/steeple/traditions');
    return data;
  }

  async listTracksInTradition(slug: string): Promise<SteepleTrackSummary[]> {
    const { data } = await this.http.get<SteepleTrackSummary[]>(
      `/api/tlife/steeple/traditions/${slug}/tracks`);
    return data;
  }

  async getTrack(trackId: string): Promise<SteepleTrackDetail> {
    const { data } = await this.http.get<SteepleTrackDetail>(
      `/api/tlife/steeple/tracks/${trackId}`);
    return data;
  }

  async myEnrollments(): Promise<SteepleEnrollment[]> {
    const { data } = await this.http.get<SteepleEnrollment[]>(
      '/api/tlife/steeple/enrollments');
    return data;
  }

  async enroll(trackId: string): Promise<SteepleEnrollment> {
    const { data } = await this.http.post<SteepleEnrollment>(
      `/api/tlife/steeple/tracks/${trackId}/enroll`);
    return data;
  }

  async leaveEnrollment(enrollmentId: string): Promise<void> {
    await this.http.post(`/api/tlife/steeple/enrollments/${enrollmentId}/leave`);
  }

  async getLesson(lessonId: string): Promise<SteepleLessonDetail> {
    const { data } = await this.http.get<SteepleLessonDetail>(
      `/api/tlife/steeple/lessons/${lessonId}`);
    return data;
  }

  async completeLesson(lessonId: string, reflection?: string): Promise<SteepleLessonDetail> {
    const { data } = await this.http.post<SteepleLessonDetail>(
      `/api/tlife/steeple/lessons/${lessonId}/complete`,
      { reflection });
    return data;
  }

  async saveReflection(lessonId: string, reflection: string): Promise<SteepleLessonDetail> {
    const { data } = await this.http.put<SteepleLessonDetail>(
      `/api/tlife/steeple/lessons/${lessonId}/reflection`,
      { reflection });
    return data;
  }

  // ── Mental Challenges ───────────────────────────────────────────────────

  async listWordLists(category?: string): Promise<MindWordList[]> {
    const { data } = await this.http.get<MindWordList[]>(
      '/api/tlife/mind/word-lists', { params: { category } });
    return data;
  }

  async newWordSearch(wordListId: string, opts: { size?: number; maxWords?: number } = {})
    : Promise<WordSearchPuzzle> {
    const { data } = await this.http.get<WordSearchPuzzle>(
      `/api/tlife/mind/word-lists/${wordListId}/word-search`,
      { params: opts });
    return data;
  }

  async completeWordSearch(wordListId: string, durationMs?: number): Promise<void> {
    await this.http.post(
      `/api/tlife/mind/word-lists/${wordListId}/word-search/complete`,
      { durationMs });
  }

  async newWordScramble(wordListId: string, count?: number): Promise<WordScramblePuzzle> {
    const { data } = await this.http.get<WordScramblePuzzle>(
      `/api/tlife/mind/word-lists/${wordListId}/word-scramble`,
      { params: { count } });
    return data;
  }

  async checkScramble(wordListId: string, answers: string[], durationMs?: number)
    : Promise<ScrambleResult> {
    const { data } = await this.http.post<ScrambleResult>(
      `/api/tlife/mind/word-lists/${wordListId}/word-scramble/check`,
      { answers, durationMs });
    return data;
  }

  async listBrainTeasers(opts: { category?: string; difficulty?: number; take?: number } = {})
    : Promise<BrainTeaserSummary[]> {
    const { data } = await this.http.get<BrainTeaserSummary[]>(
      '/api/tlife/mind/brain-teasers', { params: opts });
    return data;
  }

  async getBrainTeaser(id: string, opts: { hint?: boolean; answer?: boolean } = {})
    : Promise<BrainTeaserDetail> {
    const { data } = await this.http.get<BrainTeaserDetail>(
      `/api/tlife/mind/brain-teasers/${id}`, { params: opts });
    return data;
  }

  async logBrainTeaserAttempt(id: string,
    body: { revealedAnswer: boolean; gotIt: boolean; durationMs?: number }
  ): Promise<void> {
    await this.http.post(`/api/tlife/mind/brain-teasers/${id}/attempt`, body);
  }

  async mindStats(): Promise<MindStats> {
    const { data } = await this.http.get<MindStats>('/api/tlife/mind/stats');
    return data;
  }

  // ── Crosswords (player) ─────────────────────────────────────────────────

  async listCrosswords(opts: { category?: string; difficulty?: number } = {})
    : Promise<CrosswordPuzzleSummary[]> {
    const { data } = await this.http.get<CrosswordPuzzleSummary[]>(
      '/api/tlife/crosswords', { params: opts });
    return data;
  }

  async playCrossword(id: string): Promise<CrosswordPlay> {
    const { data } = await this.http.get<CrosswordPlay>(
      `/api/tlife/crosswords/${id}/play`);
    return data;
  }

  async completeCrossword(id: string, cells: string[][], durationMs?: number)
    : Promise<CrosswordCompletionResult> {
    const { data } = await this.http.post<CrosswordCompletionResult>(
      `/api/tlife/crosswords/${id}/complete`, { cells, durationMs });
    return data;
  }

  /** Returns null when no draft exists (server replies 204). */
  async getCrosswordDraft(id: string): Promise<CrosswordDraft | null> {
    const r = await this.http.get<CrosswordDraft>(
      `/api/tlife/crosswords/${id}/draft`,
      { validateStatus: s => s === 200 || s === 204 || s === 404 });
    if (r.status !== 200) return null;
    return r.data;
  }

  async saveCrosswordDraft(id: string, cells: string[][]): Promise<void> {
    await this.http.put(`/api/tlife/crosswords/${id}/draft`, { cells });
  }

  async clearCrosswordDraft(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/crosswords/${id}/draft`);
  }

  async requestCrosswordHint(id: string, row: number, col: number)
    : Promise<CrosswordHintResponse> {
    const { data } = await this.http.post<CrosswordHintResponse>(
      `/api/tlife/crosswords/${id}/hint`, { row, col });
    return data;
  }

  async requestCrosswordHintWord(id: string, number: number, direction: 'across' | 'down')
    : Promise<CrosswordHintWordResponse> {
    const { data } = await this.http.post<CrosswordHintWordResponse>(
      `/api/tlife/crosswords/${id}/hint-word`,
      { number, direction });
    return data;
  }

  // ── Crosswords (admin) ──────────────────────────────────────────────────

  async generateCrossword(source: string, gridSize = 15)
    : Promise<GenerateCrosswordResult> {
    const { data } = await this.http.post<GenerateCrosswordResult>(
      '/api/tlife/crosswords/admin/generate',
      { source, gridSize });
    return data;
  }

  async saveCrossword(body: {
    name: string;
    description: string;
    category: string;
    difficulty: number;
    gridSize: number;
    isPublished: boolean;
    entries: PlacedWord[];
  }): Promise<CrosswordPuzzleSummary> {
    const { data } = await this.http.post<CrosswordPuzzleSummary>(
      '/api/tlife/crosswords/admin', body);
    return data;
  }

  async listAdminCrosswords(): Promise<CrosswordPuzzleSummary[]> {
    const { data } = await this.http.get<CrosswordPuzzleSummary[]>(
      '/api/tlife/crosswords/admin');
    return data;
  }

  async deleteCrossword(id: string): Promise<void> {
    await this.http.delete(`/api/tlife/crosswords/admin/${id}`);
  }
}

export const api = new ApiClient();

/** Helper to extract a usable error string from any axios failure. */
export function errorMessage(err: unknown): string {
  if (err instanceof AxiosError) {
    const data: any = err.response?.data;
    if (typeof data === 'string') return data;
    if (data?.error) return String(data.error);
    if (data?.title) return String(data.title);
    if (data?.message) return String(data.message);
    return err.message;
  }
  if (err instanceof Error) return err.message;
  return String(err);
}
