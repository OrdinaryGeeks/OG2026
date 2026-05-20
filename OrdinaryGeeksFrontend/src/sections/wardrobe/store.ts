import { create } from 'zustand';
import type { ClothingItem, Outfit, Tag } from './types';

// Local-first wardrobe store. The original Flutter app keeps everything on-device
// in SQLite with no server. This web mirror persists to localStorage keyed per user
// so each signed-in user sees only their own wardrobe.

interface WardrobeState {
  items: ClothingItem[];
  outfits: Outfit[];
  tags: Tag[];
  load(userId: string): void;
  addItem(item: ClothingItem): void;
  deleteItem(id: string): void;
  addOutfit(o: Outfit): void;
  deleteOutfit(id: string): void;
  addTag(t: Tag): void;
  deleteTag(id: string): void;
}

const STORAGE_PREFIX = 'ordinarygeeks.wardrobe.';

function loadFor(userId: string): { items: ClothingItem[]; outfits: Outfit[]; tags: Tag[] } {
  try {
    const raw = localStorage.getItem(STORAGE_PREFIX + userId);
    if (raw) return JSON.parse(raw);
  } catch {
    // ignore
  }
  return { items: [], outfits: [], tags: [] };
}

let currentUserId: string | null = null;

function persist(state: { items: ClothingItem[]; outfits: Outfit[]; tags: Tag[] }) {
  if (!currentUserId) return;
  localStorage.setItem(STORAGE_PREFIX + currentUserId, JSON.stringify(state));
}

export const useWardrobeStore = create<WardrobeState>((set, get) => ({
  items: [],
  outfits: [],
  tags: [],

  load(userId) {
    currentUserId = userId;
    const data = loadFor(userId);
    set(data);
  },

  addItem(item) {
    const next = [...get().items, item];
    set({ items: next });
    persist({ items: next, outfits: get().outfits, tags: get().tags });
  },

  deleteItem(id) {
    const next = get().items.filter((i) => i.id !== id);
    set({ items: next });
    persist({ items: next, outfits: get().outfits, tags: get().tags });
  },

  addOutfit(o) {
    const next = [...get().outfits, o];
    set({ outfits: next });
    persist({ items: get().items, outfits: next, tags: get().tags });
  },

  deleteOutfit(id) {
    const next = get().outfits.filter((o) => o.id !== id);
    set({ outfits: next });
    persist({ items: get().items, outfits: next, tags: get().tags });
  },

  addTag(t) {
    const next = [...get().tags, t];
    set({ tags: next });
    persist({ items: get().items, outfits: get().outfits, tags: next });
  },

  deleteTag(id) {
    const next = get().tags.filter((t) => t.id !== id);
    set({ tags: next });
    persist({ items: get().items, outfits: get().outfits, tags: next });
  },
}));
