import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { environment } from '../../environments/environment';

// Envia o token só para a nossa API, nunca para outro endereço.
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith(environment.apiUrl)) {
    return next(req);
  }

  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.token();
  const requisicao = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;

  return next(requisicao).pipe(
    catchError((erro: unknown) => {
      // 401 fora do login = token vencido ou recusado: volta para a tela de entrada.
      if (erro instanceof HttpErrorResponse && erro.status === 401 && !req.url.endsWith('/auth/login')) {
        auth.sair();
        router.navigate(['/entrar'], { queryParams: { expirou: 1 } });
      }
      return throwError(() => erro);
    })
  );
};
