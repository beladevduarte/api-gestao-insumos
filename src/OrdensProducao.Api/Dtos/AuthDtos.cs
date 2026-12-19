namespace OrdensProducao.Api.Dtos
{
    public record LoginRequest(string? Usuario, string? Senha);

    public record LoginResponse(string Token, DateTimeOffset ExpiraEm, string Usuario);
}
