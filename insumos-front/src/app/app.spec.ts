import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router } from '@angular/router';

import { AppComponent } from './app';
import { appConfig } from './app.config';

function salvarSessao(minutosRestantes: number): void {
  sessionStorage.setItem('sessao', JSON.stringify({
    token: 'token-de-teste',
    usuario: 'admin',
    expiraEm: new Date(Date.now() + minutosRestantes * 60_000).toISOString(),
  }));
}

async function abrir(url: string) {
  TestBed.configureTestingModule({
    imports: [AppComponent],
    providers: [...appConfig.providers, provideHttpClientTesting()],
  });
  const fixture = TestBed.createComponent(AppComponent);
  await TestBed.inject(Router).navigateByUrl(url);
  fixture.detectChanges();
  await fixture.whenStable();
  fixture.detectChanges();
  return { tela: fixture.nativeElement as HTMLElement, fixture };
}

describe('AppComponent', () => {
  afterEach(() => sessionStorage.clear());

  it('sem sessão manda para a tela de entrada e não mostra o menu', async () => {
    const { tela } = await abrir('/');

    expect(TestBed.inject(Router).url).toBe('/entrar');
    expect(tela.querySelector('h1')?.textContent).toContain('Entrar');
    expect(tela.querySelector('.topo__nav')).toBeNull();
    TestBed.inject(HttpTestingController).expectNone(() => true);
  });

  it('com sessão válida mostra os insumos, o usuário e envia o token', async () => {
    salvarSessao(30);

    const { tela } = await abrir('/');

    expect(tela.querySelector('h1')?.textContent).toContain('Insumos');
    expect(tela.querySelector('.topo__usuario')?.textContent).toContain('admin');
    const req = TestBed.inject(HttpTestingController).expectOne((r) => r.url.endsWith('/insumos'));
    expect(req.request.headers.get('Authorization')).toBe('Bearer token-de-teste');
  });

  it('sessão vencida é descartada', async () => {
    salvarSessao(-1);

    await abrir('/');

    expect(TestBed.inject(Router).url).toBe('/entrar');
    expect(sessionStorage.getItem('sessao')).toBeNull();
  });

  it('Sair encerra a sessão e volta para a entrada', async () => {
    salvarSessao(30);
    const { tela, fixture } = await abrir('/');
    TestBed.inject(HttpTestingController).expectOne((r) => r.url.endsWith('/insumos'));

    (tela.querySelector('.topo__sair') as HTMLButtonElement).click();
    await fixture.whenStable();

    expect(sessionStorage.getItem('sessao')).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/entrar');
  });
});
