# SANAA Frontend Cinematic Upgrade Brief for Codex

## Summary

Goal: transform the existing basic Angular frontend of SANAA into a fully animated, cinematic web application in the style of Higgsfield-style scroll showcases and the Claude / Anthropic marketing sites (smooth scroll, large typographic reveals, pinned scroll scenes, scroll-scrubbed image sequences, interactive 3D on product pages, fluid page transitions).

Hard constraints: 0 DH, every dependency free for commercial use, no CDN or SaaS at runtime, app must run offline after `npm ci`, and nothing in this brief may break the MVP scope (F01 to F12), the security rules, the "3D only after user action" rule, the `prefers-reduced-motion` rule, or the "essential pages work without WebGL" rule from the cahier des charges.

Stack added: GSAP + ScrollTrigger + SplitText (free for all uses since Webflow's acquisition), Lenis (MIT), native Angular `animate.enter` / `animate.leave`, Angular Router view transitions, CSS scroll-driven animations with JS fallback, `@google/model-viewer` (already chosen), Blender-rendered video and image sequences as static assets.

Key numbers: hero image sequence under 4 MB on desktop, GLB under 3 MB, 60 fps target on the demo laptop, first contentful paint under 1.5 s on localhost, Lighthouse accessibility 95 or more, zero paid or network-dependent runtime calls.

---

## 1. What "Higgsfield + Claude websites" means for this project

Interpret the reference aesthetic as a set of concrete techniques, not as a tool. Higgsfield is a paid AI video platform; SANAA does not use it. The look is reproduced with Blender renders and browser animation.

| Reference effect | What it really is | SANAA implementation (free) |
|---|---|---|
| Cinematic hero that "moves" as you scroll | Pre-rendered video frames scrubbed by scroll position on a canvas | Blender turntable of the side table exported as a WebP frame sequence, driven by GSAP ScrollTrigger `scrub` |
| Smooth, weighty scrolling | Scroll interpolation (lerp) over native scroll | Lenis, synced with GSAP ticker |
| Big headline words appearing line by line | Text split into lines/words and staggered | GSAP SplitText with `mask: "lines"` |
| Sections that stick while content changes | Pinned ScrollTrigger with a timeline | ScrollTrigger `pin: true`, `scrub: 1` |
| Soft, warm, editorial feel (Claude site) | Restrained palette, serif display font, generous whitespace, 150 to 400 ms eased micro-interactions | Design tokens in section 3 |
| Pages that morph instead of cutting | View Transitions API | Angular Router `withViewTransitions()` |
| Product that can be rotated | Real 3D model | `model-viewer` with GLB, loaded only after click |
| Film grain, vignette, light leaks | CSS overlays and blend modes | Pure CSS, SVG `feTurbulence` noise, no images |
| Magnetic buttons, custom cursor | Pointer-tracking transforms | Small Angular directives, disabled on touch and reduced motion |

---

## 2. Non-negotiables (read before writing code)

1. **Free only.** Every package must be MIT, Apache-2.0, OFL, BSD, or the GSAP Standard License. Record each one in `THIRD_PARTY_NOTICES.md` with version, origin and licence. No trial, freemium with watermark, or "free tier with API key" services.
2. **No runtime network dependency.** No Google Fonts CDN, no unpkg, no jsDelivr, no analytics, no remote images. Fonts are self-hosted from npm (`@fontsource/*`, OFL). Test R10 (restart without Internet) must still pass.
3. **Do not touch the backend, the API contracts, or the business rules.** This is a presentation-layer upgrade. The quote, acceptance, order and search flows keep their exact behaviour.
4. **3D loads only after a user action** (click "Explorer en 3D"). Never auto-load GLB on catalogue cards. One `model-viewer` instance active at a time.
5. **`prefers-reduced-motion: reduce` disables** smooth scroll, scrubbed sequences, pinning, auto-playing video, parallax, magnetic effects and the custom cursor. Content must remain fully readable and reachable with every animation off. Lenis exposes `respectReducedMotion` (default true); keep it on.
6. **Essential pages work without WebGL and without JS animation libraries loading** (catalogue, product sheet text, request form, messages, quote, order tracking, auth). Animations enhance; they never gate content.
7. **Keyboard navigation and focus order** must be unchanged or better. Pinned sections must not trap focus. Test R12 must pass.
8. **Budgets** in section 7 are acceptance criteria, not suggestions.
9. **French UI strings.** All visible copy stays in French. Keep the existing wording of labels, errors and the "Aperçu indicatif" disclaimer.
10. **Angular modern** (standalone components, signals, new control flow). No AngularJS 1.x patterns, no `@angular/animations` legacy module. Use `animate.enter` / `animate.leave` for DOM enter/leave animations.

---

## 3. Design system

Create `src/styles/tokens.css` and import it once in `styles.css`. All components consume tokens; no hard-coded colours or durations in components.

### 3.1 Colour palette (warm atelier, dark cinematic hero, light editorial body)

| Token | Value | Use |
|---|---|---|
| `--c-ink` | `#14110F` | Hero background, dark sections, primary text on light |
| `--c-ink-2` | `#231E1A` | Dark cards, nav on dark |
| `--c-paper` | `#F6F1EA` | Page background (light) |
| `--c-paper-2` | `#EDE5DA` | Alternate section background |
| `--c-wood` | `#B9834A` | Accent (oak), primary buttons |
| `--c-wood-2` | `#8C5A2B` | Hover accent, walnut |
| `--c-sand` | `#D9C7AD` | Borders, subtle fills |
| `--c-moss` | `#5B6B4E` | Success / "Prête" state |
| `--c-clay` | `#B4553D` | Error / "Annulée" state |
| `--c-text` | `#1C1814` | Body text on light |
| `--c-text-muted` | `#6B6158` | Secondary text |
| `--c-text-on-dark` | `#F3EDE4` | Text on dark sections |

### 3.2 Typography (self-hosted, OFL)

- Display: **Fraunces** (variable, optical size axis) via `@fontsource-variable/fraunces`. Used for H1, H2, hero numbers.
- Body and UI: **Inter** (variable) via `@fontsource-variable/inter`.
- Scale (fluid, `clamp`): `--fs-hero: clamp(2.8rem, 8vw, 7.5rem)`, `--fs-h2: clamp(2rem, 4.5vw, 3.75rem)`, `--fs-h3: clamp(1.4rem, 2.2vw, 2rem)`, `--fs-body: clamp(1rem, 1.1vw, 1.125rem)`, `--fs-small: 0.875rem`.
- Line heights: display 0.95, headings 1.1, body 1.55.
- Letter spacing: display `-0.02em`, uppercase eyebrows `0.14em`.

### 3.3 Motion tokens

| Token | Value | Use |
|---|---|---|
| `--d-fast` | `160ms` | Hover, focus, toggles |
| `--d-base` | `320ms` | Card reveals, menu open |
| `--d-slow` | `720ms` | Hero text reveal, page transition |
| `--e-out` | `cubic-bezier(0.22, 1, 0.36, 1)` | Entrances |
| `--e-in-out` | `cubic-bezier(0.65, 0, 0.35, 1)` | Movement between states |
| GSAP default ease | `"power3.out"` | All GSAP tweens unless specified |
| Lenis `lerp` | `0.09` | Smooth scroll weight |
| Stagger | `0.06s` words, `0.09s` lines, `0.08s` cards | SplitText and lists |

### 3.4 Surface and texture

- Grain overlay: fixed full-screen `<div class="grain">` using an inline SVG `feTurbulence` filter, `opacity: 0.06`, `mix-blend-mode: soft-light`, `pointer-events: none`. Hidden under reduced motion and on viewports under 768px (saves GPU).
- Vignette on dark sections: radial gradient from transparent to `rgba(0,0,0,0.45)`.
- Glass panels (nav, floating quote summary): `backdrop-filter: blur(14px)`, `background: rgba(246,241,234,0.72)`, 1px `--c-sand` border. Provide an opaque fallback with `@supports not (backdrop-filter: blur(1px))`.
- Radius: 20px for cards, 999px for pills, 8px for inputs.

---

## 4. Free stack and licences

| Package | Version policy | Licence | Role |
|---|---|---|---|
| `gsap` (core, ScrollTrigger, SplitText, Flip) | Latest 3.x, locked in `package-lock.json` | GSAP Standard License, free including former Club plugins, commercial use allowed | Timelines, scroll scrubbing, pinning, text splitting, layout morphs |
| `lenis` | Latest 1.x | MIT | Smooth scroll on top of native scroll |
| `@google/model-viewer` | Already in project | Apache-2.0 | GLB viewer |
| `@fontsource-variable/fraunces`, `@fontsource-variable/inter` | Latest | Font files OFL 1.1, package MIT | Self-hosted fonts |
| Angular `animate.enter` / `animate.leave`, Router `withViewTransitions` | Angular 20 or newer (current stable is 22.x) | MIT | Enter/leave and route transitions |
| CSS scroll-driven animations (`animation-timeline: view()`) | Native | n/a | Lightweight reveals where supported, with ScrollTrigger fallback |
| Blender | 4.x | GPL (tool only, outputs are yours) | Renders, turntables, GLB |
| `sharp` or `squoosh-cli` (dev dependency only) | Latest | Apache-2.0 / MIT | Convert PNG frames to WebP in the build script |

Do not add: ScrollSmoother (overlaps Lenis; choose one, we choose Lenis because it keeps native scroll and `position: sticky` working), Three.js (not needed for a single GLB), Lottie (no After Effects in the pipeline), any "AI 3D" or video generation API, any paid icon set (use open SVG icons such as Lucide, ISC licence).

---

## 5. Architecture to implement

### 5.1 Folder layout

```text
src/app/
  core/
    motion/
      motion.service.ts        # reduced-motion signal, device tier, enable flags
      scroll.service.ts        # Lenis instance, GSAP ticker sync, route reset
      gsap.ts                  # single place to register plugins
    directives/
      reveal.directive.ts      # appReveal: fade/translate on enter viewport
      split-text.directive.ts  # appSplitText: line/word reveal
      parallax.directive.ts    # appParallax: depth offset on scroll
      magnetic.directive.ts    # appMagnetic: pointer attraction on buttons
      pin-scene.directive.ts   # appPinScene: pinned section with timeline
  shared/
    cinematic/
      scroll-sequence.component.ts   # canvas image sequence scrubbed by scroll
      hero-video.component.ts        # Blender video, click to play, poster
      grain-overlay.component.ts
      cursor.component.ts
      section-heading.component.ts
    product-viewer.component.ts      # existing, keep behaviour, restyle
  pages/
    home/  catalogue/  product/  search/  request/  dossier/  quote/  order/  auth/  artisan/  admin/
public/
  models/*.glb
  images/posters/*.webp
  sequences/table/frame-0001.webp ... frame-0080.webp
  videos/table-hero.webm, table-hero.mp4
```

### 5.2 MotionService (the single switch)

```typescript
import { Injectable, signal, computed } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class MotionService {
  private readonly mq = window.matchMedia('(prefers-reduced-motion: reduce)');
  readonly reduced = signal(this.mq.matches);
  readonly isTouch = signal(window.matchMedia('(pointer: coarse)').matches);
  readonly lowTier = signal(
    (navigator.hardwareConcurrency ?? 8) <= 4 || (navigator as any).deviceMemory <= 4
  );
  // Scroll scrubbing, pinning, sequences
  readonly cinematic = computed(() => !this.reduced() && !this.lowTier());
  // Cursor, magnetic, hover parallax
  readonly pointerFx = computed(() => !this.reduced() && !this.isTouch());

  constructor() {
    this.mq.addEventListener('change', e => this.reduced.set(e.matches));
  }
}
```

Every directive and cinematic component checks `motion.cinematic()` or `motion.pointerFx()` before registering anything with GSAP. When false, the element is rendered in its final visible state with no listeners.

### 5.3 ScrollService (Lenis + GSAP)

```typescript
import { Injectable, inject, DestroyRef } from '@angular/core';
import { Router, NavigationEnd } from '@angular/router';
import Lenis from 'lenis';
import { gsap, ScrollTrigger } from '../motion/gsap';
import { MotionService } from './motion.service';

@Injectable({ providedIn: 'root' })
export class ScrollService {
  private lenis?: Lenis;
  private readonly motion = inject(MotionService);
  private readonly router = inject(Router);

  init(): void {
    if (this.lenis || this.motion.reduced()) return;
    this.lenis = new Lenis({ lerp: 0.09, smoothWheel: true, anchors: true, allowNestedScroll: true });
    this.lenis.on('scroll', ScrollTrigger.update);
    gsap.ticker.add(t => this.lenis?.raf(t * 1000));
    gsap.ticker.lagSmoothing(0);
    this.router.events.subscribe(e => {
      if (e instanceof NavigationEnd) {
        this.lenis?.reset();
        this.lenis?.scrollTo(0, { immediate: true });
        ScrollTrigger.refresh();
      }
    });
  }

  stop(): void { this.lenis?.stop(); }
  start(): void { this.lenis?.start(); }
}
```

Rules: call `init()` once in `AppComponent` inside `afterNextRender` (browser only). Modals and the `model-viewer` zone get `data-lenis-prevent` so wheel zoom on the 3D model is not hijacked. Import `lenis/dist/lenis.css`.

### 5.4 gsap.ts (single registration point)

```typescript
import { gsap } from 'gsap';
import { ScrollTrigger } from 'gsap/ScrollTrigger';
import { SplitText } from 'gsap/SplitText';
import { Flip } from 'gsap/Flip';

gsap.registerPlugin(ScrollTrigger, SplitText, Flip);
gsap.defaults({ ease: 'power3.out', duration: 0.72 });

export { gsap, ScrollTrigger, SplitText, Flip };
```

### 5.5 Directives (contracts)

| Directive | Inputs | Behaviour | Cleanup |
|---|---|---|---|
| `appReveal` | `delay`, `y` (default 32px), `once` (default true) | On viewport enter: opacity 0 to 1, translateY to 0. Uses CSS `animation-timeline: view()` when supported and `cinematic()` is false; otherwise ScrollTrigger | `ScrollTrigger.kill()` in `DestroyRef.onDestroy` |
| `appSplitText` | `type` ("lines" or "words"), `stagger` | SplitText with `mask: "lines"`, reveal from `yPercent: 110` to 0 on enter | `split.revert()` on destroy, re-split on `ResizeObserver` with 200 ms debounce |
| `appParallax` | `speed` (0.1 to 0.4) | translateY proportional to scroll progress, `scrub: true` | kill trigger |
| `appMagnetic` | `strength` (default 0.25) | On pointermove within 80px: translate toward pointer; on leave: elastic return (`elastic.out(1, 0.4)`) | remove listeners |
| `appPinScene` | `length` (viewport heights, default 2) | Pins host, exposes a `timeline` the child component fills, `scrub: 1`, `anticipatePin: 1` | kill trigger |

All directives are standalone, use `inject(ElementRef)`, and run `afterNextRender` to guarantee a browser environment.

### 5.6 ScrollSequenceComponent (the Higgsfield-style hero)

Contract:

```typescript
// Inputs
frames: number;            // e.g. 80
path: string;              // "/sequences/table/frame-"  -> frame-0001.webp
width: number; height: number;   // rendered frame size, e.g. 1280 x 720
poster: string;            // first frame as fallback
scrollLength: number;      // viewport heights to pin, e.g. 3
```

Behaviour:
1. Render `<img [src]="poster">` immediately (LCP element).
2. If `motion.cinematic()` is false or viewport width under 768px: stop here. The poster (or the hero video component with click to play) is the whole hero.
3. Otherwise, after `afterNextRender`, preload frames with `createImageBitmap` in batches of 10, show a thin progress bar (`role="progressbar"`), and only when 100% loaded swap in a `<canvas>`.
4. ScrollTrigger pins the section for `scrollLength` viewports, `scrub: 0.6`, maps progress 0 to 1 onto frame index, draws with `drawImage` using "cover" math, and redraws on resize.
5. Headline layers (`appSplitText`) and a caption fade in at progress 0.15, 0.5, 0.85 using the same timeline.
6. Always provide `alt` text on the poster and an `aria-hidden="true"` canvas; the headline is real DOM text.

Memory: 80 frames at 1280x720 as bitmaps is roughly 80 x 3.7 MB = ~295 MB of decoded memory on desktop. Cap at 80 frames. Free bitmaps on destroy with `bitmap.close()`.

### 5.7 Route transitions

In `app.config.ts`: `provideRouter(routes, withViewTransitions({ skipInitialTransition: true }))`. Add CSS:

```css
::view-transition-old(root) { animation: 260ms var(--e-in-out) both fade-out; }
::view-transition-new(root) { animation: 320ms var(--e-out) both fade-up; }
@keyframes fade-out { to { opacity: 0; } }
@keyframes fade-up { from { opacity: 0; transform: translateY(12px); } }
@media (prefers-reduced-motion: reduce) {
  ::view-transition-old(root), ::view-transition-new(root) { animation: none; }
}
```

Product card image to product page hero: give both `view-transition-name: product-{id}` so the image morphs across routes. Only one element per name may exist at a time.

### 5.8 Enter and leave inside pages

Use Angular `animate.enter="fade-up"` and `animate.leave="fade-down"` on list items, toasts, quote versions and message bubbles. Define the classes with `@starting-style` and transitions. Do not mix with the legacy `@angular/animations` module in the same component.

---

## 6. Page-by-page specification

Keep every existing route, guard and form. Add the layer described here.

### 6.1 Home (`/`)

| Section | Content | Motion |
|---|---|---|
| Nav | Logo "SANAA", links Catalogue, Rechercher, Mon dossier, Connexion | Glass bar, shrinks from 88px to 64px after 80px scroll (GSAP `toggleClass`), hides on scroll down and reveals on scroll up |
| Hero (dark) | H1 "Décrivez l'objet. L'atelier fait le reste." Sub: "Recherche sémantique, aperçu 3D et devis versionné pour le mobilier en bois sur mesure." CTA "Explorer le catalogue" and secondary "Décrire mon besoin" | ScrollSequenceComponent (table turntable, 80 frames, 3 viewports). Headline lines reveal with SplitText. On mobile or reduced motion: poster plus HeroVideoComponent with click to play |
| Manifesto | Three short lines in Fraunces, 1 line per viewport third | Each line opacity 0.25 to 1 as it crosses centre (scrub) |
| Featured references | 6 catalogue cards from `GET /api/products` | Horizontal pinned scroll on desktop (cards move x from 0 to -(trackWidth - vw)); plain vertical grid under 1024px |
| How it works | 4 steps: Décrire, Comparer, Valider le devis, Suivre la fabrication | Sticky left title, right steps reveal with stagger; step number counts up with `gsap.to` snap |
| 3D teaser | Poster of the stool with button "Explorer en 3D" | Opens ProductViewer in a dialog; never auto-loads GLB |
| Honesty strip | "Aperçu indicatif. Les dimensions et finitions du devis font référence." | Static |
| Footer | Links, mention "Projet pédagogique, données fictives" | Reveal |

### 6.2 Catalogue (`/catalogue`)

- Filter bar (catégorie, matière, dimensions) as glass sticky bar under the nav.
- Cards: poster image with `aspect-ratio: 4/5`, name, category, indicative dimensions. Hover on pointer devices: image scale 1.04 over `--d-base`, caption slides up 8px. `appReveal` with 0.08 s stagger per row.
- Filter change: use GSAP `Flip` to animate card reordering (`Flip.from(state, { duration: 0.5, stagger: 0.03, absolute: true })`).
- Empty state when no product matches the filters: illustrated message, no animation gating.

### 6.3 Search (`/recherche`)

- Large input (Fraunces, `--fs-h3`) with placeholder "une petite table pour un salon étroit, en bois clair…".
- On submit: results list animates in with stagger; each result shows a similarity bar labelled "Proximité" and never the word "probabilité". Score text remains in the DOM for screen readers.
- Degraded mode banner (when backend reports fallback text search) slides in with `animate.enter`, non-blocking, dismissible.
- "Utile / Pas utile" feedback chips post to `/api/search-feedback`; chip pulses once on success.

### 6.4 Product sheet (`/produit/:id`)

- Hero: poster image with `view-transition-name` from the card, title and category eyebrow reveal.
- ProductViewer: keep the existing component logic (click to open, error fallback, "Revenir à l'image"). Restyle: `model-viewer` fades in over 400 ms once `load` fires, soft shadow, `exposure="1"`, `camera-orbit` entry animation via `interpolation-decay="200"`. Wrapper has `data-lenis-prevent`.
- Specs panel: dimensions, matière, finition, contraintes as a two-column definition list with `appReveal`.
- Sticky CTA on desktop: "Demander un devis à partir de cette référence" leads to the request form pre-filled with `productId`.

### 6.5 Request form (`/demande/nouvelle`)

- Keep all fields and deterministic validation. Present as 4 steps: Objet, Dimensions, Finition et quantité, Date et description. Progress rail on the left with the current step highlighted.
- Step change: outgoing panel `animate.leave="slide-out-left"`, incoming `animate.enter="slide-in-right"` (260 ms). Focus moves to the first field of the new step.
- Validation errors appear with a 160 ms fade; never a shake animation (motion sickness and reduced-motion issues).
- Review step shows a summary card; submit button has `appMagnetic`.

### 6.6 Dossier and messages (`/dossiers/:id`)

- Two-column layout: timeline of the request on the left (statuses), messages on the right.
- New messages use `animate.enter="fade-up"`. Messages rendered as plain text only (no HTML).
- Status timeline nodes fill with `--c-wood` using a scrubbed line draw (SVG `stroke-dashoffset`) when the section enters.

### 6.7 Quote (`/devis/:id`)

- Version switcher as pills: V1, V2, V3. Switching animates the line table with `Flip` and highlights changed amounts for 800 ms.
- Expired or replaced versions show a stamped overlay "Expiré" or "Remplacé" with a 200 ms rotate-in; the accept button is disabled, not hidden.
- Accept: button enters loading state, disables immediately (prevents double submit, test R05), success panel reveals with a short confetti-free checkmark draw (SVG path, 600 ms).

### 6.8 Order tracking (`/commandes/:id`)

- Horizontal stepper: Confirmée, En préparation, En fabrication, Prête, Remise. Reached steps draw in with a 400 ms line animation; current step has a slow breathing ring (2 s loop, off under reduced motion).
- History list below with `appReveal`.

### 6.9 Auth, artisan workspace, admin AI status

- Auth: centred glass card on a dark blurred poster, inputs with floating labels, no decorative animation beyond `animate.enter` on the card.
- Artisan workspace: table views keep Angular Material; add row hover and `animate.enter` on new rows only.
- Admin AI status: metric cards (version active, Recall@5, nDCG@5, p95) count up on first view; a small sparkline for latency drawn with SVG. Rollback action shows a confirm dialog.

---

## 7. Asset pipeline (Blender, all free)

### 7.1 Hero image sequence

1. Open `table-appoint.blend`. Parent the table to an Empty, keyframe Z rotation 0 to 360 degrees over 80 frames, linear interpolation, so frame 80 continues seamlessly into frame 1.
2. Camera: 50 mm, slight downward tilt (about 12 degrees), subject centred with 15% headroom.
3. Lighting: two area lights (key 4x4 m at 45 degrees, fill 6x6 m opposite at 30% power), dark grey backdrop `#1A1613` to match `--c-ink`.
4. Render Eevee, 1280x720, 64 samples, PNG. Expected render time on the RTX 5050: a few minutes, not guaranteed.
5. Convert with the script `tools/sequence-to-webp.mjs` (sharp, quality 72, effort 6): target 40 to 50 KB per frame, 80 frames, under 4 MB total. If over budget, reduce to 1024x576 before lowering quality below 65.
6. Also export frame 1 as `images/posters/table-hero.webp` (the LCP image) and a 1920 wide version for the home hero poster only.

### 7.2 Hero video (mobile and reduced-motion fallback)

- Same scene, 4 s at 30 fps, 1280x720. Export WebM (VP9) and MP4 (H.264). Budget: under 2.5 MB each. Attributes: `muted playsinline preload="none" poster="..."`, play only on click, loop allowed.

### 7.3 GLB models

- Three references (table d'appoint, étagère, tabouret). Under 3 MB each, 10k to 30k triangles, 1024x1024 textures maximum, Principled BSDF with flat colour or OFL/CC0 wood textures only (record source in `THIRD_PARTY_NOTICES.md`).
- Posters 1600x1200 WebP, under 150 KB.

### 7.4 Build script

`npm run assets:check` fails the build if any sequence exceeds 4 MB, any GLB exceeds 3 MB, any poster exceeds 150 KB, or any `<link href="http` / `<script src="http` appears in `index.html`.

---

## 8. Performance and accessibility budgets

| Metric | Budget | How to measure |
|---|---|---|
| Initial JS (gzip) excluding lazy chunks | under 350 KB | `ng build --stats-json`, bundle analyzer |
| GSAP + Lenis chunk | lazy-loaded, under 90 KB gzip | separate chunk imported by `ScrollService.init()` |
| LCP on localhost, home | under 1.5 s | Lighthouse desktop |
| Frame rate during scrub | 55 fps or more on the demo laptop | Chrome Performance panel, 10 s scroll recording |
| Hero sequence | 80 frames, under 4 MB, desktop only | `assets:check` |
| Layout shift | CLS under 0.05 | Lighthouse; all images have width/height |
| Accessibility | Lighthouse 95 or more, zero axe critical issues | Playwright + `@axe-core/playwright` |
| Reduced motion | zero ScrollTriggers created, Lenis not started | unit test on `MotionService` and e2e with emulated media |
| Keyboard | every interactive element reachable, visible focus ring (`outline: 2px solid var(--c-wood)`, offset 3px) | Playwright keyboard walk on request flow |
| Offline | app loads and all pages work with network disabled after first install | Playwright `context.setOffline(true)` |

Additional rules: `will-change` only on elements currently animating, removed after. Animate only `transform` and `opacity` (plus `clip-path` for masks). Never animate `top`, `left`, `width`, `height`, `box-shadow` on scroll. Respect `content-visibility: auto` for below-the-fold sections that are not pinned.

---

## 9. Implementation plan (one PR per phase)

| Phase | Deliverable | Acceptance |
|---|---|---|
| 0. Foundation | Tokens, fonts, grain, focus styles, `MotionService`, `THIRD_PARTY_NOTICES.md` entries | App looks restyled with zero JS animation; Lighthouse a11y 95+ |
| 1. Scroll engine | `ScrollService`, `gsap.ts`, lazy chunk, `appReveal`, `appSplitText`, reduced-motion short-circuit | Catalogue and product pages reveal; reduced motion yields no triggers |
| 2. Route transitions | `withViewTransitions`, card-to-product morph, `animate.enter/leave` on lists | Navigation morphs; no double `view-transition-name` warnings |
| 3. Home cinematic | `ScrollSequenceComponent`, `HeroVideoComponent`, manifesto, pinned horizontal references, steps | Scrub at 55 fps or more; mobile gets video; budgets pass |
| 4. Flows polish | Request steps, quote versions with Flip, order stepper, dossier timeline | Tests R04, R05, R06, R07, R12 still pass |
| 5. Pointer effects | `appMagnetic`, custom cursor, hover parallax on cards | Disabled on touch and reduced motion; no focus regressions |
| 6. Hardening | `assets:check`, offline e2e, bundle budgets in `angular.json`, docs in `docs/frontend-motion.md` | CI green; demo rehearsal recorded |

Estimated effort for Member C with Codex assistance: phases 0 to 3 in about two weeks of the planned frontend time, phases 4 to 6 in one more week. Labelled estimate, adjust after phase 1.

---

## 10. Tests to add

```typescript
// e2e/motion.spec.ts (Playwright)
import { test, expect } from '@playwright/test';

test('reduced motion disables cinematic layer', async ({ browser }) => {
  const ctx = await browser.newContext({ reducedMotion: 'reduce' });
  const page = await ctx.newPage();
  await page.goto('/');
  await expect(page.locator('canvas.sequence')).toHaveCount(0);
  await expect(page.locator('html')).not.toHaveClass(/lenis/);
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
});

test('3D loads only after click', async ({ page }) => {
  await page.goto('/produit/demo-table-01');
  await expect(page.locator('model-viewer')).toHaveCount(0);
  await page.getByRole('button', { name: 'Explorer en 3D' }).click();
  await expect(page.locator('model-viewer')).toHaveCount(1);
});

test('works offline after first load', async ({ page, context }) => {
  await page.goto('/catalogue');
  await context.setOffline(true);
  await page.getByRole('link', { name: /Rechercher/ }).click();
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
});

test('no external network requests', async ({ page }) => {
  const external: string[] = [];
  page.on('request', r => { if (!r.url().startsWith('http://localhost')) external.push(r.url()); });
  await page.goto('/');
  await page.mouse.wheel(0, 4000);
  expect(external).toEqual([]);
});
```

Unit tests: `MotionService` toggles `cinematic()` with a mocked `matchMedia`; `appReveal` renders final state synchronously when `cinematic()` is false; `ScrollSequenceComponent` frees bitmaps on destroy.

---

## 11. Things Codex must not do

- Do not install Three.js, React, Framer Motion, Lottie, Spline, or any paid or account-gated SDK.
- Do not load fonts, scripts, styles or images from any external URL.
- Do not auto-play the hero video or auto-load any GLB.
- Do not animate layout properties on scroll.
- Do not remove or rename existing French labels, routes, form fields or the "Aperçu indicatif" note.
- Do not change the ProductViewer fallback logic (poster shown on error, "Revenir à l'image").
- Do not call any AI generation service for 3D or video.
- Do not add a cookie banner, analytics, or tracking.
- Do not use `@angular/animations` legacy triggers in new code.
- Do not bypass `MotionService` checks "just for the demo".

---

## 12. Definition of done

- [ ] All phases merged, CI green, `npm ci && npm run build && npm run e2e` passes offline after first dependency install.
- [ ] `THIRD_PARTY_NOTICES.md` lists gsap, lenis, model-viewer, fontsource packages, icon set, any texture sources, with versions and licences.
- [ ] Home hero scrubs at 55 fps or more on the ASUS TUF F16; mobile viewport shows poster plus click-to-play video.
- [ ] Reduced-motion run: no Lenis, no ScrollTrigger, no canvas, no cursor; every page readable.
- [ ] Tests R08, R10, R12 pass; R04 to R07 unchanged.
- [ ] Lighthouse (desktop, localhost): Performance 90+, Accessibility 95+, Best Practices 95+.
- [ ] `docs/frontend-motion.md` explains how to add a new animated section in under 20 lines and how to regenerate the Blender sequence.
- [ ] Eight-minute demo rehearsed with the new frontend; backup video re-recorded.

---

## Sources

- [1] GSAP official AI skills repository: GSAP and all plugins are free, including commercial use, after Webflow's acquisition; no Club membership or private registry required.
- [20] GSAP Standard License (effective 30 April 2025): commercial use at no charge, former members-only plugins such as SplitText included; AI-generated code explicitly permitted.
- [18] Lenis repository: MIT, dependency-free, runs on native scroll, `respectReducedMotion` default true, documented GSAP ScrollTrigger sync snippet.
- [19] Angular documentation: `animate.enter` / `animate.leave` compiler-supported API, works with GSAP via event bindings, not compatible with legacy animations inside the same component.
- [5] angular.dev currently built at v22.3, confirming Angular 20+ APIs used here are in stable releases.