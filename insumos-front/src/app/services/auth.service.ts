import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Sessao {
  token: string;
  usuario: string;
  expiraEm: string;
}

// sessionStorage: a sessão sobrevive ao F5, mas some ao fechar a aba.
const CHAVE = 'sessao';

function expirou(sessao: Sessao): boolean {
  return !(Date.parse(sessao.expiraEm) > Date.now());
}

function lerSessaoSalva(): Sessao | null {
  try {
    const sessao = JSON.parse(sessionStorage.getItem(CHAVE) ?? 'null') as Sessao | null;
    if (sessao?.token && sessao.usuario && !expirou(sessao)) {
      return sessao;
    }
  } catch {
    // Valor corrompido: trata como sem sessão.
  }
  sessionStorage.removeItem(CHAVE);
  return null;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly sessao = signal<Sessao | null>(lerSessaoSalva());

  readonly usuario = computed(() => this.sessao()?.usuario ?? null);

  // Devolve o token só enquanto ele vale; expirado, encerra a sessão.
  token(): string | null {
    const sessao = this.sessao();
    if (!sessao) return null;
    if (expirou(sessao)) {
      this.sair();
      return null;
    }
    return sessao.token;
  }

  entrar(usuario: string, senha: string): Observable<Sessao> {
    return this.http.post<Sessao>(`${environment.apiUrl}/auth/login`, { usuario, senha }).pipe(
      tap((sessao) => {
        sessionStorage.setItem(CHAVE, JSON.stringify(sessao));
        this.sessao.set(sessao);
      })
    );
  }

  sair(): void {
    sessionStorage.removeItem(CHAVE);
    this.sessao.set(null);
  }
}
