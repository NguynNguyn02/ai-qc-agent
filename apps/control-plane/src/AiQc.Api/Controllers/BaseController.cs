using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;

namespace AiQc.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class BaseController : ControllerBase
{
    protected readonly IContextUser _context;
    protected readonly IMediatorHandler _mediator;
    protected readonly ILogger _logger;

    public BaseController(IMediatorHandler mediator, IContextUser context, ILogger logger)
    {
        _mediator = mediator;
        _context = context;
        _logger = logger;
    }

}
