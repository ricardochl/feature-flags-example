import { HttpClient, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_URL } from './api';

/**
 * Sesión del usuario. En el ejemplo el token se pide a /dev/token
 * (solo existe en Development); en una app real sale del login.
 */
@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly http = inject(HttpClient);
  private readonly _token = signal<string | null>(null);

  readonly token = this._token.asReadonly();
  readonly autenticado = computed(() => this._token() !== null);

  async entrarComo(organizacion: number): Promise<void> {
    const r = await firstValueFrom(
      this.http.get<{ token: string }>(`${API_URL}/dev/token`, { params: { org: organizacion } }),
    );
    this._token.set(r.token);
  }

  salir(): void {
    this._token.set(null);
  }
}

/** Agrega el token a cada llamada. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(Auth).token();
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};
