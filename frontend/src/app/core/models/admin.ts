export interface AdminAiStatus {
  available: boolean;
  mode: string;
  modelVersion: string;
  indexVersion: string;
  catalogueFingerprint: string;
  documents: number;
  publishedAt: string | null;
  recentSearches: number;
  failureRate: number;
  p50Ms: number;
  p95Ms: number;
  feedbackUsefulRate: number;
  previousVersion: string | null;
  canRollback: boolean;
  recentLatenciesMs: number[];
}

export interface AdminAiRollback {
  status: string;
  activeVersion: string;
  mode: string;
  modelVersion: string;
}

export interface AdminUser {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
  isActive: boolean;
  createdAt: string;
}
