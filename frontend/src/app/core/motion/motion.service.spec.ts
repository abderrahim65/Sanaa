import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { MotionService } from './motion.service';

describe('MotionService', () => {
  afterEach(() => vi.restoreAllMocks());

  it('disables cinematic and pointer effects when prefers-reduced-motion is reduce', () => {
    vi.stubGlobal('matchMedia', (query: string) => ({
      matches: query.includes('prefers-reduced-motion'),
      media: query,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
    }));

    TestBed.configureTestingModule({});
    const service = TestBed.inject(MotionService);

    expect(service.reduced()).toBe(true);
    expect(service.cinematic()).toBe(false);
    expect(service.pointerFx()).toBe(false);
  });
});
