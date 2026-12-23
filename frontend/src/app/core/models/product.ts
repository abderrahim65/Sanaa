export type ProductCategory = 'Table' | 'Shelf' | 'Stool';

export interface ProductSummary {
  id: string;
  name: string;
  slug: string;
  category: ProductCategory;
  shortDescription: string;
  widthCm: number;
  depthCm: number;
  heightCm: number;
  material: string;
  finish: string;
  posterUrl: string | null;
  has3D: boolean;
  isPublished: boolean;
}

export interface ProductAsset {
  type: string;
  path: string;
  author: string;
  license: string;
  sizeBytes: number;
}

export interface ProductDetail extends ProductSummary {
  description: string;
  modelUrl: string | null;
  modelDisclaimer: string;
  assets: ProductAsset[];
  createdAt: string;
}

export interface SearchResult {
  product: ProductSummary;
  score: number;
  rank: number;
}

export interface SearchResponse {
  searchId: string;
  mode: 'semantic' | 'tfidf' | 'text';
  degraded: boolean;
  message: string | null;
  modelVersion: string;
  indexVersion: string;
  durationMs: number;
  results: SearchResult[];
}

export interface SearchRequest {
  text: string;
  category?: ProductCategory | null;
  material?: string | null;
  maxWidthCm?: number | null;
  maxDepthCm?: number | null;
  maxHeightCm?: number | null;
  limit: number;
}
