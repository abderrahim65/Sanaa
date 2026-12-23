import { Component, CUSTOM_ELEMENTS_SCHEMA, effect, input, signal } from '@angular/core';
import '@google/model-viewer';

@Component({
  selector: 'app-product-viewer',
  standalone: true,
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  template: `
    <section class="viewer" data-lenis-prevent>
        @if (!opened() || failed()) {
        @if (!posterFailed()) {
          <img [src]="poster()" [alt]="description()" width="800" height="600" (error)="posterFailed.set(true)" />
        } @else {
          <div class="poster-fallback" role="img" [attr.aria-label]="description()">
            <span>{{ description() }}</span>
            <small>Aperçu visuel indisponible</small>
          </div>
        }
      }
      @if (!opened()) {
        <button type="button" (click)="opened.set(true)">Explorer en 3D</button>
      }
      @if (opened() && !failed()) {
        <model-viewer
          [attr.src]="src()"
          [attr.poster]="poster()"
          [attr.alt]="description()"
          [style.filter]="activeFinish().filter"
          camera-controls
          touch-action="pan-y"
          shadow-intensity="1"
          exposure="1"
          interpolation-decay="200"
          [attr.auto-rotate]="autoRotate() ? '' : null"
          rotation-per-second="12deg"
          loading="eager"
          (load)="loaded.set(true)"
          (error)="failed.set(true)"
        ></model-viewer>
        @if (!loaded()) { <p class="loading-model" role="status">Préparation de la vue 3D…</p> }
        @if (loaded()) {
          <div class="finish-swatches" role="group" aria-label="Aperçu visuel de teinte">
            <span class="swatch-title">Teinte indicative :</span>
            @for (finish of finishes; track finish.id) {
              <button
                type="button"
                class="swatch-btn"
                [class.active]="selectedFinishId() === finish.id"
                [attr.aria-pressed]="selectedFinishId() === finish.id"
                (click)="selectedFinishId.set(finish.id)"
              >
                <span class="swatch-dot" [style.background]="finish.swatch" aria-hidden="true"></span>
                {{ finish.label }}
              </button>
            }
          </div>
        }
        <div class="viewer-actions">
          @if (loaded()) {
            <button type="button" class="secondary" [attr.aria-pressed]="autoRotate()" (click)="toggleAutoRotate()">
              {{ autoRotate() ? 'Arrêter la rotation' : 'Faire tourner la pièce' }}
            </button>
          }
          <button type="button" (click)="opened.set(false); loaded.set(false); autoRotate.set(false); selectedFinishId.set('natural')">Revenir à l'image</button>
        </div>
      }
      @if (failed() || posterFailed()) {
        <p role="status">
          @if (failed()) {
            La vue 3D est indisponible. L'image reste accessible.
          } @else {
            L'image de remplacement est indisponible. La vue 3D reste accessible.
          }
        </p>
      }
      <p class="note">Aperçu indicatif. Les dimensions et finitions du devis font référence.</p>
    </section>
  `,
  styles: [`
    :host { display: block; }
    .viewer { overflow: hidden; border: 1px solid var(--c-sand); border-radius: 20px; background: var(--c-paper-2); padding: 16px; }
    img { display: block; width: 100%; height: auto; aspect-ratio: 4 / 3; object-fit: contain; }
    .poster-fallback { display: flex; min-height: 280px; flex-direction: column; align-items: center; justify-content: center; gap: 8px; padding: 24px; background: #e8ded0; color: #514a43; text-align: center; }
    .poster-fallback small { color: #71695f; }
    model-viewer { display: block; width: 100%; height: clamp(280px, 50vh, 520px); animation: viewer-in 400ms ease both; }
    .viewer-actions { display: flex; flex-wrap: wrap; gap: 10px; }
    .finish-swatches { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; margin-top: 12px; }
    .swatch-title { color: var(--c-text-muted); font-size: .82rem; font-weight: 600; }
    .swatch-btn { display: inline-flex; min-height: 34px; margin-top: 0; align-items: center; gap: 6px; padding: 5px 11px; border: 1px solid var(--c-sand); border-radius: 999px; background: var(--c-paper); color: var(--c-text); font-size: .8rem; font-weight: 650; }
    .swatch-btn.active { border-color: var(--c-wood-2); background: var(--c-ink); color: var(--c-paper); }
    .swatch-dot { width: 12px; height: 12px; border: 1px solid rgb(0 0 0 / 20%); border-radius: 50%; }
    button { min-height: 44px; margin-top: 12px; padding: 10px 16px; border: 0; border-radius: 999px; background: var(--c-ink); color: var(--c-paper); cursor: pointer; font: inherit; font-weight: 700; }
    button.secondary { border: 1px solid var(--c-sand); background: var(--c-paper); color: var(--c-ink); }
    .loading-model { margin: 12px 0 0; color: var(--c-text-muted); font-size: .88rem; }
    .note { color: var(--c-text-muted); font-size: 0.875rem; }
    @keyframes viewer-in { from { opacity: 0; } to { opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { model-viewer { animation: none; } }
  `],
})
export class ProductViewerComponent {
  readonly src = input.required<string>();
  readonly poster = input.required<string>();
  readonly description = input('Apercu tridimensionnel du produit');
  readonly opened = signal(false);
  readonly failed = signal(false);
  readonly posterFailed = signal(false);
  readonly loaded = signal(false);
  readonly autoRotate = signal(false);
  readonly finishes = [
    { id: 'natural', label: 'Naturel', swatch: '#c9a67d', filter: 'none' },
    { id: 'oak', label: 'Chêne clair', swatch: '#dfc39a', filter: 'brightness(1.06) saturate(0.92)' },
    { id: 'walnut', label: 'Noyer foncé', swatch: '#6d4c34', filter: 'brightness(0.78) contrast(1.08) sepia(0.2)' },
  ];
  readonly selectedFinishId = signal('natural');

  activeFinish() {
    return this.finishes.find((f) => f.id === this.selectedFinishId()) ?? this.finishes[0];
  }

  constructor() {
    effect(() => {
      this.src();
      this.poster();
      this.opened.set(false);
      this.failed.set(false);
      this.posterFailed.set(false);
      this.loaded.set(false);
      this.autoRotate.set(false);
      this.selectedFinishId.set('natural');
    });
  }

  toggleAutoRotate(): void {
    this.autoRotate.update((value) => !value);
  }
}
