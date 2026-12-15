using ZCK.OrdensProducao.Api.Models;

namespace ZCK.OrdensProducao.Api.Repositorios
{
    public interface IInsumoRepository
    {
        // Busca por trecho do nome sem diferenciar maiúsculas, ordenada por nome.
        Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar);
        Task<Insumo?> ObterAsync(int id);
        // Compara sem diferenciar maiúsculas e minúsculas. ignorarId serve para a edição.
        Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null);
        Task AdicionarAsync(Insumo insumo);
        Task RemoverAsync(Insumo insumo);
        Task SalvarAsync();
    }
}
