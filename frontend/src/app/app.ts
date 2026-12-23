import { Component, afterNextRender, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { ScrollService } from './core/motion/scroll.service';
import { AuthApiService } from './core/services/auth-api.service';
import { CursorComponent } from './shared/cinematic/cursor.component';

@Component({
  imports: [CursorComponent, RouterLink, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  readonly auth = inject(AuthApiService);
  readonly scroll = inject(ScrollService);
  readonly logoutError = signal('');

  constructor() {
    afterNextRender(() => this.scroll.init());
  }

  logout(): void {
    this.logoutError.set('');
    this.auth.logout().subscribe({
      error: () => this.logoutError.set('La déconnexion a échoué. Réessayez.'),
    });
  }
}
