import { DOCUMENT } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_URL } from './api';

/** Lo que devuelve GET /me/contexto. */
export interface Contexto {
  organizacion: number;
  nombre: string;
  nivel: number;
  plan: string;
  flags: Record<string, boolean>;
}

/** Cada cuánto se vuelve a pedir /me/contexto mientras la app está abierta. */
const REFRESCO_MS = 5 * 60 * 1000;

/**
 * Flags del frontend. El frontend NO evalúa reglas ni habla con PostHog:
 * solo guarda el resultado que el backend calculó para la organización del token.
 */
@Injectable({ providedIn: 'root' })
export class Flags implements OnDestroy {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private readonly _contexto = signal<Contexto | null>(null);
  private temporizador?: ReturnType<typeof setInterval>;

  readonly contexto = this._contexto.asReadonly();
  readonly flags = computed(() => this._contexto()?.flags ?? {});

  private readonly alVolver = () => {
    if (this.document.visibilityState === 'visible' && this._contexto()) void this.cargar();
  };

  constructor() {
    // Al volver a primer plano (POS que estuvo minimizado) se refrescan los flags.
    this.document.addEventListener('visibilitychange', this.alVolver);
  }

  /** Se llama al iniciar sesión y al cambiar de organización. */
  async cargar(): Promise<void> {
    this._contexto.set(await firstValueFrom(this.http.get<Contexto>(`${API_URL}/me/contexto`)));
    clearInterval(this.temporizador);
    this.temporizador = setInterval(() => void this.cargar(), REFRESCO_MS);
  }

  /** true solo si el backend dijo true. Un flag desconocido cuenta como apagado. */
  activo(clave: string): boolean {
    return this.flags()[clave] === true;
  }

  limpiar(): void {
    clearInterval(this.temporizador);
    this._contexto.set(null);
  }

  ngOnDestroy(): void {
    clearInterval(this.temporizador);
    this.document.removeEventListener('visibilitychange', this.alVolver);
  }
}
