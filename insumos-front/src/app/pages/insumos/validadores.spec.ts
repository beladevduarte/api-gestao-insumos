import { FormControl } from '@angular/forms';
import { formatarValor, lerValor, normalizarNome, validarCusto, validarNome } from './validadores';

describe('validadores do insumo', () => {
  it('normaliza espaços do nome', () => {
    expect(normalizarNome('  Farinha   de  trigo ')).toBe('Farinha de trigo');
  });

  it.each([
    ['12,50', 12.5],
    ['12.50', 12.5],
    ['1.234,56', 1234.56],
    ['R$ 3,00', 3],
    ['abc', null],
    ['', null],
  ])('lê "%s" como %s', (texto, esperado) => {
    expect(lerValor(texto)).toBe(esperado);
  });

  it('formata o valor com vírgula e 2 casas', () => {
    expect(formatarValor(4.5)).toBe('4,50');
  });

  it.each([
    ['A', 'O nome deve ter pelo menos 2 caracteres.'],
    ['a'.repeat(101), 'O nome deve ter no máximo 100 caracteres.'],
  ])('rejeita nome "%s"', (nome, mensagem) => {
    expect(validarNome(new FormControl(nome) as FormControl<string>)).toEqual({ tamanho: mensagem });
  });

  it('aceita nome válido', () => {
    expect(validarNome(new FormControl('Sal') as FormControl<string>)).toBeNull();
  });

  it.each([
    ['0', 'O custo deve ser maior que zero.'],
    ['-1', 'O custo deve ser maior que zero.'],
    ['1,234', 'Use no máximo 2 casas decimais.'],
    ['xyz', 'Informe um valor numérico, por exemplo 12,50.'],
    ['1000000000', 'O custo deve ser no máximo 999.999.999,99.'],
  ])('rejeita custo "%s"', (custo, mensagem) => {
    expect(validarCusto(new FormControl(custo) as FormControl<string>)).toEqual({ custo: mensagem });
  });

  it('aceita custo com até 2 casas', () => {
    expect(validarCusto(new FormControl('0,01') as FormControl<string>)).toBeNull();
    expect(validarCusto(new FormControl('1.234,56') as FormControl<string>)).toBeNull();
  });
});
