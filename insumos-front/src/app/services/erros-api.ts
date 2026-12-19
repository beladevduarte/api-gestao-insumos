import { HttpErrorResponse } from '@angular/common/http';

export interface ErroApi {
  status: number;
  // Mensagens por campo vindas do ProblemDetails ("nome", "unidadeMedida", "custo").
  campos: Record<string, string>;
  mensagem: string;
}

export function lerErroApi(erro: unknown): ErroApi {
  if (!(erro instanceof HttpErrorResponse)) {
    return { status: -1, campos: {}, mensagem: 'Ocorreu um erro inesperado.' };
  }

  if (erro.status === 0) {
    return { status: 0, campos: {}, mensagem: 'Não foi possível falar com a API. Verifique se ela está no ar.' };
  }

  const corpo = erro.error ?? {};
  const campos: Record<string, string> = {};
  if (corpo.errors && typeof corpo.errors === 'object') {
    for (const [campo, mensagens] of Object.entries(corpo.errors)) {
      if (Array.isArray(mensagens) && mensagens.length > 0) {
        campos[campo] = String(mensagens[0]);
      }
    }
  }

  const mensagem = corpo.detail || corpo.title || 'Não foi possível concluir a operação.';
  return { status: erro.status, campos, mensagem };
}
