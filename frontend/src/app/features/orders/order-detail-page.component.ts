import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Order } from '../../core/models/workflows';
import { AuthApiService } from '../../core/services/auth-api.service';
import { WorkflowsApiService } from '../../core/services/workflows-api.service';

@Component({
  selector: 'app-order-detail-page',
  imports: [DatePipe, DecimalPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './order-detail-page.component.html',
})
export class OrderDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly workflows = inject(WorkflowsApiService);

  readonly auth = inject(AuthApiService);
  readonly order = signal<Order | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly updateError = signal('');
  readonly busy = signal(false);
  readonly selectedStatus = new FormControl('', { nonNullable: true, validators: [Validators.required] });
  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] });

  readonly orderSteps = [
    { key: 'Confirmed', label: 'Confirmée' },
    { key: 'InPreparation', label: 'En préparation' },
    { key: 'InFabrication', label: 'En fabrication' },
    { key: 'Ready', label: 'Prête' },
    { key: 'Delivered', label: 'Remise' },
  ];

  stepIndex(status: string): number {
    return this.orderSteps.findIndex((step) => step.key === status);
  }

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('id');
      if (!id) {
        this.error.set('La commande demandée est invalide.');
        this.loading.set(false);
        return;
      }
      this.load(id);
    });
  }

  load(id = this.order()?.id): void {
    if (!id) return;
    this.loading.set(true);
    this.workflows.getOrder(id).subscribe({
      next: (order) => {
        this.order.set(order);
        this.selectedStatus.setValue(order.allowedNextStatuses[0] ?? '');
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(error instanceof HttpErrorResponse && error.status === 404
          ? 'Cette commande est introuvable ou ne vous est pas accessible.'
          : 'Le suivi de la commande est indisponible.');
        this.loading.set(false);
      },
    });
  }

  updateStatus(): void {
    const order = this.order();
    if (!order || !this.auth.isStaff || this.selectedStatus.invalid || this.busy()) return;

    this.updateError.set('');
    this.busy.set(true);
    this.workflows.updateOrderStatus(order.id, {
      status: this.selectedStatus.value,
      note: this.note.value.trim() || null,
    }).subscribe({
      next: (updated) => {
        this.order.set(updated);
        this.selectedStatus.setValue(updated.allowedNextStatuses[0] ?? '');
        this.note.setValue('');
        this.busy.set(false);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.updateError.set(error instanceof HttpErrorResponse && error.status === 409
          ? 'Cette transition n’est plus disponible. Rechargez la commande.'
          : 'Le statut n’a pas pu être modifié.');
      },
    });
  }
}
