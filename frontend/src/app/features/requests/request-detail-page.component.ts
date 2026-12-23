import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RequestDetail } from '../../core/models/workflows';
import { AuthApiService } from '../../core/services/auth-api.service';
import { WorkflowsApiService } from '../../core/services/workflows-api.service';

type QuoteLineForm = FormGroup<{
  designation: FormControl<string>;
  quantity: FormControl<number>;
  unitPrice: FormControl<number>;
}>;

@Component({
  selector: 'app-request-detail-page',
  imports: [DatePipe, DecimalPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './request-detail-page.component.html',
})
export class RequestDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly formBuilder = inject(FormBuilder);
  private readonly workflows = inject(WorkflowsApiService);

  readonly auth = inject(AuthApiService);
  readonly request = signal<RequestDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly messageError = signal('');
  readonly quoteError = signal('');
  readonly messageBusy = signal(false);
  readonly quoteBusy = signal(false);
  readonly selectedQuoteVersion = signal<number | null>(null);
  readonly acceptingQuoteId = signal('');
  readonly messageForm = new FormGroup({
    body: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(4000)],
    }),
  });
  readonly quoteLines = new FormArray<QuoteLineForm>([this.createQuoteLine()]);
  readonly quoteForm = this.formBuilder.group({
    validUntil: this.formBuilder.nonNullable.control(this.defaultValidUntil(), Validators.required),
    leadTimeDays: this.formBuilder.nonNullable.control(14, [Validators.min(1), Validators.max(365)]),
    lines: this.quoteLines,
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const requestId = params.get('id');
      if (!requestId) {
        this.error.set('Le dossier demandé est invalide.');
        this.loading.set(false);
        return;
      }
      this.load(requestId);
    });
  }

  load(requestId = this.request()?.id): void {
    if (!requestId) return;
    this.loading.set(true);
    this.error.set('');
    this.workflows.getRequest(requestId).subscribe({
      next: (request) => {
        this.request.set(request);
        if (request.quotes.length > 0 && this.selectedQuoteVersion() === null) {
          this.selectedQuoteVersion.set(Math.max(...request.quotes.map((q) => q.version)));
        }
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(error instanceof HttpErrorResponse && error.status === 404
          ? 'Ce dossier est introuvable ou ne vous est pas accessible.'
          : 'Le dossier ne peut pas être chargé pour le moment.');
        this.loading.set(false);
      },
    });
  }

  sendMessage(): void {
    const request = this.request();
    const body = this.messageForm.controls.body.value.trim();
    this.messageError.set('');
    if (!request || !body || this.messageForm.invalid || this.messageBusy()) {
      this.messageForm.markAllAsTouched();
      return;
    }

    this.messageBusy.set(true);
    this.workflows.addMessage(request.id, body).subscribe({
      next: () => {
        this.messageForm.reset();
        this.messageBusy.set(false);
        this.load(request.id);
      },
      error: () => {
        this.messageBusy.set(false);
        this.messageError.set('Le message n’a pas pu être envoyé. Réessayez.');
      },
    });
  }

  addQuoteLine(): void {
    if (this.quoteLines.length < 50) this.quoteLines.push(this.createQuoteLine());
  }

  removeQuoteLine(index: number): void {
    if (this.quoteLines.length > 1) this.quoteLines.removeAt(index);
  }

  sendQuote(): void {
    const request = this.request();
    this.quoteError.set('');
    if (!request || this.quoteForm.invalid || this.quoteLines.invalid || this.quoteBusy()) {
      this.quoteForm.markAllAsTouched();
      this.quoteLines.markAllAsTouched();
      return;
    }

    const values = this.quoteForm.getRawValue();
    const lines = this.quoteLines.getRawValue().map((line) => ({
      designation: line.designation.trim(),
      quantity: line.quantity,
      unitPrice: line.unitPrice,
    }));
    this.quoteBusy.set(true);
    this.workflows.createQuote(request.id, {
      validUntil: values.validUntil,
      leadTimeDays: values.leadTimeDays,
      lines,
    }).subscribe({
      next: () => {
        this.quoteBusy.set(false);
        this.quoteLines.clear();
        this.quoteLines.push(this.createQuoteLine());
        this.load(request.id);
      },
      error: (error: unknown) => {
        this.quoteBusy.set(false);
        this.quoteError.set(error instanceof HttpErrorResponse && error.status === 409
          ? 'Cette demande est déjà clôturée.'
          : 'Le devis n’a pas pu être envoyé. Vérifiez les montants et réessayez.');
      },
    });
  }

  acceptQuote(quoteId: string): void {
    this.acceptingQuoteId.set(quoteId);
    this.quoteError.set('');
    this.workflows.acceptQuote(quoteId).subscribe({
      next: () => {
        this.acceptingQuoteId.set('');
        this.load();
      },
      error: (error: unknown) => {
        this.acceptingQuoteId.set('');
        this.quoteError.set(error instanceof HttpErrorResponse && error.status === 409
          ? 'Ce devis a expiré ou a été remplacé. Consultez la dernière version.'
          : 'Le devis n’a pas pu être accepté. Réessayez.');
      },
    });
  }

  printQuote(): void {
    window.print();
  }

  canAcceptQuote(quote: RequestDetail['quotes'][number]): boolean {
    const request = this.request();
    if (!request || !this.auth.isClient || request.status !== 'Quoted' || quote.status !== 'Sent') {
      return false;
    }
    const latestVersion = Math.max(...request.quotes.map((candidate) => candidate.version));
    return quote.version === latestVersion
      && quote.validUntil >= new Date().toISOString().slice(0, 10);
  }

  private createQuoteLine(): QuoteLineForm {
    return new FormGroup({
      designation: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(200)],
      }),
      quantity: new FormControl(1, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(1), Validators.max(100)],
      }),
      unitPrice: new FormControl(0.01, {
        nonNullable: true,
        validators: [Validators.required, Validators.min(0.01), Validators.max(9999999999.99)],
      }),
    });
  }

  private defaultValidUntil(): string {
    const date = new Date();
    date.setDate(date.getDate() + 14);
    return date.toISOString().slice(0, 10);
  }
}
