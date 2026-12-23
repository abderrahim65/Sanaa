import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { AdminAiRollback, AdminAiStatus, AdminUser } from '../models/admin';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);

  getAiStatus(): Observable<AdminAiStatus> {
    return this.http.get<AdminAiStatus>('/api/admin/ai-status', { withCredentials: true });
  }

  rollbackAi(): Observable<AdminAiRollback> {
    return this.http.post<AdminAiRollback>('/api/admin/ai/rollback', {}, { withCredentials: true });
  }

  getUsers(): Observable<AdminUser[]> {
    return this.http.get<AdminUser[]>('/api/admin/users', { withCredentials: true });
  }

  setUserActive(id: string, isActive: boolean): Observable<void> {
    return this.http.patch<void>(
      `/api/admin/users/${encodeURIComponent(id)}/status`,
      { isActive },
      { withCredentials: true },
    );
  }
}
