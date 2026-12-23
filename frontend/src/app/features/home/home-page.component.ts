import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MagneticDirective } from '../../core/directives/magnetic.directive';
import { ParallaxDirective } from '../../core/directives/parallax.directive';
import { RevealDirective } from '../../core/directives/reveal.directive';
import { ProductSummary } from '../../core/models/product';
import { ProductsApiService } from '../../core/services/products-api.service';
import { ProductViewerComponent } from '../../shared/product-viewer.component';

@Component({
  selector: 'app-home-page',
  imports: [MagneticDirective, ParallaxDirective, ProductViewerComponent, RevealDirective, RouterLink],
  templateUrl: './home-page.component.html',
  styleUrl: './home-page.component.css',
})
export class HomePageComponent {
  private readonly productsApi = inject(ProductsApiService);
  readonly products = signal<ProductSummary[]>([]);

  constructor() {
    this.productsApi.getProducts().subscribe({
      next: (page) => this.products.set(page.items.slice(0, 6)),
      error: () => this.products.set([]),
    });
  }
}
