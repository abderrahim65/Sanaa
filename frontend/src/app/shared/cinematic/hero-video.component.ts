import { Component, input, signal } from '@angular/core';

@Component({
  selector: 'app-hero-video',
  standalone: true,
  template: `
    <div class="hero-video-wrap">
      @if (failed()) {
        <img [src]="poster()" [alt]="alt()" width="1280" height="720" loading="lazy" />
      } @else {
        <video
          controls
          muted
          playsinline
          preload="none"
          [attr.poster]="poster()"
          [attr.aria-label]="alt()"
          (error)="failed.set(true)"
        >
          @if (webmSrc()) {
            <source [src]="webmSrc()" type="video/webm" />
          }
          <source [src]="mp4Src()" type="video/mp4" />
          Votre navigateur ne peut pas lire cette vidéo.
        </video>
      }
    </div>
  `,
  styles: [`
    :host { display: block; }
    .hero-video-wrap { overflow: hidden; border-radius: 20px; background: var(--c-ink-2); }
    video, img { display: block; width: 100%; height: auto; aspect-ratio: 16 / 9; object-fit: cover; }
  `],
})
export class HeroVideoComponent {
  readonly poster = input.required<string>();
  readonly mp4Src = input.required<string>();
  readonly webmSrc = input<string>('');
  readonly alt = input('Présentation vidéo de la pièce façonnée à l’atelier');
  readonly failed = signal(false);
}
