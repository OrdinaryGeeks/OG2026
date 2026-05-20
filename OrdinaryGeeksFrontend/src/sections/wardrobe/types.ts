export interface ClothingItem {
  id: string;
  name: string;
  type: string;
  subType?: string;
  imageUrl?: string;
  colorTags: { r: number; g: number; b: number; label?: string }[];
  tags: string[];
  bodySlots: string[];
  createdAt: string;
}

export interface Outfit {
  id: string;
  name: string;
  date: string;
  itemIds: string[];
}

export interface Tag {
  id: string;
  label: string;
  color?: string;
}

export const BODY_SLOTS = [
  'head', 'neck', 'ears', 'wrists',
  'undershirt', 'overshirt', 'coat', 'dress',
  'pants', 'socks', 'shoes',
] as const;

export const CLOTHING_TYPES = [
  'Shirts', 'Suit Coat', 'Coat/Jacket', 'Pants', 'Dress', 'Skirt',
  'Shorts', 'Shoes', 'Socks', 'Stockings', 'Headwear', 'Neckwear',
  'Watch', 'Jewelry',
] as const;
