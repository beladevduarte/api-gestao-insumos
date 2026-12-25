import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { InsumoService } from './insumo.service';
import { environment } from '../../environments/environment';

describe('InsumoService', () => {
  const url = `${environment.apiUrl}/insumos`;
  let service: InsumoService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(InsumoService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lista com página, tamanho e busca na query string', () => {
    service.listar('  farinha ', 2, 20).subscribe((pagina) => {
      expect(pagina.total).toBe(21);
    });

    const req = http.expectOne((r) => r.url === url);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('pagina')).toBe('2');
    expect(req.request.params.get('tamanho')).toBe('20');
    expect(req.request.params.get('busca')).toBe('farinha');
    req.flush({ itens: [], total: 21, pagina: 2, tamanho: 20 });
  });

  it('não envia busca vazia', () => {
    service.listar('   ', 1, 10).subscribe();

    const req = http.expectOne((r) => r.url === url);
    expect(req.request.params.has('busca')).toBe(false);
    req.flush({ itens: [], total: 0, pagina: 1, tamanho: 10 });
  });

  it('cria com POST sem id no corpo', () => {
    const dados = { nome: 'Sal', unidadeMedida: 'Kg', custo: 2 };
    service.criar(dados).subscribe();

    const req = http.expectOne(url);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(dados);
    req.flush({ id: 1, ...dados });
  });

  it('atualiza com PUT no id do insumo', () => {
    service.atualizar(7, 3, { nome: 'Sal', unidadeMedida: 'g', custo: 1 }).subscribe();

    const req = http.expectOne(`${url}/7`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.headers.get('If-Match')).toBe('"3"');
    req.flush({ id: 7, nome: 'Sal', unidadeMedida: 'g', custo: 1 });
  });

  it('exclui com DELETE no id do insumo', () => {
    service.excluir(7, 3).subscribe();

    const req = http.expectOne(`${url}/7`);
    expect(req.request.method).toBe('DELETE');
    expect(req.request.headers.get('If-Match')).toBe('"3"');
    req.flush(null, { status: 204, statusText: 'No Content' });
  });
});
