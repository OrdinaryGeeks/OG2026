// All types here mirror the server's DTOs exactly. The API uses camelCase
// (configured in Program.cs), so these property names must match.

export interface NutritionFacts {
  calories?: number | null;
  totalFatG?: number | null;
  saturatedFatG?: number | null;
  transFatG?: number | null;
  polyFatG?: number | null;
  monoFatG?: number | null;
  cholesterolMg?: number | null;
  sodiumMg?: number | null;
  totalCarbsG?: number | null;
  fiberG?: number | null;
  totalSugarsG?: number | null;
  addedSugarsG?: number | null;
  proteinG?: number | null;
  vitDPct?: number | null;
  vitCPct?: number | null;
  vitB6Pct?: number | null;
  vitAPct?: number | null;
  vitB12Pct?: number | null;
  vitEPct?: number | null;
  vitKPct?: number | null;
  calciumMg?: number | null;
  ironMg?: number | null;
  potassiumMg?: number | null;
  magnesiumMg?: number | null;
  zincMg?: number | null;
  phosphorusMg?: number | null;
  glutenFree?: boolean;
  dairyFree?: boolean;
  vegan?: boolean;
  vegetarian?: boolean;
  organic?: boolean;
  customTags?: string;
}

export const emptyNutrition = (): NutritionFacts => ({
  glutenFree: false,
  dairyFree: false,
  vegan: false,
  vegetarian: false,
  organic: false,
  customTags: '',
});

export interface FoodItemDto {
  id: string;
  name: string;
  brand: string;
  servingSize: number;
  servingUnit: string;
  createdAt: string;
  updatedAt: string;
  clientId?: string | null;
  nutrition: NutritionFacts;
  isGlobal: boolean;
  promotedToGlobal?: boolean;
}

export interface CreateFoodItemRequest {
  name: string;
  brand: string;
  servingSize: number;
  servingUnit: string;
  clientId?: string | null;
  nutrition: NutritionFacts;
}

