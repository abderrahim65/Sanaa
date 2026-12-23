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
  selector: '[appReveal]',
  standalone: true,
})
export class RevealDirective {
  private readonly el = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly motion = inject(MotionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly delay = input<number>(0);
  readonly y = input<number>(28);
  readonly once = input<boolean>(true);

  constructor() {
    afterNextRender(() => {
      const node = this.el.nativeElement;
      if (this.motion.reduced() || typeof IntersectionObserver === 'undefined') {
        node.style.opacity = '1';
        node.style.transform = 'none';
        return;
      }

      node.style.opacity = '0';
      node.style.transform = `translate3d(0, ${this.y()}px, 0)`;
      node.style.transition = `opacity 720ms cubic-bezier(0.22, 1, 0.36, 1) ${this.delay()}ms, transform 720ms cubic-bezier(0.22, 1, 0.36, 1) ${this.delay()}ms`;

      const observer = new IntersectionObserver(
        (entries) => {
          for (const entry of entries) {
            if (entry.isIntersecting) {
              node.style.opacity = '1';
              node.style.transform = 'translate3d(0, 0, 0)';
              if (this.once()) {
                observer.unobserve(node);
              }
            } else if (!this.once()) {
              node.style.opacity = '0';
              node.style.transform = `translate3d(0, ${this.y()}px, 0)`;
            }
          }
        },
        { threshold: 0.12, rootMargin: '0px 0px -40px 0px' },
      );

      observer.observe(node);
      this.destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
