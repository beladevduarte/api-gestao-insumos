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
            _ => throw new InvalidOperationException("Resultado sem falha não deve ser tratado como erro.")
        };
    }
}
