import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../services/auth.service';
import { lerErroApi } from '../../services/erros-api';

@Component({
  selector: 'app-entrar',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './entrar.component.html',
  styleUrls: ['./entrar.component.css'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EntrarComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly expirou = inject(ActivatedRoute).snapshot.queryParamMap.has('expirou');
  readonly entrando = signal(false);
  readonly erro = signal('');
  readonly tentouEnviar = signal(false);

  readonly form = this.fb.group({
    usuario: ['', Validators.required],
    senha: ['', Validators.required],
  });

  campoVazio(campo: 'usuario' | 'senha'): boolean {
    return this.tentouEnviar() && this.form.controls[campo].invalid;
  }

  entrar(): void {
    this.tentouEnviar.set(true);
    this.erro.set('');
    if (this.form.invalid || this.entrando()) return;

    const { usuario, senha } = this.form.getRawValue();
    this.entrando.set(true);
    this.auth
      .entrar(usuario.trim(), senha)
      .pipe(finalize(() => this.entrando.set(false)))
      .subscribe({
        next: () => this.router.navigate(['/']),
        error: (erro) => {
          const { status, mensagem } = lerErroApi(erro);
          this.erro.set(status === 401 ? 'Usuário ou senha inválidos.' : mensagem);
          // Limpa a senha sem acusar "Informe a senha" junto com o erro do login.
          this.form.controls.senha.reset();
          this.tentouEnviar.set(false);
        },
      });
  }
}
