using OrdensProducao.Api.Models;

namespace OrdensProducao.Api.Repositorios
{
    public interface IOrdemProducaoRepository
    {
        // Ordens com os itens, por Id.
        Task<(List<OrdemProducao> Ordens, int Total)> ListarAsync(int pular, int pegar, CancellationToken ct = default);
        Task<OrdemProducao?> ObterAsync(int id, CancellationToken ct = default);
        void Adicionar(OrdemProducao ordem);
        // Lança ConcorrenciaException se o status mudou depois da leitura.
        Task SalvarAsync(CancellationToken ct = default);
    }
}
