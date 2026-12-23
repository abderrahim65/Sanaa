import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ProductCategory } from '../../core/models/product';
import { WorkflowsApiService } from '../../core/services/workflows-api.service';

@Component({
  selector: 'app-new-request-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './new-request-page.component.html',
})
export class NewRequestPageComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly workflows = inject(WorkflowsApiService);

  readonly busy = signal(false);
  readonly error = signal('');
  readonly step = signal(0);
  readonly steps = [
    { label: 'Objet' },
    { label: 'Dimensions' },
    { label: 'Finition & quantité' },
    { label: 'Date & description' },
  ];
  readonly categories: { value: ProductCategory; label: string }[] = [
    { value: 'Table', label: "Table d'appoint" },
    { value: 'Shelf', label: 'Étagère' },
    { value: 'Stool', label: 'Tabouret' },
  ];
  private readonly productId = this.route.snapshot.queryParamMap.get('productId');

  readonly form = this.formBuilder.group({
    category: this.formBuilder.nonNullable.control<ProductCategory>('Table'),
    widthCm: this.formBuilder.nonNullable.control(60, [Validators.required, Validators.min(1), Validators.max(1000)]),
    depthCm: this.formBuilder.nonNullable.control(40, [Validators.required, Validators.min(1), Validators.max(1000)]),
    heightCm: this.formBuilder.nonNullable.control(45, [Validators.required, Validators.min(1), Validators.max(1000)]),
    material: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    finish: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    quantity: this.formBuilder.nonNullable.control(1, [Validators.required, Validators.min(1), Validators.max(100)]),
    description: this.formBuilder.nonNullable.control('', [Validators.required, Validators.minLength(10), Validators.maxLength(2000)]),
    desiredDate: this.formBuilder.control<string | null>(null),
  });

  selectedCategoryLabel(): string {
    return this.categories.find((c) => c.value === this.form.controls.category.value)?.label ?? this.form.controls.category.value;
  }

  isStepValid(index: number): boolean {
    if (index === 0) return this.form.controls.category.valid;
    if (index === 1) {
      return this.form.controls.widthCm.valid && this.form.controls.depthCm.valid && this.form.controls.heightCm.valid;
    }
    if (index === 2) {
      return this.form.controls.material.valid && this.form.controls.finish.valid && this.form.controls.quantity.valid;
    }
    return this.form.controls.description.valid && this.form.controls.desiredDate.valid;
  }

  nextStep(): void {
    this.error.set('');
    const current = this.step();
    if (!this.isStepValid(current)) {
      if (current === 1) {
        this.form.controls.widthCm.markAsTouched();
        this.form.controls.depthCm.markAsTouched();
        this.form.controls.heightCm.markAsTouched();
      } else if (current === 2) {
        this.form.controls.material.markAsTouched();
        this.form.controls.finish.markAsTouched();
        this.form.controls.quantity.markAsTouched();
      }
      this.error.set('Complétez les champs obligatoires de cette étape avant de continuer.');
      return;
    }
    if (current < this.steps.length - 1) {
      this.step.set(current + 1);
    }
  }

  prevStep(): void {
    this.error.set('');
    if (this.step() > 0) {
      this.step.set(this.step() - 1);
    }
  }

  submit(): void {
    this.error.set('');
    if (this.form.invalid || this.busy()) {
      this.form.markAllAsTouched();
      return;
    }

    const form = this.form.getRawValue();
    this.busy.set(true);
    this.workflows.createRequest({
      ...form,
      productId: this.productId,
      desiredDate: form.desiredDate ? `${form.desiredDate}T00:00:00.000Z` : null,
    }).subscribe({
      next: (request) => {
        this.busy.set(false);
        void this.router.navigate(['/demandes', request.id]);
      },
      error: (error: unknown) => {
        this.busy.set(false);
        this.error.set(error instanceof HttpErrorResponse && error.status === 400
          ? 'Vérifiez les dimensions et les informations de votre demande.'
          : 'La demande n’a pas pu être envoyée. Réessayez.');
      },
    });
  }
}
