using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Tests.Fakes
{
    public class FakeOrdemProducaoRepository : IOrdemProducaoRepository
    {
        private int _proximoId = 1;

        public List<OrdemProducao> Ordens { get; } = new();
        public ConcorrenciaException? ConcorrenciaAoSalvar { get; set; }

        public Task<(List<OrdemProducao> Ordens, int Total)> ListarAsync(int pular, int pegar, CancellationToken ct = default) =>
            Task.FromResult((Ordens.Skip(pular).Take(pegar).ToList(), Ordens.Count));

        public Task<OrdemProducao?> ObterAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Ordens.FirstOrDefault(o => o.Id == id));

        public void Adicionar(OrdemProducao ordem)
        {
            ordem.Id = _proximoId++;
            Ordens.Add(ordem);
        }

        public Task SalvarAsync(CancellationToken ct = default) =>
            ConcorrenciaAoSalvar is null ? Task.CompletedTask : throw ConcorrenciaAoSalvar;
    }
}
