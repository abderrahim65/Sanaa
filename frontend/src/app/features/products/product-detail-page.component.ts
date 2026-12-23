import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, distinctUntilChanged, map, of, switchMap } from 'rxjs';
import { ProductDetail } from '../../core/models/product';
import { ProductsApiService } from '../../core/services/products-api.service';
import { ProductViewerComponent } from '../../shared/product-viewer.component';

@Component({
  selector: 'app-product-detail-page',
  imports: [ProductViewerComponent, RouterLink],
  templateUrl: './product-detail-page.component.html',
  styleUrl: './product-detail-page.component.css',
})
export class ProductDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly productsApi = inject(ProductsApiService);

  readonly product = signal<ProductDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');

  constructor() {
    this.route.paramMap.pipe(
      map((params) => params.get('id')),
      distinctUntilChanged(),
      switchMap((id) => {
        this.product.set(null);
        this.error.set('');
        this.loading.set(true);
        if (!id) {
          this.error.set('La référence demandée est invalide.');
          this.loading.set(false);
          return of(null);
        }
        return this.productsApi.getProduct(id).pipe(
          catchError(() => {
            this.error.set('Cette référence est introuvable ou momentanément indisponible.');
            return of(null);
          }),
        );
      }),
    ).subscribe((product) => {
      this.product.set(product);
      this.loading.set(false);
    });
  }
}
