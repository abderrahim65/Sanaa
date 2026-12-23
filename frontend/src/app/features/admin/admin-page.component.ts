import { DatePipe, PercentPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { AdminAiStatus, AdminUser } from '../../core/models/admin';
import { AuthApiService } from '../../core/services/auth-api.service';
import { AdminApiService } from '../../core/services/admin-api.service';

@Component({
  selector: 'app-admin-page',
  imports: [DatePipe, PercentPipe],
  templateUrl: './admin-page.component.html',
})
export class AdminPageComponent {
  private readonly api = inject(AdminApiService);

  readonly auth = inject(AuthApiService);
  readonly status = signal<AdminAiStatus | null>(null);
  readonly users = signal<AdminUser[]>([]);
  readonly statusLoading = signal(true);
  readonly usersLoading = signal(true);
  readonly statusError = signal('');
  readonly rollbackBusy = signal(false);
  readonly rollbackMessage = signal('');
  readonly usersError = signal('');
  readonly actionError = signal('');
  readonly updatingUserId = signal('');

  constructor() {
    this.loadStatus();
    this.loadUsers();
  }

  loadStatus(): void {
    this.statusLoading.set(true);
    this.statusError.set('');
    this.api.getAiStatus().subscribe({
      next: (status) => {
        this.status.set(status);
        this.statusLoading.set(false);
      },
      error: () => {
        this.statusError.set('Les indicateurs IA ne peuvent pas être chargés.');
        this.statusLoading.set(false);
      },
    });
  }

  sparklinePoints(values: number[]): string {
    if (!values.length) return '';
    const width = 280;
    const height = 56;
    const max = Math.max(...values, 1);
    const step = values.length > 1 ? width / (values.length - 1) : width;
    return values
      .map((val, idx) => `${(idx * step).toFixed(1)},${(height - (val / max) * (height - 8) - 4).toFixed(1)}`)
      .join(' ');
  }

  rollbackAi(): void {
    const current = this.status();
    if (!current?.canRollback || this.rollbackBusy()) return;
    if (!window.confirm(`Revenir à la version précédente (${current.previousVersion ?? 'index précédent'}) ?`)) {
      return;
    }

    this.rollbackBusy.set(true);
    this.rollbackMessage.set('');
    this.statusError.set('');
    this.api.rollbackAi().subscribe({
      next: (result) => {
        this.rollbackBusy.set(false);
        this.rollbackMessage.set(`Index restauré : ${result.activeVersion} (${result.mode}).`);
        this.loadStatus();
      },
      error: (error: unknown) => {
        this.rollbackBusy.set(false);
        this.statusError.set(error instanceof HttpErrorResponse && error.status === 409
          ? 'Aucune version précédente disponible pour le retour arrière.'
          : 'Le retour arrière IA a échoué. Vérifiez que le service IA est démarré.');
      },
    });
  }

  loadUsers(): void {
    this.api.getUsers().subscribe({
      next: (users) => {
        this.users.set(users);
        this.usersLoading.set(false);
      },
      error: () => {
        this.usersError.set('La liste des comptes ne peut pas être chargée.');
        this.usersLoading.set(false);
      },
    });
  }

  toggleUser(user: AdminUser): void {
    if (user.id === this.auth.user()?.id && user.isActive) {
      this.actionError.set('Vous ne pouvez pas désactiver votre propre compte.');
      return;
    }

    this.actionError.set('');
    this.updatingUserId.set(user.id);
    this.api.setUserActive(user.id, !user.isActive).subscribe({
      next: () => {
        this.users.update((users) => users.map((candidate) =>
          candidate.id === user.id ? { ...candidate, isActive: !user.isActive } : candidate));
        this.updatingUserId.set('');
      },
      error: (error: unknown) => {
        this.updatingUserId.set('');
        this.actionError.set(error instanceof HttpErrorResponse && error.status === 409
          ? 'Cette opération est interdite : gardez un administrateur actif et ne désactivez pas votre compte.'
          : 'Le statut du compte n’a pas pu être modifié.');
      },
    });
  }
}