export interface ExerciseEntryDto {
  id: string;
  clientId?: string | null;
  workoutSessionId?: string | null;
  date: string;
  workoutType: 'cardio' | 'weightlifting' | string;
  name: string;
  bodyParts: string;
  sets?: number | null;
  reps?: number | null;
  weight?: number | null;
  setData?: string | null;
  duration?: number | null;
  distance?: number | null;
  caloriesBurned?: number | null;
  notes?: string | null;
  photoPaths?: string | null;
  isOutdoorRun: boolean;
  gpsRoute?: string | null;
  formRating?: number | null;
  difficultyRating?: number | null;
  speedRating?: number | null;
  avgHeartRate?: number | null;
  maxHeartRate?: number | null;
  fromHealthSync: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface WorkoutSessionDto {
  id: string;
  clientId?: string | null;
  name: string;
  date: string;
  createdAt: string;
  updatedAt: string;
  exercises: ExerciseEntryDto[];
}

export interface MealEntryDto {
  id: string;
  clientId?: string | null;
  date: string;
  category: string;
  type: 'food' | 'drink' | string;
  name: string;
  size: string;
  sizeUnit: string;
  calories?: number | null;
  notes?: string | null;
  timeEaten?: string | null;
  foodItemId?: string | null;
  servingsConsumed?: number | null;
  nutrition: NutritionFacts;
  createdAt: string;
  updatedAt: string;
}

export interface AuthInfo {
  token: string;
  expiresAt: string;
  userId: string;
  email: string;
  displayName?: string | null;
  isAdmin: boolean;
}

export interface UserSummary {
  id: string;
  email: string;
  displayName?: string | null;
  createdAt: string;
  foodItemCount: number;
  isAdmin: boolean;
}

export interface BackupUserInfo {
  userId: string;
  email: string;
  displayName?: string | null;
}

export interface FullBackup {
  version: number;
  exportedAt: string;
  source: string;
  user?: BackupUserInfo;
  foodItems: FoodItemDto[];
  workoutSessions: WorkoutSessionDto[];
  exercises: ExerciseEntryDto[];
  meals: MealEntryDto[];
}

export interface ImportResult {
  foodItemsImported: number;
  workoutSessionsImported: number;
  exercisesImported: number;
  mealsImported: number;
  skipped: number;
  warnings: string[];
}

export interface PagedResponse<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

// ── Meal plans ──────────────────────────────────────────────────────────────

export type MealPlanGoal =
  | 'bulk' | 'cut' | 'maintain' | 'healthy' | 'lose_slow' | 'lose_fast'
  | string;

export interface MealPlanSummaryDto {
  id: string;
  name: string;
  goal: MealPlanGoal;
  description: string;
  targetCalories: number;
  targetProteinG?: number | null;
  targetCarbsG?: number | null;
  targetFatG?: number | null;
  durationDays: number;
  version: number;
  isPublished: boolean;
  dayCount: number;
}

export interface DayTotals {
  calories: number;
  proteinG: number;
  carbsG: number;
  fatG: number;
}

export interface MealPlanItemDto {
  id: string;
  mealSlot: string;
  sortOrder: number;
  globalFoodItemId?: string | null;
  name: string;
  quantity: number;
  unit: string;
  groceryCategory: string;
  preparationNote?: string | null;
  substituteFoodIds: string[];
  substitutionNote?: string | null;
  itemNutrition?: NutritionFacts | null;
}

export interface MealPlanDayDto {
  id: string;
  dayNumber: number;
  label: string;
  items: MealPlanItemDto[];
  totals: DayTotals;
}

export interface MealPlanDetailDto extends MealPlanSummaryDto {
  days: MealPlanDayDto[];
}

export interface UserMealPlan {
  id: string;
  userId: string;
  mealPlanId: string;
  mealPlan?: MealPlanSummaryDto;
  startDate: string;
  targetCalories?: number | null;
  isActive: boolean;
  createdAt: string;
}

export interface GroceryListItemDto {
  id: string;
  name: string;
  quantity: number;
  unit: string;
  category: string;
  globalFoodItemId?: string | null;
  purchased: boolean;
  notes?: string | null;
  sortOrder: number;
}

export interface GroceryListDto {
  id: string;
  name: string;
  mealPlanId?: string | null;
  createdAt: string;
  updatedAt: string;
  items: GroceryListItemDto[];
}

// ── Accountability groups ─────────────────────────────────────────────────

export type GroupPrivacy = 'open' | 'request' | 'secret';
export type Mood = 'great' | 'good' | 'ok' | 'low' | 'struggling';
export type EatingTag = 'on-plan' | 'off-plan' | 'binged' | 'fasting' | 'macros-hit';

export interface GroupSummary {
  id: string;
  name: string;
  description: string;
  privacy: GroupPrivacy;
  focus: string;
  ownerId: string;
  memberCount: number;
  createdAt: string;
  myRole: string | null;
}

export interface GroupDetail extends GroupSummary {
  updatedAt: string;
  pendingRequestCount: number | null;
}

export interface CreateGroupRequest {
  name: string;
  description?: string;
  privacy: GroupPrivacy;
  focus?: string;
}

export interface UpdateGroupRequest {
  name?: string;
  description?: string;
  privacy?: GroupPrivacy;
  focus?: string;
}

export interface GroupMember {
  userId: string;
  displayName: string | null;
  role: string;
  joinedAt: string;
}

export interface GroupJoinRequestDto {
  id: string;
  groupId: string;
  userId: string;
  message: string | null;
  status: 'pending' | 'approved' | 'denied';
  requestedAt: string;
}

export interface GroupPost {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string | null;
  body: string;
  weightLbs: number | null;
  mood: Mood | null;
  eatingTag: EatingTag | null;
  commentCount: number;
  cheerCount: number;
  mineCheered: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface CreatePostRequest {
  body: string;
  weightLbs?: number | null;
  mood?: Mood | null;
  eatingTag?: EatingTag | null;
}

export interface GroupComment {
  id: string;
  postId: string;
  authorId: string;
  authorDisplayName: string | null;
  body: string;
  createdAt: string;
}

export interface GroupChatMessage {
  id: string;
  groupId: string;
  authorId: string;
  authorDisplayName: string | null;
  body: string;
  sentAt: string;
}

export interface CreateReportRequest {
  targetType: 'post' | 'comment' | 'chat' | 'user';
  targetId?: string | null;
  targetUserId?: string | null;
  reason: string;
  notes?: string | null;
}

// ── The Steeple ───────────────────────────────────────────────────────────

export interface SteepleTradition {
  slug: string;
  name: string;
  description: string;
  color: string;
  teacherNote: string;
  trackCount: number;
}

export interface SteepleTrackSummary {
  id: string;
  traditionSlug: string;
  slug: string;
  name: string;
  description: string;
  level: string;
  durationDays: number;
  sourceAttribution: string;
  enrolled: boolean;
  currentDay: number | null;
  completedLessons: number | null;
}

export interface SteepleLessonSummary {
  id: string;
  dayNumber: number;
  title: string;
  sourceReference: string;
  unlocked: boolean;
  completed: boolean;
}

export interface SteepleTrackDetail {
  track: SteepleTrackSummary;
  traditionName: string;
  traditionColor: string;
  teacherNote: string;
  lessons: SteepleLessonSummary[];
}

export interface SteepleLessonDetail {
  id: string;
  trackId: string;
  dayNumber: number;
  title: string;
  sourceReference: string;
  sourceText: string;
  context: string;
  reflectionPrompt: string;
  practice: string | null;
  reflection: string | null;
  completedAt: string | null;
}

export interface SteepleEnrollment {
  id: string;
  trackId: string;
  trackName: string;
  traditionSlug: string;
  traditionName: string;
  startedAt: string;
  completedAt: string | null;
  durationDays: number;
  currentDay: number;
  completedLessons: number;
}

// ── Mental Challenges ─────────────────────────────────────────────────────

export interface MindWordList {
  id: string;
  slug: string;
  name: string;
  description: string;
  category: string;
  wordCount: number;
}

export interface WordSearchPuzzle {
  id: string;
  wordListId: string;
  listName: string;
  size: number;
  /** Row-major, e.g. grid[row][col]. */
  grid: string[][];
  words: string[];
}

export interface ScrambledWord {
  scrambled: string;
  length: number;
}

export interface WordScramblePuzzle {
  id: string;
  wordListId: string;
  listName: string;
  words: ScrambledWord[];
}

export interface ScrambleResult {
  correct: number;
  total: number;
  correctAnswers: string[];
}

export interface BrainTeaserSummary {
  id: string;
  category: string;
  question: string;
  difficulty: number;
  hasHint: boolean;
}

export interface BrainTeaserDetail {
  id: string;
  category: string;
  question: string;
  difficulty: number;
  hint: string | null;
  answer: string | null;
}

export interface MindStats {
  wordSearchesCompleted: number;
  wordScramblesCompleted: number;
  brainTeasersAttempted: number;
  brainTeasersGotIt: number;
  currentStreakDays: number;
  lastPlayedAt: string | null;
}

// ── Crosswords ────────────────────────────────────────────────────────────

export interface CrosswordPuzzleSummary {
  id: string;
  name: string;
  description: string;
  category: string;
  difficulty: number;
  gridSize: number;
  entryCount: number;
  createdAt: string;
  completed: boolean;
  bestDurationMs: number | null;
}

export interface CrosswordClue {
  number: number;
  direction: 'across' | 'down';
  clue: string;
  length: number;
  startRow: number;
  startCol: number;
}

export interface CrosswordCell {
  row: number;
  col: number;
  number: number | null;
}

export interface CrosswordPlay {
  id: string;
  name: string;
  gridSize: number;
  cells: CrosswordCell[];
  clues: CrosswordClue[];
}

export interface CrosswordCompletionResult {
  solved: boolean;
  correctCells: number;
  totalCells: number;
  bestDurationMs: number | null;
  hintsUsed: number;
  /** Total penalty (hintsUsed * per-hint penalty in ms) added to the recorded duration. */
  penaltyMs: number;
}

export interface CrosswordHintResponse {
  row: number;
  col: number;
  letter: string;
  hintsUsed: number;
  /** Per-hint time cost in ms (currently 30,000). */
  penaltyMsPerHint: number;
}

export interface RevealedCell {
  row: number;
  col: number;
  letter: string;
}

export interface CrosswordHintWordResponse {
  /** Every cell in the revealed word — pre-filled + newly revealed. */
  cells: RevealedCell[];
  /** Cells that were empty before this call (= number of hint charges added). */
  newlyRevealedCount: number;
  hintsUsed: number;
  penaltyMsPerHint: number;
}

export interface PlacedWord {
  answer: string;
  clue: string;
  startRow: number;
  startCol: number;
  direction: 'across' | 'down';
  number: number;
}

export interface GenerateCrosswordResult {
  gridSize: number;
  placed: PlacedWord[];
  dropped: string[];
}

export interface CrosswordDraft {
  puzzleId: string;
  cells: string[][];
  hintsUsed: number;
  /** "row,col" strings — cells the player asked the server to reveal. */
  revealedCells: string[];
  updatedAt: string;
}
