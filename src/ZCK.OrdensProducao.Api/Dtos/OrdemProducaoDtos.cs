namespace ZCK.OrdensProducao.Api.Dtos
{
    // Sem Id e sem Status: a ordem sempre nasce "Pendente" e o Id vem do banco.
    public record CriarOrdemRequest(string? Descricao, List<ItemReceitaRequest>? Itens);

    public record ItemReceitaRequest(string? NomeInsumo, decimal? Quantidade);

    public record OrdemProducaoResponse(int Id, string Descricao, string Status, IReadOnlyList<ItemReceitaResponse> Itens);

    public record ItemReceitaResponse(int Id, string NomeInsumo, decimal Quantidade);
}
