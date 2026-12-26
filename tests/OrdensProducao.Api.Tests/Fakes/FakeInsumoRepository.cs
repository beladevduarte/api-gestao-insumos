using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Tests.Fakes
{
    // Repositório em memória para testar o InsumoService sem banco.
    // Preferi um fake a um mock: as regras dependem do estado (o nome já existe? o id existe?),
    // e com uma lista de verdade o teste prepara os dados e confere o resultado sem configurar cada chamada.
    public class FakeInsumoRepository : IInsumoRepository
    {
        private int _proximoId = 1;

        public List<Insumo> Insumos { get; } = new();
        public int VezesSalvo { get; private set; }

        // Simula o banco recusando o nome pelo índice único (corrida entre duas requisições).
        public bool BancoRecusaNomeAoSalvar { get; set; }

        // Simula outra requisição alterando ou excluindo o registro antes desta gravar.
        public ConcorrenciaException? ConcorrenciaAoSalvar { get; set; }

        public FakeInsumoRepository Com(params Insumo[] insumos)
        {
            foreach (var insumo in insumos)
            {
                insumo.Id = _proximoId++;
                Insumos.Add(insumo);
            }
            return this;
        }

        public Task<(List<Insumo> Itens, int Total)> BuscarAsync(string? busca, int pular, int pegar, CancellationToken ct = default)
        {
            var filtrados = Insumos
                .Where(i => string.IsNullOrWhiteSpace(busca) ||
                            i.Nome.Contains(busca.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(i => i.Nome, StringComparer.Ordinal)
                .ToList();

            return Task.FromResult((filtrados.Skip(pular).Take(pegar).ToList(), filtrados.Count));
        }

        public Task<Insumo?> ObterAsync(int id, CancellationToken ct = default) =>
            Task.FromResult(Insumos.FirstOrDefault(i => i.Id == id));

        public Task<bool> ExisteNomeAsync(string nome, int? ignorarId = null, CancellationToken ct = default) =>
            Task.FromResult(Insumos.Any(i =>
                string.Equals(i.Nome, nome, StringComparison.OrdinalIgnoreCase) && i.Id != ignorarId));

        public void Adicionar(Insumo insumo)
        {
            insumo.Id = _proximoId++;
            Insumos.Add(insumo);
        }

        public void Remover(Insumo insumo) => Insumos.Remove(insumo);

        public Task SalvarAsync(CancellationToken ct = default)
        {
            if (ConcorrenciaAoSalvar is not null)
                throw ConcorrenciaAoSalvar;

            if (BancoRecusaNomeAoSalvar)
                throw new NomeDuplicadoException(new Exception("IX_Insumos_Nome"));

            VezesSalvo++;
            return Task.CompletedTask;
        }
    }
}
