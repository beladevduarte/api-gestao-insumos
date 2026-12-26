import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';

import { InsumosComponent } from './insumos.component';
import { appConfig } from '../../app.config';
import { Insumo } from '../../models/insumo';

describe('InsumosComponent', () => {
  let fixture: ComponentFixture<InsumosComponent>;
  let component: InsumosComponent;
  let http: HttpTestingController;

  const farinha: Insumo = { id: 1, nome: 'Farinha', unidadeMedida: 'Kg', custo: 1234.56, versao: 4 };
  const sal: Insumo = { id: 2, nome: 'Sal', unidadeMedida: 'Kg', custo: 2.1, versao: 1 };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [InsumosComponent],
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(InsumosComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.useRealTimers();
    http.verify();
  });

  // Texto da tela com espaços normalizados (a moeda usa espaço não separável).
  const texto = () => (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');

  const esperarLista = (): TestRequest =>
    http.expectOne((r) => r.method === 'GET' && r.url.endsWith('/insumos'));

  function responderLista(itens: Insumo[], total = itens.length) {
    esperarLista().flush({ itens, total, pagina: 1, tamanho: 10 });
    fixture.detectChanges();
  }

  function preencher(nome: string, unidade: string, custo: string) {
    component.form.setValue({ nome, unidadeMedida: unidade, custo });
  }

  function clicarSalvar() {
    (fixture.nativeElement.querySelector('button[type=submit]') as HTMLButtonElement).click();
    fixture.detectChanges();
  }

  it('carrega a lista ao abrir, sem clique, e mostra o custo em reais', () => {
    expect(texto()).toContain('Carregando insumos');

    responderLista([farinha, sal]);

    expect(texto()).toContain('Farinha');
    expect(texto()).toContain('R$ 1.234,56');
    expect(texto()).toContain('R$ 2,10');
    expect(texto()).toContain('1–2 de 2');
  });

  it('mostra mensagem de lista vazia', () => {
    responderLista([]);

    expect(texto()).toContain('Nenhum insumo cadastrado ainda');
  });

  it('mostra erro da API e permite tentar de novo', () => {
    esperarLista().flush(null, { status: 500, statusText: 'Erro' });
    fixture.detectChanges();
    expect(texto()).toContain('Não foi possível carregar os insumos');

    (fixture.nativeElement.querySelector('.estado--erro button') as HTMLButtonElement).click();
    responderLista([sal]);

    expect(texto()).toContain('Sal');
  });

  it('valida os campos na tela antes de chamar a API', () => {
    responderLista([]);

    clicarSalvar();

    expect(texto()).toContain('Informe o nome do insumo.');
    expect(texto()).toContain('Escolha a unidade de medida.');
    expect(texto()).toContain('Informe o custo.');
    http.expectNone((r) => r.method === 'POST');
  });

  it('envia o cadastro normalizado, desabilita o botão e recarrega a lista', () => {
    responderLista([]);
    preencher('  Açúcar   mascavo ', 'Kg', '1.234,56');

    clicarSalvar();

    const post = http.expectOne((r) => r.method === 'POST');
    expect(post.request.body).toEqual({ nome: 'Açúcar mascavo', unidadeMedida: 'Kg', custo: 1234.56 });
    const botao = fixture.nativeElement.querySelector('button[type=submit]') as HTMLButtonElement;
    expect(botao.disabled).toBe(true);
    expect(botao.textContent).toContain('Salvando');

    post.flush({ id: 3, nome: 'Açúcar mascavo', unidadeMedida: 'Kg', custo: 1234.56 });
    fixture.detectChanges();
    expect(texto()).toContain('"Açúcar mascavo" cadastrado.');
    expect(botao.disabled).toBe(false);
    responderLista([{ id: 3, nome: 'Açúcar mascavo', unidadeMedida: 'Kg', custo: 1234.56, versao: 1 }]);
  });

  it('mostra o erro de validação da API no campo certo', () => {
    responderLista([]);
    preencher('Sal', 'Kg', '2');

    clicarSalvar();
    http.expectOne((r) => r.method === 'POST').flush(
      { title: 'Dados inválidos.', status: 400, errors: { custo: ['O custo deve ser maior que zero.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#erro-custo').textContent).toContain('O custo deve ser maior que zero.');
    expect(fixture.nativeElement.querySelector('#erro-nome').textContent.trim()).toBe('');
  });

  it('mostra o nome repetido (409) no campo nome', () => {
    responderLista([farinha]);
    preencher('FARINHA', 'Kg', '1');

    clicarSalvar();
    http.expectOne((r) => r.method === 'POST').flush(
      { title: 'Conflito.', status: 409, detail: 'Já existe um insumo com o nome "FARINHA".' },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#erro-nome').textContent).toContain('Já existe um insumo');
  });

  it('editar preenche o formulário e salvar chama o PUT', () => {
    responderLista([farinha]);

    component.editar(farinha);
    fixture.detectChanges();
    expect(texto()).toContain('Editar insumo');
    expect(component.form.getRawValue()).toEqual({ nome: 'Farinha', unidadeMedida: 'Kg', custo: '1234,56' });

    clicarSalvar();
    const put = http.expectOne((r) => r.method === 'PUT');
    expect(put.request.url).toMatch(/\/insumos\/1$/);
    expect(put.request.headers.get('If-Match')).toBe('"4"');
    put.flush(farinha);
    fixture.detectChanges();
    responderLista([farinha]);

    expect(texto()).toContain('Novo insumo');
  });

  it('cancelar a edição volta ao formulário vazio', () => {
    responderLista([farinha]);
    component.editar(farinha);

    component.cancelarEdicao();
    fixture.detectChanges();

    expect(texto()).toContain('Novo insumo');
    expect(component.form.getRawValue()).toEqual({ nome: '', unidadeMedida: '', custo: '' });
  });

  it('avisa quando o insumo editado foi excluído por outra pessoa (404)', () => {
    responderLista([farinha]);
    component.editar(farinha);

    clicarSalvar();
    http.expectOne((r) => r.method === 'PUT').flush(
      { title: 'Não encontrado.', status: 404 },
      { status: 404, statusText: 'Not Found' },
    );
    fixture.detectChanges();

    expect(texto()).toContain('"Farinha" foi excluído por outra pessoa');
    expect(texto()).toContain('Novo insumo');
    responderLista([]);
  });

  it('avisa quando o insumo editado foi alterado por outra pessoa (412) e recarrega', () => {
    responderLista([farinha]);
    component.editar(farinha);

    clicarSalvar();
    http.expectOne((r) => r.method === 'PUT').flush(
      { title: 'Dados desatualizados.', status: 412 },
      { status: 412, statusText: 'Precondition Failed' },
    );
    fixture.detectChanges();

    expect(texto()).toContain('"Farinha" foi alterado por outra pessoa enquanto você editava');
    responderLista([{ ...farinha, custo: 9, versao: 5 }]);
    expect(texto()).toContain('R$ 9,00');
  });

  it('não exclui um insumo que outra pessoa acabou de alterar (412)', () => {
    responderLista([farinha]);

    component.excluir(farinha);
    http.expectOne((r) => r.method === 'DELETE').flush(null, { status: 412, statusText: 'Precondition Failed' });
    fixture.detectChanges();

    expect(texto()).toContain('foi alterado por outra pessoa e não foi excluído');
    responderLista([farinha]);
  });

  it('exclui depois de confirmar e recarrega a lista', () => {
    responderLista([farinha]);

    component.pedirExclusao(farinha);
    fixture.detectChanges();
    expect(texto()).toContain('Excluir?');

    component.excluir(farinha);
    http.expectOne((r) => r.method === 'DELETE').flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();

    expect(texto()).toContain('"Farinha" excluído.');
    responderLista([]);
  });

  it('busca só depois que a pessoa para de digitar', () => {
    responderLista([farinha, sal]);
    vi.useFakeTimers();

    component.aoDigitarBusca('f');
    component.aoDigitarBusca('fa');
    component.aoDigitarBusca('far');
    vi.advanceTimersByTime(200);
    http.expectNone((r) => r.method === 'GET');

    vi.advanceTimersByTime(200);
    const req = esperarLista();
    expect(req.request.params.get('busca')).toBe('far');
    expect(req.request.params.get('pagina')).toBe('1');
    req.flush({ itens: [farinha], total: 1, pagina: 1, tamanho: 10 });
  });

  it('navega entre páginas', () => {
    esperarLista().flush({ itens: [farinha], total: 25, pagina: 1, tamanho: 10 });
    fixture.detectChanges();
    expect(texto()).toContain('Página 1 de 3');

    component.irParaPagina(2);
    const req = esperarLista();
    expect(req.request.params.get('pagina')).toBe('2');
    req.flush({ itens: [sal], total: 25, pagina: 2, tamanho: 10 });
    fixture.detectChanges();

    expect(texto()).toContain('Página 2 de 3');
    expect(texto()).toContain('11–20 de 25');
  });
});
