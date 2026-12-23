import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { MotionService } from './motion.service';

@Injectable({ providedIn: 'root' })
export class ScrollService {
  private readonly motion = inject(MotionService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private initialized = false;
  private lastScrollY = 0;

  readonly scrolled = signal(false);
  readonly hiddenNav = signal(false);

  init(): void {
    if (this.initialized || typeof window === 'undefined') {
      return;
    }
    this.initialized = true;

    const onScroll = () => {
      const y = window.scrollY;
      this.scrolled.set(y > 80);
      if (this.motion.reduced()) {
        this.hiddenNav.set(false);
      } else {
        this.hiddenNav.set(y > 180 && y > this.lastScrollY + 4);
      }
      this.lastScrollY = y;
    };

    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    const sub = this.router.events
      .pipe(filter((event) => event instanceof NavigationEnd))
      .subscribe(() => {
        this.hiddenNav.set(false);
        this.lastScrollY = 0;
        if (!window.location.hash) {
          window.scrollTo({ top: 0, behavior: this.motion.reduced() ? 'auto' : 'instant' as ScrollBehavior });
        }
      });

    this.destroyRef.onDestroy(() => {
      window.removeEventListener('scroll', onScroll);
      sub.unsubscribe();
    });
  }
}
