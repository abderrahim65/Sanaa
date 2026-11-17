import { Component, CUSTOM_ELEMENTS_SCHEMA, input, signal } from '@angular/core';
import '@google/model-viewer';

@Component({
  selector: 'app-product-viewer',
  standalone: true,
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  template: `
    <section class="viewer">
      @if (!opened() || failed()) {
        <img [src]="poster()" [alt]="description()" width="800" height="600" />
      }
      @if (!opened()) {
        <button type="button" (click)="opened.set(true)">Explorer en 3D</button>
      }
      @if (opened() && !failed()) {
        <model-viewer
          [attr.src]="src()"
          [attr.poster]="poster()"
          [attr.alt]="description()"
          camera-controls
          touch-action="pan-y"
          shadow-intensity="1"
          exposure="1"
          (error)="failed.set(true)"
        ></model-viewer>
        <button type="button" (click)="opened.set(false)">Revenir a l'image</button>
      }
      @if (failed()) {
        <p role="status">La vue 3D est indisponible. L'image reste accessible.</p>
      }
      <p class="note">Apercu indicatif. Les dimensions et finitions du devis font reference.</p>
    </section>
  `,
  styles: [`
    :host { display: block; }
    .viewer { overflow: hidden; border-radius: 20px; background: #f3eee7; padding: 16px; }
    img { display: block; width: 100%; height: auto; aspect-ratio: 4 / 3; object-fit: contain; }
    model-viewer { display: block; width: 100%; height: clamp(280px, 50vh, 520px); }
    button { margin-top: 12px; padding: 10px 16px; cursor: pointer; }
    .note { color: #514a43; font-size: 0.875rem; }
  `],
})
export class ProductViewerComponent {
  readonly src = input.required<string>();
  readonly poster = input.required<string>();
  readonly description = input('Apercu tridimensionnel du produit');
  readonly opened = signal(false);
  readonly failed = signal(false);
}
