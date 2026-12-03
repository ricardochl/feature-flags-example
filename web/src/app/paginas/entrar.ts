import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Auth } from '../core/auth';
import { Flags } from '../core/flags';

/** Simula el login: elegir con qué organización entrar. */
@Component({
  selector: 'app-entrar',
  template: `
    <h2>Entrar como</h2>
    <p>Cada organización recibe flags distintos según las reglas del backend.</p>
    @for (o of organizaciones; track o.id) {
      <button (click)="entrar(o.id)" [disabled]="cargando()">{{ o.nombre }} ({{ o.id }})</button>
    }
    @if (error()) { <p class="error">{{ error() }}</p> }
  `,
})
export class Entrar {
  private readonly auth = inject(Auth);
  private readonly flags = inject(Flags);
  private readonly router = inject(Router);

  readonly cargando = signal(false);
  readonly error = signal('');
  readonly organizaciones = [
    { id: 5617, nombre: 'Restaurante El Fogón (piloto)' },
    { id: 4100, nombre: 'Pulpería La Esquina' },
    { id: 7001, nombre: 'Grupo Restaurantes, sucursal 1 (nivel 3)' },
  ];

  async entrar(org: number): Promise<void> {
    this.cargando.set(true);
    this.error.set('');
    try {
      await this.auth.entrarComo(org);
      await this.flags.cargar(); // una sola llamada trae todos los flags
      await this.router.navigateByUrl('/caja');
    } catch {
      this.error.set('No se pudo conectar con la API. ¿Está corriendo en el puerto 5080?');
    } finally {
      this.cargando.set(false);
    }
  }
}
