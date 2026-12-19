import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';

import { EntrarComponent } from './entrar.component';
import { AuthService } from '../../services/auth.service';
import { environment } from '../../../environments/environment';

describe('EntrarComponent', () => {
  let tela: HTMLElement;
  let api: HttpTestingController;
  let router: Router;
  let detectar: () => void;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [EntrarComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(EntrarComponent);
    detectar = () => fixture.detectChanges();
    detectar();
    tela = fixture.nativeElement;
    api = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });

  afterEach(() => sessionStorage.clear());

  function preencher(usuario: string, senha: string): void {
    for (const [id, valor] of [['usuario', usuario], ['senha', senha]]) {
      const campo = tela.querySelector(`#${id}`) as HTMLInputElement;
      campo.value = valor;
      campo.dispatchEvent(new Event('input'));
    }
    (tela.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    detectar();
  }

  it('campos vazios mostram erro e não chamam a API', () => {
    preencher('', '');

    expect(tela.textContent).toContain('Informe o usuário.');
    expect(tela.textContent).toContain('Informe a senha.');
    api.expectNone(`${environment.apiUrl}/auth/login`);
  });

  it('login certo guarda a sessão e vai para os insumos', () => {
    preencher(' admin ', 'segredo');

    const req = api.expectOne(`${environment.apiUrl}/auth/login`);
    expect(req.request.body).toEqual({ usuario: 'admin', senha: 'segredo' });
    req.flush({ token: 't', usuario: 'admin', expiraEm: new Date(Date.now() + 60_000).toISOString() });

    expect(TestBed.inject(AuthService).usuario()).toBe('admin');
    expect(router.navigate).toHaveBeenCalledWith(['/']);
  });

  it('login errado avisa e limpa a senha', () => {
    preencher('admin', 'errada');

    api.expectOne(`${environment.apiUrl}/auth/login`).flush({ title: 'Usuário ou senha inválidos.' }, { status: 401, statusText: 'Unauthorized' });
    detectar();

    expect(tela.querySelector('[role="alert"]')?.textContent).toContain('Usuário ou senha inválidos.');
    expect((tela.querySelector('#senha') as HTMLInputElement).value).toBe('');
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('bloqueio por excesso de tentativas mostra a mensagem da API', () => {
    preencher('admin', 'errada');

    api.expectOne(`${environment.apiUrl}/auth/login`).flush(
      { title: 'Muitas requisições em pouco tempo. Aguarde um minuto e tente de novo.' },
      { status: 429, statusText: 'Too Many Requests' });
    detectar();

    expect(tela.querySelector('[role="alert"]')?.textContent).toContain('Aguarde um minuto');
  });
});
