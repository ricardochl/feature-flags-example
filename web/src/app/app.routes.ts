import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { Auth } from './core/auth';
import { flag } from './core/si-flag';
import { Caja } from './paginas/caja';
import { Chat } from './paginas/chat';
import { Entrar } from './paginas/entrar';

const conSesion = () => inject(Auth).autenticado();

export const routes: Routes = [
  { path: '', component: Entrar },
  { path: 'caja', component: Caja, canMatch: [conSesion] },
  { path: 'chat', component: Chat, canMatch: [conSesion, flag('chat_ia')] },
  { path: '**', redirectTo: '' },
];
