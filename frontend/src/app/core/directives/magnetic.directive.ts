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
  selector: '[appMagnetic]',
  standalone: true,
})
export class MagneticDirective {
  private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly motion = inject(MotionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly strength = input<number>(0.22);

  constructor() {
    afterNextRender(() => {
      if (!this.motion.pointerFx()) {
        return;
      }

      const node = this.el.nativeElement;
      node.style.transition = 'transform 260ms cubic-bezier(0.22, 1, 0.36, 1)';

      const onMove = (event: PointerEvent) => {
        if (!this.motion.pointerFx()) {
          node.style.transform = '';
          return;
        }
        const rect = node.getBoundingClientRect();
        const dx = event.clientX - (rect.left + rect.width / 2);
        const dy = event.clientY - (rect.top + rect.height / 2);
        const tx = Math.max(-10, Math.min(10, dx * this.strength()));
        const ty = Math.max(-8, Math.min(8, dy * this.strength()));
        node.style.transform = `translate3d(${tx.toFixed(1)}px, ${ty.toFixed(1)}px, 0)`;
      };

      const onLeave = () => {
        node.style.transform = 'translate3d(0, 0, 0)';
      };

      node.addEventListener('pointermove', onMove, { passive: true });
      node.addEventListener('pointerleave', onLeave, { passive: true });

      this.destroyRef.onDestroy(() => {
        node.removeEventListener('pointermove', onMove);
        node.removeEventListener('pointerleave', onLeave);
      });
    });
  }
}
