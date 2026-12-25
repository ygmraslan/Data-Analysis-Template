using FluentValidation;
using DataAnalysis.API.Filters;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.AuditLogs.Abstractions;
using DataAnalysis.Application.Features.Permissions.Abstractions;
using DataAnalysis.Domain.Entities.Logging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Net.Http.Headers;

namespace DataAnalysis.API.Middleware;

/// <summary>
/// İzin isteyen her ucun denetim kaydını yazar. UseAuthorization'dan önce çalışır ki yetkisiz (403)
/// istekler de kayda girsin; işlenmeyen hatalar da kaydedilip ExceptionMiddleware'e bırakılır.
/// </summary>
public class AuditLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLogMiddleware> _logger;

    public AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Filtre değişince tarayıcı eski isteği iptal eder; bu bir hata değildir.
            if (!context.RequestAborted.IsCancellationRequested)
                await WriteAsync(context, StatusOf(ex), ex);
            throw;
        }

        await WriteAsync(context, context.Response.StatusCode, null);
    }

    private async Task WriteAsync(HttpContext context, int status, Exception? exception)
    {
        try
        {
            var log = await BuildAsync(context, status, exception);
            if (log is not null)
                await context.RequestServices.GetRequiredService<IAuditLogWriter>().WriteAsync(log);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Denetim kaydı yazılamadı. Path={Path}", IdentityMask.Apply(context.Request.Path));
        }
    }

    private static async Task<AuditLog?> BuildAsync(HttpContext context, int status, Exception? exception)
    {
        var services = context.RequestServices;
        var request = services.GetRequiredService<ICurrentUserService>();
        if (request.UserId is not { } userId)
            return null;

        var endpoint = context.GetEndpoint();
        var policy = endpoint?.Metadata.GetOrderedMetadata<IAuthorizeData>().FirstOrDefault(x => x.Policy != null)?.Policy;
        if (policy is null || endpoint!.Metadata.GetMetadata<NoAuditAttribute>() is not null)
            return null;

        // Oturumu düşmüş istek yetki denemesi değildir (istemci oturumu yenileyip tekrarlar);
        // "yenileme zaten çalışıyor" (409) yanıtında da yapılmış bir işlem yoktur.
        if (status is StatusCodes.Status401Unauthorized or StatusCodes.Status409Conflict)
            return null;

        using var scope = services.CreateScope();
        var permission = await scope.ServiceProvider.GetRequiredService<IPermissionRepository>().FindByPolicyNameAsync(policy);
        if (permission is null)
            return null;

        var audit = endpoint.Metadata.GetMetadata<AuditAttribute>();
        var category = audit?.Category ?? CategoryOf(policy, context.Request.Method);
        var result = status switch
        {
            < 400 => AuditResult.Success,
            StatusCodes.Status403Forbidden => AuditResult.Forbidden,
            _ => AuditResult.Error,
        };

        // Görüntülemede "bu tarihte veri yok" gibi yanıtlar olay değildir; sunucu hatası olaydır.
        if (category == AuditCategory.View && result == AuditResult.Error && status < 500)
            return null;

        var trail = services.GetRequiredService<IAuditTrail>();
        var (module, action, description) = permission.Value;
        var fileName = result == AuditResult.Success && category == AuditCategory.Download ? FileNameOf(context.Response) : null;

        var details = new AuditDetails
        {
            Changes = result == AuditResult.Success && trail.Changes.Count > 0 ? trail.Changes : null,
            Filters = category == AuditCategory.Download ? trail.Filters : null,
            RowCount = fileName is null ? null : trail.RowCount,
            FileName = fileName,
            MissingPermission = result == AuditResult.Forbidden ? description : null,
            Reason = result == AuditResult.Error ? ReasonOf(exception) ?? trail.Reason : null,
            ReasonCode = result == AuditResult.Error ? trail.ReasonCode : null,
        };

        return new AuditLog
        {
            UserId = userId,
            Category = category,
            Result = result,
            Module = module,
            Action = action,
            ActionDescription = SentenceOf(category, result, status, module, description, fileName,
                trail.Sentence ?? audit?.Sentence),
            Target = trail.Target,
            Details = details.IsEmpty ? null : LogJson.Write(details),
            IpAddress = request.IpAddress,
            UserAgent = request.UserAgent,
            Browser = BrowserParser.Parse(request.UserAgent),
            Method = context.Request.Method,
            Request = IdentityMask.Apply(context.Request.Path),
            StatusCode = status,
            CreatedDate = DateTime.UtcNow,
        };
    }

    private static AuditCategory CategoryOf(string policy, string method)
    {
        if (policy.EndsWith(".Export", StringComparison.Ordinal)) return AuditCategory.Download;
        return HttpMethods.IsGet(method) || policy.Contains(".View", StringComparison.Ordinal)
            ? AuditCategory.View
            : AuditCategory.Admin;
    }

    private static string SentenceOf(
        AuditCategory category, AuditResult result, int status, string module, string description, string? fileName, string? sentence)
    {
        // "Karlılık Raporu raporunu" olmasın.
        const string suffix = " Raporu";
        var report = module.EndsWith(suffix, StringComparison.Ordinal) ? module[..^suffix.Length] : module;

        return (category, result) switch
        {
            (_, AuditResult.Success) when sentence is not null => sentence,
            (AuditCategory.View, AuditResult.Success) => $"{module} ekranını açtı",
            (AuditCategory.View, AuditResult.Forbidden) => $"{module} ekranını açmak istedi",
            (AuditCategory.View, _) => $"{module} ekranında sunucu hatası oluştu",
            (AuditCategory.Download, AuditResult.Success) =>
                $"{report} raporunu {(Path.GetExtension(fileName) == ".pdf" ? "PDF" : "Excel")} olarak indirdi",
            (AuditCategory.Download, AuditResult.Forbidden) => $"{report} raporunu indirmek istedi",
            (AuditCategory.Download, _) => $"{report} raporu indirilemedi",
            (_, AuditResult.Success) => description,
            (_, AuditResult.Forbidden) => $"Yetkisi olmayan bir işlem denedi: {description}",
            _ => status >= 500 ? $"İşlem sırasında sunucu hatası oluştu: {description}" : $"İşlem yapılamadı: {description}",
        };
    }

    private static string? FileNameOf(HttpResponse response) =>
        ContentDispositionHeaderValue.TryParse(response.Headers.ContentDisposition.ToString(), out var header)
            ? HeaderUtilities.RemoveQuotes(header.FileNameStar.HasValue ? header.FileNameStar : header.FileName).Value
            : null;

    // Beklenmeyen hatanın metni kayda girmez (sorgu ve bağlantı bilgisi içerebilir); ayrıntısı sunucu günlüğündedir.
    private static string? ReasonOf(Exception? exception) =>
        exception is ValidationException validation
            ? string.Join(" ", validation.Errors.Select(e => e.ErrorMessage).Distinct())
            : null;

    // ExceptionMiddleware'in vereceği yanıtla aynı.
    private static int StatusOf(Exception exception) => exception switch
    {
        ValidationException or ArgumentException => StatusCodes.Status400BadRequest,
        UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
        _ => StatusCodes.Status500InternalServerError,
    };
}
