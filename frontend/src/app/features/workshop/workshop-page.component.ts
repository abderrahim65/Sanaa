import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ProductsApiService } from '../../core/services/products-api.service';
import { RequestSummary } from '../../core/models/workflows';
import { WorkflowsApiService } from '../../core/services/workflows-api.service';

@Component({
  selector: 'app-workshop-page',
  imports: [DatePipe, ReactiveFormsModule, RouterLink],
  templateUrl: './workshop-page.component.html',
})
export class WorkshopPageComponent {
  private readonly workflows = inject(WorkflowsApiService);
  private readonly productsApi = inject(ProductsApiService);
  private readonly fb = inject(FormBuilder);

  readonly requests = signal<RequestSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly savingProduct = signal(false);
  readonly productSuccess = signal('');
  readonly productError = signal('');

  readonly productForm = this.fb.group({
    name: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(120)]),
    category: this.fb.nonNullable.control('Table', [Validators.required]),
    material: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    finish: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(100)]),
    widthCm: this.fb.nonNullable.control(60, [Validators.required, Validators.min(1), Validators.max(1000)]),
    depthCm: this.fb.nonNullable.control(40, [Validators.required, Validators.min(1), Validators.max(1000)]),
    heightCm: this.fb.nonNullable.control(45, [Validators.required, Validators.min(1), Validators.max(1000)]),
    shortDescription: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(240)]),
    description: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(2000)]),
    posterUrl: this.fb.nonNullable.control('/images/table-appoint.webp', [Validators.maxLength(300)]),
    modelUrl: this.fb.nonNullable.control('', [Validators.maxLength(300)]),
  });

  constructor() {
    this.workflows.getRequests(1, 100).subscribe({
      next: (page) => {
        this.requests.set(page.items);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Les demandes de l’atelier ne peuvent pas être chargées.');
        this.loading.set(false);
      },
    });
  }

  createProduct(): void {
    this.productError.set('');
    this.productSuccess.set('');
    if (this.productForm.invalid || this.savingProduct()) {
      this.productForm.markAllAsTouched();
      this.productError.set('Complétez tous les champs obligatoires de la pièce.');
      return;
    }

    const v = this.productForm.getRawValue();
    this.savingProduct.set(true);
    this.productsApi.createProduct({
      name: v.name.trim(),
      category: v.category,
      material: v.material.trim(),
      finish: v.finish.trim(),
      widthCm: v.widthCm,
      depthCm: v.depthCm,
      heightCm: v.heightCm,
      shortDescription: v.shortDescription.trim(),
      description: v.description.trim(),
      posterUrl: v.posterUrl.trim() || null,
      modelUrl: v.modelUrl.trim() || null,
      isPublished: true,
    }).subscribe({
      next: (created) => {
        this.savingProduct.set(false);
        this.productSuccess.set(`Pièce publiée dans le catalogue : ${created.name}`);
        this.productForm.reset({
          name: '',
          category: 'Table',
          material: '',
          finish: '',
          widthCm: 60,
          depthCm: 40,
          heightCm: 45,
          shortDescription: '',
          description: '',
          posterUrl: '/images/table-appoint.webp',
          modelUrl: '',
        });
      },
      error: () => {
        this.savingProduct.set(false);
        this.productError.set('Impossible de créer la pièce. Vérifiez les chemins locaux (/images/... ou /models/...).');
      },
    });
  }
}
