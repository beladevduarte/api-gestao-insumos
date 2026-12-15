import { AbstractControl, ValidationErrors } from '@angular/forms';

export const CUSTO_MAXIMO = 999_999_999.99;

export function normalizarNome(nome: string): string {
  return nome.trim().replace(/\s+/g, ' ');
}

// Aceita "1234.5", "1234,5" e "1.234,56". Devolve null se não for um número.
export function lerValor(texto: string | null | undefined): number | null {
  if (texto == null) return null;
  let limpo = String(texto).trim().replace(/\s|R\$/g, '');
  if (!limpo) return null;
  if (limpo.includes(',')) {
    limpo = limpo.replace(/\./g, '').replace(',', '.');
  }
  if (!/^-?\d+(\.\d+)?$/.test(limpo)) return null;
  return Number(limpo);
}

export function formatarValor(valor: number): string {
  return valor.toFixed(2).replace('.', ',');
}

export function validarNome(controle: AbstractControl<string>): ValidationErrors | null {
  const nome = normalizarNome(controle.value ?? '');
  if (!nome) return null; // "required" cuida do vazio
  if (nome.length < 2) return { tamanho: 'O nome deve ter pelo menos 2 caracteres.' };
  if (nome.length > 100) return { tamanho: 'O nome deve ter no máximo 100 caracteres.' };
  return null;
}

export function validarCusto(controle: AbstractControl<string>): ValidationErrors | null {
  const texto = (controle.value ?? '').trim();
  if (!texto) return null;
  const valor = lerValor(texto);
  if (valor === null) return { custo: 'Informe um valor numérico, por exemplo 12,50.' };
  if (valor <= 0) return { custo: 'O custo deve ser maior que zero.' };
  if (valor > CUSTO_MAXIMO) return { custo: 'O custo deve ser no máximo 999.999.999,99.' };
  if (Math.round(valor * 100) / 100 !== valor) return { custo: 'Use no máximo 2 casas decimais.' };
  return null;
}
