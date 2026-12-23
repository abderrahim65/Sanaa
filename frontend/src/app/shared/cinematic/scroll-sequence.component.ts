import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { MotionService } from '../../core/motion/motion.service';

@Component({
  selector: 'app-scroll-sequence',
  standalone: true,
  template: `
    <div class="sequence-shell">
      <img
        class="sequence-poster"
        [class.hidden]="canvasReady()"
        [src]="poster()"
        [alt]="alt()"
        [attr.width]="width()"
        [attr.height]="height()"
        fetchpriority="high"
      />
      @if (canvasReady()) {
        <canvas
          #sequenceCanvas
          class="sequence"
          aria-hidden="true"
          [attr.width]="width()"
          [attr.height]="height()"
        ></canvas>
      }
      @if (loadingProgress() > 0 && loadingProgress() < 100 && !canvasReady()) {
        <div
          class="sequence-progress"
          role="progressbar"
          aria-label="Chargement de la séquence visuelle"
          [attr.aria-valuenow]="loadingProgress()"
          aria-valuemin="0"
          aria-valuemax="100"
        >
          <span [style.width.%]="loadingProgress()"></span>
        </div>
      }
    </div>
  `,
  styles: [`
    :host { display: block; width: 100%; height: 100%; }
    .sequence-shell { position: relative; width: 100%; height: 100%; overflow: hidden; }
    .sequence-poster, .sequence { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }
    .sequence-poster.hidden { opacity: 0; pointer-events: none; }
    .sequence-progress { position: absolute; inset: auto 0 0 0; height: 2px; background: rgb(255 255 255 / 16%); }
    .sequence-progress span { display: block; height: 100%; background: var(--c-wood); transition: width 160ms ease; }
  `],
})
export class ScrollSequenceComponent {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly motion = inject(MotionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly canvasRef = viewChild<ElementRef<HTMLCanvasElement>>('sequenceCanvas');

  readonly frames = input<number>(0);
  readonly path = input<string>('/sequences/table/frame-');
  readonly width = input<number>(1280);
  readonly height = input<number>(720);
  readonly poster = input.required<string>();
  readonly alt = input('Table d’appoint en bois façonnée par l’atelier');

  readonly loadingProgress = signal(0);
  readonly canvasReady = signal(false);

  private bitmaps: ImageBitmap[] = [];

  constructor() {
    afterNextRender(() => {
      if (
        this.frames() <= 0 ||
        !this.motion.cinematic() ||
        window.innerWidth < 768 ||
        typeof createImageBitmap === 'undefined'
      ) {
        return;
      }

      void this.preloadAndBind();
    });

    this.destroyRef.onDestroy(() => {
      for (const bitmap of this.bitmaps) {
        bitmap.close();
      }
      this.bitmaps = [];
    });
  }

  private async preloadAndBind(): Promise<void> {
    const total = Math.min(this.frames(), 80);
    const loaded: ImageBitmap[] = [];
    try {
      for (let i = 1; i <= total; i++) {
        const index = String(i).padStart(4, '0');
        const response = await fetch(`${this.path()}${index}.webp`);
        if (!response.ok) {
          throw new Error(`Frame ${index} unavailable`);
        }
        const blob = await response.blob();
        loaded.push(await createImageBitmap(blob));
        this.loadingProgress.set(Math.round((i / total) * 100));
      }
    } catch {
      for (const bitmap of loaded) {
        bitmap.close();
      }
      this.loadingProgress.set(0);
      return;
    }

    this.bitmaps = loaded;
    this.canvasReady.set(true);

    const drawFrame = () => {
      const canvas = this.canvasRef()?.nativeElement;
      if (!canvas || this.bitmaps.length === 0) {
        return;
      }
      const ctx = canvas.getContext('2d');
      if (!ctx) {
        return;
      }
      const rect = this.host.nativeElement.getBoundingClientRect();
      const progress = Math.max(0, Math.min(1, -rect.top / Math.max(1, rect.height)));
      const frameIndex = Math.min(
        this.bitmaps.length - 1,
        Math.floor(progress * (this.bitmaps.length - 1)),
      );
      ctx.clearRect(0, 0, canvas.width, canvas.height);
      ctx.drawImage(this.bitmaps[frameIndex], 0, 0, canvas.width, canvas.height);
    };

    const onScroll = () => window.requestAnimationFrame(drawFrame);
    window.addEventListener('scroll', onScroll, { passive: true });
    window.requestAnimationFrame(drawFrame);
    this.destroyRef.onDestroy(() => window.removeEventListener('scroll', onScroll));
  }
}
