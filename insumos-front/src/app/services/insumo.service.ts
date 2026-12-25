import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Insumo, InsumoRequest, Pagina } from '../models/insumo';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class InsumoService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/insumos`;

  listar(busca: string, pagina: number, tamanho: number): Observable<Pagina<Insumo>> {
    let params = new HttpParams().set('pagina', pagina).set('tamanho', tamanho);
    if (busca.trim()) {
      params = params.set('busca', busca.trim());
    }
    return this.http.get<Pagina<Insumo>>(this.apiUrl, { params });
  }

  criar(insumo: InsumoRequest): Observable<Insumo> {
    return this.http.post<Insumo>(this.apiUrl, insumo);
  }

  // A versão é a que a pessoa está vendo: se outra alterou antes, a API responde 412 e não grava.
  atualizar(id: number, versao: number, insumo: InsumoRequest): Observable<Insumo> {
    return this.http.put<Insumo>(`${this.apiUrl}/${id}`, insumo, { headers: this.seVersao(versao) });
  }

  excluir(id: number, versao: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`, { headers: this.seVersao(versao) });
  }

  private seVersao(versao: number): Record<string, string> {
    return { 'If-Match': `"${versao}"` };
  }
}
