import { Injectable, computed, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class MotionService {
  private readonly hasMatchMedia =
    typeof window !== 'undefined' && typeof window.matchMedia === 'function';
  private readonly mq = this.hasMatchMedia
    ? window.matchMedia('(prefers-reduced-motion: reduce)')
    : null;
  private readonly touchMq = this.hasMatchMedia
    ? window.matchMedia('(pointer: coarse)')
    : null;

  readonly reduced = signal(this.mq?.matches ?? false);
  readonly isTouch = signal(this.touchMq?.matches ?? false);
  readonly lowTier = signal(this.detectLowTier());

  /** Scroll scrubbing, parallax, and heavy reveals. */
  readonly cinematic = computed(() => !this.reduced() && !this.lowTier());
  /** Magnetic buttons and pointer-tracking hover effects. */
  readonly pointerFx = computed(() => !this.reduced() && !this.isTouch());

  constructor() {
    this.mq?.addEventListener('change', (event) => this.reduced.set(event.matches));
    this.touchMq?.addEventListener('change', (event) => this.isTouch.set(event.matches));
  }

  private detectLowTier(): boolean {
    if (typeof window === 'undefined' || typeof navigator === 'undefined') {
      return false;
    }
    const cores = navigator.hardwareConcurrency ?? 8;
    const memory = (navigator as Navigator & { deviceMemory?: number }).deviceMemory;
    return cores <= 4 || (typeof memory === 'number' && memory <= 4);
  }
}
