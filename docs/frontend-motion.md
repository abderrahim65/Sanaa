# Frontend Motion & Cinematic Architecture

SANAA uses an offline-first, zero-license motion layer built on native Web APIs (`IntersectionObserver`, `matchMedia`, View Transitions API, Pointer Events, Canvas `ImageBitmap`) with strict accessibility and performance guarantees.

## Architecture

- **`MotionService`** (`frontend/src/app/core/motion/motion.service.ts`) — single source of truth for motion flags:
  - `reduced`: tracks `(prefers-reduced-motion: reduce)` live.
  - `isTouch`: tracks `(pointer: coarse)`.
  - `lowTier`: `hardwareConcurrency <= 4` or `deviceMemory <= 4`.
  - `cinematic`: `!reduced() && !lowTier()`.
  - `pointerFx`: `!reduced() && !isTouch()`.
- **`ScrollService`** (`frontend/src/app/core/motion/scroll.service.ts`) — tracks scroll depth (`scrolled`) and direction (`hiddenNav`) for the glass topbar, and resets scroll on route change.
- **Directives** (`frontend/src/app/core/directives/`):
  - `[appReveal]` — fade/translate on viewport enter via `IntersectionObserver` (instant final state when `reduced()` is true).
  - `[appParallax]` — subtle scroll-linked `translate3d` depth offset (disabled when `!cinematic()`).
  - `[appMagnetic]` — gentle pointer attraction on buttons (disabled when `!pointerFx()`).
- **Cinematic components** (`frontend/src/app/shared/cinematic/`):
  - `<app-scroll-sequence>` — renders the LCP poster first, preloads WebP frames (`<= 80`) into `ImageBitmap` on desktop when `cinematic()` is true, scrubs on `<canvas>`, and frees all bitmaps on destroy.
  - `<app-hero-video>` — click-to-play `<video muted playsinline preload="none">` with poster fallback.
- **Route transitions**: `withViewTransitions({ skipInitialTransition: true })` with matching `[style.view-transition-name]="'product-' + id"` on catalogue cards and product detail hero.
- **3D viewer**: `<app-product-viewer>` has `data-lenis-prevent`, loads `@google/model-viewer` only after clicking **Explorer en 3D**, keeps the `"Aperçu indicatif"` disclaimer, and falls back to the poster on error.

## Asset Budgets (`npm run assets:check`)

Run inside `frontend/`:

```bash
npm run assets:check
```

Enforces:
- Every `.glb` in `public/models/` < **3 MB**
- Every poster in `public/images/` < **150 KB**
- Every sequence folder in `public/sequences/<name>/` < **4 MB**
- Zero external `http(s)` `<link>` or `<script>` tags in `src/index.html`

## Adding Optional Packages Later (with Internet)

If you want to upgrade to GSAP + Lenis + self-hosted fonts when online:

```bash
cd frontend
npm install gsap lenis @fontsource-variable/fraunces @fontsource-variable/inter
```

Then import `@fontsource-variable/fraunces` and `@fontsource-variable/inter` in `src/styles.css`, update `THIRD_PARTY_NOTICES.md` with exact versions and licenses, and re-run `npm run build` and `npm run assets:check`.

## Adding a New Animated Section

```html
<section appReveal [delay]="120" [y]="28">
  <h2>Section title</h2>
  <a class="button" appMagnetic routerLink="/catalogue">Explorer</a>
</section>
```

When `prefers-reduced-motion: reduce` is enabled, `[appReveal]` renders immediately visible, `[appParallax]` and `[appMagnetic]` do not attach listeners, and CSS disables all view/stepper animations.
