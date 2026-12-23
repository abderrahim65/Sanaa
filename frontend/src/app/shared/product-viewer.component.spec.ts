import { TestBed } from '@angular/core/testing';
import { ProductViewerComponent } from './product-viewer.component';

describe('ProductViewerComponent', () => {
  it('does not mount model-viewer until user clicks Explorer en 3D', async () => {
    await TestBed.configureTestingModule({
      imports: [ProductViewerComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(ProductViewerComponent);
    fixture.componentRef.setInput('src', '/models/table-appoint.glb');
    fixture.componentRef.setInput('poster', '/images/table-appoint.webp');
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('model-viewer')).toBeNull();
    expect(el.querySelector('img')).not.toBeNull();

    const button = Array.from(el.querySelectorAll('button')).find((b) =>
      b.textContent?.includes('Explorer en 3D'),
    );
    expect(button).toBeDefined();
    button?.click();
    fixture.detectChanges();

    expect(el.querySelector('model-viewer')).not.toBeNull();
  });
});
