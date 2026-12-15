using ZCK.OrdensProducao.Api.Dtos;
using ZCK.OrdensProducao.Api.Models;
using ZCK.OrdensProducao.Api.Repositorios;

namespace ZCK.OrdensProducao.Api.Servicos
{
    public class InsumoService
    {
        private const string NaoEncontrado = "Insumo não encontrado. Ele pode ter sido excluído por outra pessoa.";

        private readonly IInsumoRepository _repositorio;

        public InsumoService(IInsumoRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public async Task<IReadOnlyList<InsumoResponse>> ListarAsync()
        {
            var insumos = await _repositorio.ListarAsync();
            return insumos.Select(ParaResponse).ToList();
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
            await _repositorio.SalvarAsync();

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
            await _repositorio.SalvarAsync();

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
