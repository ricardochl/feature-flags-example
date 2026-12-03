import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Solo se puede abrir si el flag chat_ia está encendido (ver app.routes.ts). */
@Component({
  selector: 'app-chat',
  imports: [RouterLink],
  template: `
    <h2>Chat con IA</h2>
    <p>Solo se puede abrir si el flag chat_ia está encendido para tu organización.</p>
    <a routerLink="/caja">Volver</a>
  `,
})
export class Chat {}
