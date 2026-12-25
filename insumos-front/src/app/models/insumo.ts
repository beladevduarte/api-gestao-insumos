export interface Insumo {
  id: number;
  nome: string;
  unidadeMedida: string;
  custo: number;
  // Sobe a cada alteração; volta para a API em If-Match.
  versao: number;
}

// O que a API aceita no cadastro e na edição: sem id.
export interface InsumoRequest {
  nome: string;
  unidadeMedida: string;
  custo: number;
}

export interface Pagina<T> {
  itens: T[];
  total: number;
  pagina: number;
  tamanho: number;
}

export const UNIDADES = [
  { sigla: 'Kg', nome: 'Quilograma' },
  { sigla: 'g', nome: 'Grama' },
  { sigla: 'L', nome: 'Litro' },
  { sigla: 'mL', nome: 'Mililitro' },
  { sigla: 'Un', nome: 'Unidade' },
  { sigla: 'm', nome: 'Metro' },
] as const;
