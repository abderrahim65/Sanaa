import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ProductsApiService } from '../../core/services/products-api.service';
import { ProductCategory, ProductSummary, SearchResponse, SearchResult } from '../../core/models/product';
import { AuthApiService } from '../../core/services/auth-api.service';

@Component({
  selector: 'app-catalogue-page',
  imports: [DecimalPipe, FormsModule, RouterLink],
  templateUrl: './catalogue-page.component.html',
  styleUrl: './catalogue-page.component.css',
})
export class CataloguePageComponent {
  private readonly productsApi = inject(ProductsApiService);
  readonly auth = inject(AuthApiService);

  readonly categories: { value: ProductCategory | ''; label: string }[] = [
    { value: '', label: 'Toutes les catégories' },
    { value: 'Table', label: "Tables d'appoint" },
    { value: 'Shelf', label: 'Étagères' },
    { value: 'Stool', label: 'Tabourets' },
  ];
  readonly query = signal('');
  readonly category = signal<ProductCategory | ''>('');
  readonly material = signal('');
  readonly maxWidthCm = signal<number | null>(null);
  readonly maxDepthCm = signal<number | null>(null);
  readonly maxHeightCm = signal<number | null>(null);
  readonly results = signal<SearchResult[]>([]);
  readonly response = signal<SearchResponse | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly feedbackState = signal<'idle' | 'sending' | 'sent'>('idle');
  readonly feedbackError = signal('');
  private requestNumber = 0;

  constructor() {
    this.search();
  }

  posterFor(product: ProductSummary): string {
    if (product.posterUrl) return product.posterUrl;
    const cat = String(product.category).toLowerCase();
    if (cat.includes('etag') || cat.includes('étag') || cat.includes('shelf')) {
      return '/images/etagere-murale.webp';
    }
    if (cat.includes('stool') || cat.includes('tabouret')) {
      return '/images/tabouret-comptoir.webp';
    }
    return '/images/table-appoint.webp';
  }

  search(): void {
    const requestNumber = ++this.requestNumber;
    this.loading.set(true);
    this.error.set('');
    this.feedbackState.set('idle');
    this.feedbackError.set('');

    this.productsApi.search({
      text: this.query().trim(),
      category: this.category() || null,
      material: this.material().trim() || null,
      maxWidthCm: this.maxWidthCm(),
      maxDepthCm: this.maxDepthCm(),
      maxHeightCm: this.maxHeightCm(),
      limit: 12,
    }).subscribe({
      next: (response) => {
        if (requestNumber !== this.requestNumber) return;
        this.response.set(response);
        this.results.set(response.results);
        this.loading.set(false);
      },
      error: () => {
        if (requestNumber !== this.requestNumber) return;
        this.error.set('Le catalogue est momentanément indisponible. Réessayez dans un instant.');
        this.response.set(null);
        this.results.set([]);
        this.loading.set(false);
      },
    });
  }

  submitFeedback(isUseful: boolean): void {
    const searchId = this.response()?.searchId;
    if (!searchId || this.feedbackState() !== 'idle') return;

    this.feedbackState.set('sending');
    this.feedbackError.set('');
    this.productsApi.submitFeedback(searchId, isUseful).subscribe({
      next: () => this.feedbackState.set('sent'),
      error: () => {
        this.feedbackState.set('idle');
        this.feedbackError.set('Votre avis n’a pas pu être enregistré. Réessayez.');
      },
    });
  }
}
