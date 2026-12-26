import { ChangeDetectionStrategy, Component, ElementRef, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, finalize, map, of, switchMap, tap } from 'rxjs';

import { InsumoService } from '../../services/insumo.service';
import { lerErroApi } from '../../services/erros-api';
import { Insumo, InsumoRequest, Pagina, UNIDADES } from '../../models/insumo';
import { formatarValor, lerValor, normalizarNome, validarCusto, validarNome } from './validadores';

type Campo = 'nome' | 'unidadeMedida' | 'custo';
type EstadoLista = 'carregando' | 'pronto' | 'erro';

interface Aviso {
  tipo: 'sucesso' | 'erro';
  texto: string;
}

const MENSAGENS: Record<Campo, Record<string, string>> = {
  nome: { required: 'Informe o nome do insumo.' },
  unidadeMedida: { required: 'Escolha a unidade de medida.' },
  custo: { required: 'Informe o custo.' },
};

@Component({
  selector: 'app-insumos',
  standalone: true,
  imports: [ReactiveFormsModule, CurrencyPipe],
  templateUrl: './insumos.component.html',
  styleUrls: ['./insumos.component.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InsumosComponent implements OnInit {
  private readonly servico = inject(InsumoService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly campoNome = viewChild<ElementRef<HTMLInputElement>>('campoNome');

  readonly unidades = UNIDADES;
  readonly tamanhos = [10, 20, 50];

  // Lista
  readonly insumos = signal<Insumo[]>([]);
  readonly total = signal(0);
  readonly pagina = signal(1);
  readonly tamanho = signal(10);
  readonly busca = signal('');
  readonly estado = signal<EstadoLista>('carregando');
  readonly totalPaginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamanho())));
  readonly intervalo = computed(() => {
    if (this.total() === 0) return '';
    const inicio = (this.pagina() - 1) * this.tamanho() + 1;
    const fim = Math.min(this.pagina() * this.tamanho(), this.total());
    return `${inicio}–${fim} de ${this.total()}`;
  });

  // Formulário
  readonly editando = signal<Insumo | null>(null);
  readonly salvando = signal(false);
  readonly erroFormulario = signal('');
  readonly aviso = signal<Aviso | null>(null);

  // Exclusão
  readonly confirmandoExclusao = signal<number | null>(null);
  readonly excluindo = signal<number | null>(null);

  readonly form = this.fb.group({
    nome: ['', [Validators.required, validarNome]],
    unidadeMedida: ['', Validators.required],
    custo: ['', [Validators.required, validarCusto]],
  });

  private readonly recarregar$ = new Subject<void>();
  private readonly digitacao$ = new Subject<string>();

  constructor() {
    // switchMap descarta respostas antigas se a pessoa mudar de página ou busca no meio do caminho.
    this.recarregar$
      .pipe(
        tap(() => this.estado.set('carregando')),
        switchMap(() =>
          this.servico.listar(this.busca(), this.pagina(), this.tamanho()).pipe(
            map((pagina): Pagina<Insumo> | null => pagina),
            catchError(() => of(null)),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((pagina) => this.aplicarPagina(pagina));

    this.digitacao$
      .pipe(
        map((texto) => texto.trim()),
        debounceTime(350),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((texto) => {
        this.busca.set(texto);
        this.pagina.set(1);
        this.recarregar();
      });
  }

  ngOnInit(): void {
    this.recarregar();
  }

  recarregar(): void {
    this.recarregar$.next();
  }

  private aplicarPagina(pagina: Pagina<Insumo> | null): void {
    if (!pagina) {
      this.estado.set('erro');
      return;
    }

    // Excluiu o último item da última página: volta uma página.
    if (pagina.itens.length === 0 && pagina.total > 0 && pagina.pagina > 1) {
      this.pagina.set(Math.ceil(pagina.total / pagina.tamanho));
      this.recarregar();
      return;
    }

    this.insumos.set(pagina.itens);
    this.total.set(pagina.total);
    this.pagina.set(pagina.pagina);
    this.tamanho.set(pagina.tamanho);
    this.estado.set('pronto');
  }

  // --- Busca e paginação ---

  aoDigitarBusca(texto: string): void {
    this.digitacao$.next(texto);
  }

  limparBusca(campo: HTMLInputElement): void {
    campo.value = '';
    this.digitacao$.next('');
  }

  irParaPagina(pagina: number): void {
    if (pagina < 1 || pagina > this.totalPaginas() || pagina === this.pagina()) return;
    this.pagina.set(pagina);
    this.recarregar();
  }

  mudarTamanho(valor: string): void {
    this.tamanho.set(Number(valor));
    this.pagina.set(1);
    this.recarregar();
  }

  // --- Formulário ---

  erroDoCampo(campo: Campo): string {
    const controle = this.form.controls[campo];
    if (!controle.errors || !(controle.touched || controle.dirty)) return '';
    const [chave, valor] = Object.entries(controle.errors)[0];
    return typeof valor === 'string' ? valor : MENSAGENS[campo][chave] ?? 'Valor inválido.';
  }

  editar(insumo: Insumo): void {
    this.editando.set(insumo);
    this.confirmandoExclusao.set(null);
    this.erroFormulario.set('');
    this.aviso.set(null);
    this.form.reset({
      nome: insumo.nome,
      unidadeMedida: insumo.unidadeMedida,
      custo: formatarValor(insumo.custo),
    });
    this.campoNome()?.nativeElement.focus();
  }

  cancelarEdicao(): void {
    this.editando.set(null);
    this.erroFormulario.set('');
    this.form.reset();
  }

  salvar(): void {
    this.aviso.set(null);
    this.erroFormulario.set('');
    this.form.markAllAsTouched();
    if (this.form.invalid || this.salvando()) return;

    const valores = this.form.getRawValue();
    const dados: InsumoRequest = {
      nome: normalizarNome(valores.nome),
      unidadeMedida: valores.unidadeMedida,
      custo: lerValor(valores.custo)!,
    };

    const emEdicao = this.editando();
    const requisicao: Observable<Insumo> = emEdicao
      ? this.servico.atualizar(emEdicao.id, emEdicao.versao, dados)
      : this.servico.criar(dados);

    this.salvando.set(true);
    requisicao.pipe(finalize(() => this.salvando.set(false))).subscribe({
      next: (salvo) => {
        this.aviso.set({
          tipo: 'sucesso',
          texto: emEdicao ? `Alterações em "${salvo.nome}" salvas.` : `"${salvo.nome}" cadastrado.`,
        });
        this.editando.set(null);
        this.form.reset();
        this.recarregar();
      },
      error: (erro) => this.tratarErroAoSalvar(erro, emEdicao),
    });
  }

  private tratarErroAoSalvar(erro: unknown, emEdicao: Insumo | null): void {
    const { status, campos, mensagem } = lerErroApi(erro);

    if (status === 404 && emEdicao) {
      this.editando.set(null);
      this.form.reset();
      this.aviso.set({
        tipo: 'erro',
        texto: `"${emEdicao.nome}" foi excluído por outra pessoa enquanto você editava. A lista foi atualizada.`,
      });
      this.recarregar();
      return;
    }

    if (status === 412 && emEdicao) {
      this.editando.set(null);
      this.form.reset();
      this.aviso.set({
        tipo: 'erro',
        texto: `"${emEdicao.nome}" foi alterado por outra pessoa enquanto você editava. Nada foi gravado; confira os dados atuais na lista e edite de novo.`,
      });
      this.recarregar();
      return;
    }

    if (status === 409) {
      this.marcarErroNoCampo('nome', mensagem);
      return;
    }

    let algumCampo = false;
    for (const [campo, texto] of Object.entries(campos)) {
      if (campo in this.form.controls) {
        this.marcarErroNoCampo(campo as Campo, texto);
        algumCampo = true;
      }
    }

    if (!algumCampo) {
      this.erroFormulario.set(status === 0 ? mensagem : `Não foi possível salvar. ${mensagem}`);
    }
  }

  private marcarErroNoCampo(campo: Campo, mensagem: string): void {
    const controle = this.form.controls[campo];
    controle.setErrors({ api: mensagem });
    controle.markAsTouched();
  }

  // --- Exclusão ---

  pedirExclusao(insumo: Insumo): void {
    this.aviso.set(null);
    this.confirmandoExclusao.set(insumo.id);
  }

  desistirDaExclusao(): void {
    this.confirmandoExclusao.set(null);
  }

  excluir(insumo: Insumo): void {
    this.excluindo.set(insumo.id);
    this.servico
      .excluir(insumo.id, insumo.versao)
      .pipe(
        finalize(() => {
          this.excluindo.set(null);
          this.confirmandoExclusao.set(null);
        }),
      )
      .subscribe({
        next: () => {
          this.aviso.set({ tipo: 'sucesso', texto: `"${insumo.nome}" excluído.` });
          if (this.editando()?.id === insumo.id) this.cancelarEdicao();
          this.recarregar();
        },
        error: (erro) => {
          const { status, mensagem } = lerErroApi(erro);
          this.aviso.set({
            tipo: 'erro',
            texto:
              status === 404
                ? `"${insumo.nome}" já tinha sido excluído por outra pessoa.`
                : status === 412
                  ? `"${insumo.nome}" foi alterado por outra pessoa e não foi excluído. Confira os dados atuais.`
                  : mensagem,
          });
          this.recarregar();
        },
      });
  }
}
