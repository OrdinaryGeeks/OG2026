import { create } from 'zustand';
import type { StudyGroup } from '../types';
import { groupsApi } from '../api/client';

// One Zustand store per section is the established pattern (see Budget's
// own store/). We only track "the group the user is currently working in"
// + the list of groups they belong to. Detail-level data (notes, etc.) is
// fetched per page.

interface GroupState {
  groups: StudyGroup[];
  activeGroupId: string | null;
  loading: boolean;
  error: string | null;
  refresh(): Promise<void>;
  setActive(groupId: string | null): void;
  add(g: StudyGroup): void;
  remove(groupId: string): void;
}

const ACTIVE_KEY = 'groupnotetake.activeGroupId';

export const useGroupStore = create<GroupState>((set, get) => ({
  groups: [],
  activeGroupId: localStorage.getItem(ACTIVE_KEY),
  loading: false,
  error: null,

  async refresh() {
    set({ loading: true, error: null });
    try {
      const groups = await groupsApi.listMine();
      // If the active id is no longer in the list, drop it so the UI
      // doesn't render stale state.
      const active = get().activeGroupId;
      const stillThere = active && groups.some((g) => g.id === active);
      const next = stillThere ? active : groups[0]?.id ?? null;
      if (next !== active) {
        if (next) localStorage.setItem(ACTIVE_KEY, next);
        else localStorage.removeItem(ACTIVE_KEY);
      }
      set({ groups, activeGroupId: next, loading: false });
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : String(err);
      set({ loading: false, error: msg });
    }
  },

  setActive(groupId) {
    if (groupId) localStorage.setItem(ACTIVE_KEY, groupId);
    else localStorage.removeItem(ACTIVE_KEY);
    set({ activeGroupId: groupId });
  },

  add(g) {
    const next = [g, ...get().groups];
    localStorage.setItem(ACTIVE_KEY, g.id);
    set({ groups: next, activeGroupId: g.id });
  },

  remove(groupId) {
    const next = get().groups.filter((g) => g.id !== groupId);
    const wasActive = get().activeGroupId === groupId;
    const nextActive = wasActive ? next[0]?.id ?? null : get().activeGroupId;
    if (nextActive) localStorage.setItem(ACTIVE_KEY, nextActive);
    else localStorage.removeItem(ACTIVE_KEY);
    set({ groups: next, activeGroupId: nextActive });
  },
}));
