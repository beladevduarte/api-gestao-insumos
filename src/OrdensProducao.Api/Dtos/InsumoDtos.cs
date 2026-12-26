namespace OrdensProducao.Api.Dtos
{
    // Entrada de cadastro e edição. Não tem Id: quem define o Id é o banco.
    // Os campos são anuláveis para a regra decidir a mensagem de "obrigatório".
    public record InsumoRequest(string? Nome, string? UnidadeMedida, decimal? Custo);

    // Versao é o mesmo valor do ETag: devolvida em If-Match, protege contra edição simultânea.
    public record InsumoResponse(int Id, string Nome, string UnidadeMedida, decimal Custo, int Versao);

    public record PaginaResponse<T>(IReadOnlyList<T> Itens, int Total, int Pagina, int Tamanho);
}
