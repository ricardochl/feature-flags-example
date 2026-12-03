import { CanMatchFn } from '@angular/router';
import { Directive, TemplateRef, ViewContainerRef, effect, inject, input } from '@angular/core';
import { Flags } from './flags';

/**
 * Muestra el bloque solo si el flag está encendido:
 *   <button *siFlag="'nuevo_cierre_caja'">Cierre nuevo</button>
 * Se actualiza sola cuando llegan flags nuevos (signals).
 */
@Directive({ selector: '[siFlag]' })
export class SiFlag {
  readonly siFlag = input.required<string>();

  private readonly flags = inject(Flags);
  private readonly plantilla = inject(TemplateRef<unknown>);
  private readonly contenedor = inject(ViewContainerRef);
  private visible = false;

  constructor() {
    effect(() => {
      const mostrar = this.flags.activo(this.siFlag());
      if (mostrar && !this.visible) this.contenedor.createEmbeddedView(this.plantilla);
      if (!mostrar && this.visible) this.contenedor.clear();
      this.visible = mostrar;
    });
  }
}

/** Bloquea una ruta completa si el flag está apagado: canMatch: [flag('chat_ia')] */
export const flag =
  (clave: string): CanMatchFn =>
  () =>
    inject(Flags).activo(clave);
