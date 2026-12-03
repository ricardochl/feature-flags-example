import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { API_URL } from '../core/api';
import { Flags } from '../core/flags';
import { SiFlag } from '../core/si-flag';

@Component({
  selector: 'app-caja',
  imports: [SiFlag, RouterLink, JsonPipe],
  template: `
    @let c = flags.contexto();
    @if (c) {
      <h2>{{ c.nombre }}</h2>
      <p>Organización {{ c.organizacion }} · nivel {{ c.nivel }} · plan {{ c.plan }}</p>

      <!-- La pantalla cambia según el flag... -->
      <button *siFlag="'nuevo_cierre_caja'" class="nuevo" (click)="cerrar()">Cerrar caja (nuevo)</button>
      @if (!flags.activo('nuevo_cierre_caja')) {
        <button (click)="cerrar()">Cerrar caja</button>
      }

      <!-- ...y una ruta completa puede estar detrás de otro flag. -->
      <a *siFlag="'chat_ia'" routerLink="/chat">Abrir chat con IA</a>

      @if (respuesta()) { <p><strong>API:</strong> {{ respuesta() }}</p> }

      <h3>Flags recibidos en /me/contexto</h3>
      <pre>{{ c.flags | json }}</pre>
      <button (click)="flags.cargar()">Volver a pedir /me/contexto</button>
    }
  `,
  styles: `.nuevo { background: #2f6fb3; color: white; }`,
})
export class Caja {
  protected readonly flags = inject(Flags);
  private readonly http = inject(HttpClient);
  readonly respuesta = signal('');

  async cerrar(): Promise<void> {
    // El backend decide de nuevo con el mismo flag; el botón solo es la cara visible.
    const r = await firstValueFrom(this.http.post<{ mensaje: string }>(`${API_URL}/caja/cerrar`, {}));
    this.respuesta.set(r.mensaje);
  }
}
