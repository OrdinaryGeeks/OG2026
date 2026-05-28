import { create } from 'zustand';
import { api } from '@/api/client';
import type { ClothingItem, Outfit, Tag } from './types';

// Local-first wardrobe store. The original Flutter app keeps everything on-device
// in SQLite with no server. This web mirror persists to localStorage keyed per user
// so each signed-in user sees only their own wardrobe.
//
// Additionally, [loadFromCloud] pulls a snapshot the Flutter app pushed to
// `/api/wardrobe/backup` and overlays it on the local state. The two shapes
// don't align 1:1 — the Flutter model has no `name` field and uses different
// keys — so this is the source of truth for that translation.

interface WardrobeState {
  items: ClothingItem[];
  outfits: Outfit[];
  tags: Tag[];
  cloudLastLoadedAt?: string;
  cloudLastError?: string;
  cloudLoading: boolean;
  load(userId: string): void;
  loadFromCloud(): Promise<{
    clothing: number;
    outfits: number;
    tags: number;
    updatedAt?: string;
  }>;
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

// Flutter-side backup shape (mirrors wardrobe_backup_service.dart). Kept
// permissive so older or newer phone exports don't blow up the load.
interface FlutterClothing {
  id: string;
  imagePath?: string;
  categoryName?: string;
  subTypeName?: string;
  bodySlots?: string[];
  colorTags?: { r: number; g: number; b: number; label?: string }[];
  tags?: string[];
  dateAdded?: string;
}
interface FlutterOutfit {
  id: string;
  name?: string;
  date?: string;
  slots?: { clothingId: string }[];
}
interface FlutterBackup {
  version?: number;
  clothing?: FlutterClothing[];
  outfits?: FlutterOutfit[];
  tags?: string[];
  customTypes?: unknown[];
}

function mapFlutterClothing(f: FlutterClothing): ClothingItem {
  return {
    id: f.id,
    // The Flutter model has no `name` — the most-specific human label is
    // the sub-type. Falls back to category, then a placeholder.
    name: f.subTypeName ?? f.categoryName ?? 'Item',
    type: f.categoryName ?? 'Other',
    subType: f.subTypeName,
    imageUrl: undefined, // local file path; not viewable from web
    colorTags: f.colorTags ?? [],
    tags: f.tags ?? [],
    bodySlots: f.bodySlots ?? [],
    createdAt: f.dateAdded ?? new Date().toISOString(),
  };
}

function mapFlutterOutfit(f: FlutterOutfit): Outfit {
  return {
    id: f.id,
    name: f.name ?? 'Outfit',
    date: f.date ?? new Date().toISOString().slice(0, 10),
    itemIds: (f.slots ?? []).map((s) => s.clothingId),
  };
}

interface BackupEnvelope {
  version: number;
  json: string;
  updatedAt: string;
}

export const useWardrobeStore = create<WardrobeState>((set, get) => ({
  items: [],
  outfits: [],
  tags: [],
  cloudLoading: false,

  load(userId) {
    currentUserId = userId;
    const data = loadFor(userId);
    set(data);
  },

  async loadFromCloud() {
    set({ cloudLoading: true, cloudLastError: undefined });
    try {
      const r = await api.get<BackupEnvelope>('/api/wardrobe/backup');
      if (r.status === 204 || !r.data?.json) {
        set({ cloudLoading: false });
        return { clothing: 0, outfits: 0, tags: 0 };
      }
      const parsed = JSON.parse(r.data.json) as FlutterBackup;
      const items = (parsed.clothing ?? []).map(mapFlutterClothing);
      const outfits = (parsed.outfits ?? []).map(mapFlutterOutfit);
      const tags: Tag[] = (parsed.tags ?? []).map((t) => ({ id: t, label: t }));
      set({
        items,
        outfits,
        tags,
        cloudLoading: false,
        cloudLastLoadedAt: r.data.updatedAt,
      });
      persist({ items, outfits, tags });
      return {
        clothing: items.length,
        outfits: outfits.length,
        tags: tags.length,
        updatedAt: r.data.updatedAt,
      };
    } catch (e) {
      const msg = e instanceof Error ? e.message : String(e);
      set({ cloudLoading: false, cloudLastError: msg });
      throw e;
    }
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
