namespace OrdensProducao.Api.Servicos
{
    // Valores fora da faixa são ajustados em vez de recusados: página < 1 vira 1,
    // tamanho < 1 vira o padrão e tamanho acima do máximo vira o máximo.
    public readonly record struct Paginacao(int Pagina, int Tamanho)
    {
        public const int TamanhoPadrao = 10;
        public const int TamanhoMaximo = 50;

        public static Paginacao Ajustar(int pagina, int tamanho) => new(
            Math.Max(pagina, 1),
            tamanho < 1 ? TamanhoPadrao : Math.Min(tamanho, TamanhoMaximo));

        // Conta em long: com uma página muito alta, o int estouraria e ficaria negativo.
        public int Pular => (int)Math.Min((Pagina - 1L) * Tamanho, int.MaxValue);
    }
}
