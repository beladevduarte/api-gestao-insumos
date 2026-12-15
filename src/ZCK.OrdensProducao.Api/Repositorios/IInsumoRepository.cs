using ZCK.OrdensProducao.Api.Models;

namespace ZCK.OrdensProducao.Api.Repositorios
{
    public interface IInsumoRepository
    {
        Task<List<Insumo>> ListarAsync();
        Task<Insumo?> ObterAsync(int id);
        // Compara sem diferenciar maiúsculas e minúsculas. ignorarId serve para a edição.
        Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null);
        Task AdicionarAsync(Insumo insumo);
        Task RemoverAsync(Insumo insumo);
        Task SalvarAsync();
    }
}
