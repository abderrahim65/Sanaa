import { Component, DestroyRef, afterNextRender, inject, signal } from '@angular/core';
import { MotionService } from '../../core/motion/motion.service';

@Component({
  selector: 'app-cursor',
  standalone: true,
  template: `
    @if (motion.pointerFx() && visible()) {
      <div
        class="atelier-cursor"
        aria-hidden="true"
        [style.transform]="'translate3d(' + x() + 'px, ' + y() + 'px, 0)'"
      ></div>
    }
  `,
  styles: [`
    .atelier-cursor {
      position: fixed;
      z-index: 90;
      top: 0;
      left: 0;
      width: 24px;
      height: 24px;
      margin: -12px 0 0 -12px;
      border: 1.5px solid rgb(185 131 74 / 65%);
      border-radius: 50%;
      pointer-events: none;
      transition: transform 90ms linear, opacity 200ms ease;
    }
    @media (hover: none), (pointer: coarse), (prefers-reduced-motion: reduce) {
      .atelier-cursor { display: none; }
    }
  `],
})
export class CursorComponent {
  readonly motion = inject(MotionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly x = signal(-100);
  readonly y = signal(-100);
  readonly visible = signal(false);

  constructor() {
    afterNextRender(() => {
      if (!this.motion.pointerFx()) {
        return;
      }

      const onMove = (event: PointerEvent) => {
        if (event.pointerType === 'touch') return;
        this.x.set(event.clientX);
        this.y.set(event.clientY);
        this.visible.set(true);
      };
      const onLeave = () => this.visible.set(false);

      window.addEventListener('pointermove', onMove, { passive: true });
      document.addEventListener('pointerleave', onLeave, { passive: true });
      this.destroyRef.onDestroy(() => {
        window.removeEventListener('pointermove', onMove);
        document.removeEventListener('pointerleave', onLeave);
      });
    });
  }
}
