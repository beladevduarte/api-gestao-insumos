using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using OrdensProducao.Api.Servicos;

namespace OrdensProducao.Api.Controllers
{
    [ApiController]
    public abstract class ApiControllerBase : ControllerBase
    {
        // Traduz a falha da regra para o status HTTP, sempre em ProblemDetails.
        protected ActionResult Falha<T>(Resultado<T> resultado) => resultado.Falha switch
        {
            TipoFalha.Validacao => ValidationProblem(new ValidationProblemDetails(
                resultado.Erros.ToDictionary(e => e.Key, e => e.Value))
            {
                Title = "Dados inválidos.",
                Status = StatusCodes.Status400BadRequest
            }),
            TipoFalha.NaoEncontrado => Problem(
                statusCode: StatusCodes.Status404NotFound, title: "Não encontrado.", detail: resultado.Mensagem),
            TipoFalha.Conflito => Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Conflito.", detail: resultado.Mensagem),
            TipoFalha.VersaoAntiga => Problem(
                statusCode: StatusCodes.Status412PreconditionFailed, title: "Dados desatualizados.", detail: resultado.Mensagem),
            _ => throw new InvalidOperationException("Resultado sem falha não deve ser tratado como erro.")
        };

        protected void DefinirETag(int versao) =>
            Response.Headers.ETag = $"\"{versao}\"";

        // Versão enviada em If-Match. Sem o cabeçalho (ou com "*") não há condição.
        // Um valor que a API nunca emitiu vira uma versão impossível, e a resposta é 412.
        protected int? VersaoDoIfMatch()
        {
            const int versaoImpossivel = -1;

            var valor = Request.Headers.IfMatch.ToString().Trim();
            if (valor.Length == 0 || valor == "*")
                return null;

            return valor.Length > 2 && valor[0] == '"' && valor[^1] == '"' &&
                   int.TryParse(valor.AsSpan(1, valor.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out var versao)
                ? versao
                : versaoImpossivel;
        }
    }
}
