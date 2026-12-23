import {
  DestroyRef,
  Directive,
  ElementRef,
  afterNextRender,
  inject,
  input,
} from '@angular/core';
import { MotionService } from '../motion/motion.service';

@Directive({
  selector: '[appParallax]',
  standalone: true,
})
export class ParallaxDirective {
  private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly motion = inject(MotionService);
  private readonly destroyRef = inject(DestroyRef);

  /** Depth multiplier between -0.4 and 0.4. */
  readonly speed = input<number>(0.15);

  constructor() {
    afterNextRender(() => {
      if (!this.motion.cinematic()) {
        return;
      }

      const node = this.el.nativeElement;
      let rafId = 0;

      const update = () => {
        rafId = 0;
        const rect = node.getBoundingClientRect();
        const centerOffset = rect.top + rect.height / 2 - window.innerHeight / 2;
        const shift = Math.max(-48, Math.min(48, centerOffset * this.speed()));
        node.style.transform = `translate3d(0, ${shift.toFixed(1)}px, 0)`;
      };

      const onScroll = () => {
        if (!rafId) {
          rafId = window.requestAnimationFrame(update);
        }
      };

      window.addEventListener('scroll', onScroll, { passive: true });
      update();

      this.destroyRef.onDestroy(() => {
        window.removeEventListener('scroll', onScroll);
        if (rafId) {
          window.cancelAnimationFrame(rafId);
        }
      });
    });
  }
}
