import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { RequestSummary } from '../../core/models/workflows';
import { WorkflowsApiService } from '../../core/services/workflows-api.service';

@Component({
  selector: 'app-request-list-page',
  imports: [DatePipe, RouterLink],
  templateUrl: './request-list-page.component.html',
})
export class RequestListPageComponent {
  private readonly workflows = inject(WorkflowsApiService);

  readonly requests = signal<RequestSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');

  constructor() {
    this.workflows.getRequests().subscribe({
      next: (page) => {
        this.requests.set(page.items);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Vos demandes ne peuvent pas être chargées pour le moment.');
        this.loading.set(false);
      },
    });
  }
}
