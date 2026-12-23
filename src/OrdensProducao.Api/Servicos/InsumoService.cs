using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Servicos
{
    public class InsumoService
    {
        public const int TamanhoPadrao = 10;
        public const int TamanhoMaximo = 50;

        private const string NaoEncontrado = "Insumo não encontrado. Ele pode ter sido excluído por outra pessoa.";

        private readonly IInsumoRepository _repositorio;

        public InsumoService(IInsumoRepository repositorio)
        {
            _repositorio = repositorio;
        }

        // Valores fora da faixa são ajustados em vez de recusados: página < 1 vira 1,
        // tamanho < 1 vira o padrão e tamanho acima do máximo vira o máximo.
        public async Task<PaginaResponse<InsumoResponse>> ListarAsync(string? busca, int pagina, int tamanho)
        {
            pagina = Math.Max(pagina, 1);
            tamanho = tamanho < 1 ? TamanhoPadrao : Math.Min(tamanho, TamanhoMaximo);

            // Conta em long: com uma página muito alta, o int estouraria e ficaria negativo.
            var pular = (int)Math.Min((pagina - 1L) * tamanho, int.MaxValue);

            var (itens, total) = await _repositorio.BuscarAsync(busca, pular, tamanho);
            return new PaginaResponse<InsumoResponse>(itens.Select(ParaResponse).ToList(), total, pagina, tamanho);
        }

        public async Task<Resultado<InsumoResponse>> ObterAsync(int id)
        {
            var insumo = await _repositorio.ObterAsync(id);
            return insumo is null
                ? Resultado<InsumoResponse>.NaoEncontrado(NaoEncontrado)
                : Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        public async Task<Resultado<InsumoResponse>> CriarAsync(InsumoRequest? request)
        {
            var (dados, erros) = InsumoValidador.Validar(request);
            if (dados is null)
                return Resultado<InsumoResponse>.Invalido(erros);

            if (await _repositorio.ExisteNomeAsync(dados.Nome))
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));

            var insumo = new Insumo
            {
                Nome = dados.Nome,
                UnidadeMedida = dados.UnidadeMedida,
                Custo = dados.Custo
            };

            await _repositorio.AdicionarAsync(insumo);
            try
            {
                await _repositorio.SalvarAsync();
            }
            catch (NomeDuplicadoException)
            {
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));
            }

            return Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        public async Task<Resultado<InsumoResponse>> AtualizarAsync(int id, InsumoRequest? request)
        {
            var (dados, erros) = InsumoValidador.Validar(request);
            if (dados is null)
                return Resultado<InsumoResponse>.Invalido(erros);

            var insumo = await _repositorio.ObterAsync(id);
            if (insumo is null)
                return Resultado<InsumoResponse>.NaoEncontrado(NaoEncontrado);

            if (await _repositorio.ExisteNomeAsync(dados.Nome, ignorarId: id))
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));

            insumo.Nome = dados.Nome;
            insumo.UnidadeMedida = dados.UnidadeMedida;
            insumo.Custo = dados.Custo;
            try
            {
                await _repositorio.SalvarAsync();
            }
            catch (NomeDuplicadoException)
            {
                return Resultado<InsumoResponse>.Conflito(NomeRepetido(dados.Nome));
            }

            return Resultado<InsumoResponse>.Ok(ParaResponse(insumo));
        }

        public async Task<Resultado<bool>> ExcluirAsync(int id)
        {
            var insumo = await _repositorio.ObterAsync(id);
            if (insumo is null)
                return Resultado<bool>.NaoEncontrado(NaoEncontrado);

            await _repositorio.RemoverAsync(insumo);
            await _repositorio.SalvarAsync();
            return Resultado<bool>.Ok(true);
        }

        private static string NomeRepetido(string nome) => $"Já existe um insumo com o nome \"{nome}\".";

        private static InsumoResponse ParaResponse(Insumo i) => new(i.Id, i.Nome, i.UnidadeMedida, i.Custo);
    }
}
