using OrdensProducao.Api.Dtos;
using OrdensProducao.Api.Models;
using OrdensProducao.Api.Repositorios;

namespace OrdensProducao.Api.Servicos
{
    public class OrdemProducaoService
    {
        private const string NaoEncontrada = "Ordem de produção não encontrada.";
        private const string JaCancelada = "A ordem de produção já está cancelada.";

        private readonly IOrdemProducaoRepository _repositorio;

        public OrdemProducaoService(IOrdemProducaoRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public async Task<PaginaResponse<OrdemProducaoResponse>> ListarAsync(
            int pagina, int tamanho, CancellationToken ct = default)
        {
            var paginacao = Paginacao.Ajustar(pagina, tamanho);
            var (ordens, total) = await _repositorio.ListarAsync(paginacao.Pular, paginacao.Tamanho, ct);
            return new PaginaResponse<OrdemProducaoResponse>(
                ordens.Select(ParaResponse).ToList(), total, paginacao.Pagina, paginacao.Tamanho);
        }

        public async Task<Resultado<OrdemProducaoResponse>> ObterAsync(int id, CancellationToken ct = default)
        {
            var ordem = await _repositorio.ObterAsync(id, ct);
            return ordem is null
                ? Resultado<OrdemProducaoResponse>.NaoEncontrado(NaoEncontrada)
                : Resultado<OrdemProducaoResponse>.Ok(ParaResponse(ordem));
        }

        public async Task<Resultado<OrdemProducaoResponse>> CriarAsync(
            CriarOrdemRequest? request, CancellationToken ct = default)
        {
            var erros = OrdemProducaoValidador.Validar(request);
            if (erros.Count > 0)
                return Resultado<OrdemProducaoResponse>.Invalido(erros);

            var ordem = new OrdemProducao
            {
                Descricao = request!.Descricao!.Trim(),
                Status = StatusOrdem.Pendente,
                Itens = (request.Itens ?? new()).Select(i => new ItemReceita
                {
                    NomeInsumo = i.NomeInsumo!.Trim(),
                    Quantidade = i.Quantidade!.Value
                }).ToList()
            };

            _repositorio.Adicionar(ordem);
            await _repositorio.SalvarAsync(ct);
            return Resultado<OrdemProducaoResponse>.Ok(ParaResponse(ordem));
        }

        public async Task<Resultado<OrdemProducaoResponse>> CancelarAsync(int id, CancellationToken ct = default)
        {
            var ordem = await _repositorio.ObterAsync(id, ct);
            if (ordem is null)
                return Resultado<OrdemProducaoResponse>.NaoEncontrado(NaoEncontrada);

            if (ordem.Status == StatusOrdem.Cancelada)
                return Resultado<OrdemProducaoResponse>.Conflito(JaCancelada);

            ordem.Status = StatusOrdem.Cancelada;
            try
            {
                await _repositorio.SalvarAsync(ct);
            }
            catch (ConcorrenciaException ex)
            {
                // Dois cancelamentos passaram pela checagem ao mesmo tempo: só o primeiro vale.
                return ex.Excluido
                    ? Resultado<OrdemProducaoResponse>.NaoEncontrado(NaoEncontrada)
                    : Resultado<OrdemProducaoResponse>.Conflito(JaCancelada);
            }

            return Resultado<OrdemProducaoResponse>.Ok(ParaResponse(ordem));
        }

        private static OrdemProducaoResponse ParaResponse(OrdemProducao o) => new(
            o.Id, o.Descricao, o.Status,
            o.Itens.Select(i => new ItemReceitaResponse(i.Id, i.NomeInsumo, i.Quantidade)).ToList());
    }
}
