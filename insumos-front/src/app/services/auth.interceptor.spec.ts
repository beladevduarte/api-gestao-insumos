import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';

import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';
import { environment } from '../../environments/environment';

describe('authInterceptor', () => {
  let http: HttpClient;
  let api: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    sessionStorage.setItem('sessao', JSON.stringify({
      token: 'abc',
      usuario: 'admin',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
    }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => sessionStorage.clear());

  it('envia o token para a API', () => {
    http.get(`${environment.apiUrl}/insumos`).subscribe();

    expect(api.expectOne(`${environment.apiUrl}/insumos`).request.headers.get('Authorization')).toBe('Bearer abc');
  });

  it('não envia o token para outros endereços', () => {
    http.get('https://outro-site.example/dados').subscribe();

    expect(api.expectOne('https://outro-site.example/dados').request.headers.has('Authorization')).toBe(false);
  });

  it('401 da API encerra a sessão e leva para a entrada', () => {
    http.post(`${environment.apiUrl}/insumos`, {}).subscribe({ error: () => {} });

    api.expectOne(`${environment.apiUrl}/insumos`).flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(AuthService).usuario()).toBeNull();
    expect(router.navigate).toHaveBeenCalledWith(['/entrar'], { queryParams: { expirou: 1 } });
  });

  it('401 do próprio login não redireciona', () => {
    http.post(`${environment.apiUrl}/auth/login`, {}).subscribe({ error: () => {} });

    api.expectOne(`${environment.apiUrl}/auth/login`).flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(router.navigate).not.toHaveBeenCalled();
  });
});
