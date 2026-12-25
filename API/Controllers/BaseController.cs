using DataAnalysis.API.Filters;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Common.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DataAnalysis.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    /// <summary>Bu isteğin denetim kaydına ayrıntı bırakır.</summary>
    protected IAuditTrail Audit => HttpContext.RequestServices.GetRequiredService<IAuditTrail>();

    protected int? GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userIdClaim, out var id) ? id : null;
    }

    /// <summary>
    /// Query'den gelen filtreyi domain modeline çevirir ve rapor başlığında
    /// gösterilen özet metnini üretir. Export uçlarının tamamı bu ikiliyi kullanır.
    /// </summary>
    protected (DetailFilter Filter, string Summary) ResolveFilter(
        DetailFilterQuery? query,
        ProductGroup productGroup)
    {
        var filter = (query ?? new()).ToDomain();
        var summary = FilterSummary.Build(filter, productGroup);
        Audit.Export($"{productGroup} · {summary}");
        return (filter, summary);
    }

    protected IActionResult HandleResult<T>(Result<T> result)
    {
        if (result.Success)
            return Ok(result);

        Audit.Fail(result.Message, result.Code);

        if (result.Code == null)
            return BadRequest(result);

        return result.Code.StartsWith("auth.") 
            ? Unauthorized(result) 
            : BadRequest(result);
    }

    protected IActionResult HandleResult(Result result)
    {
        if (result.Success)
            return Ok(result);

        Audit.Fail(result.Message, result.Code);

        if (result.Code == null)
            return BadRequest(result);

        return result.Code.StartsWith("auth.")
            ? Unauthorized(result)
            : BadRequest(result);
    }
}
