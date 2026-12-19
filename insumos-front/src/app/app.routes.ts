import { Routes } from '@angular/router';
import { EntrarComponent } from './pages/entrar/entrar.component';
import { InsumosComponent } from './pages/insumos/insumos.component';
import { exigeLogin } from './services/exige-login.guard';

export const routes: Routes = [
  { path: 'entrar', component: EntrarComponent, title: 'Entrar · Ordens de Produção' },
  { path: '', component: InsumosComponent, canActivate: [exigeLogin], title: 'Insumos · Ordens de Produção' },
  { path: '**', redirectTo: '' },
];
