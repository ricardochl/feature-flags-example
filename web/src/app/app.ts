import { Component, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth';
import { Flags } from './core/flags';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <header>
      <strong>Ejemplo de feature flags</strong>
      @if (auth.autenticado()) { <button (click)="salir()">Salir</button> }
    </header>
    <main><router-outlet /></main>
  `,
  styles: `
    header { display: flex; justify-content: space-between; padding: 12px 16px; border-bottom: 1px solid #ddd; }
    main { padding: 16px; max-width: 720px; }
  `,
})
export class App {
  protected readonly auth = inject(Auth);
  private readonly flags = inject(Flags);
  private readonly router = inject(Router);

  salir(): void {
    this.auth.salir();
    this.flags.limpiar();
    void this.router.navigateByUrl('/');
  }
}
