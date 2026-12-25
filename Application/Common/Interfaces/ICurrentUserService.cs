namespace DataAnalysis.Application.Common.Interfaces;

/// <summary>
/// İsteği yapan kullanıcı. Kimlik istek gövdesinden değil oturumdan (JWT) okunur;
/// aksi hâlde istemci kendini başkası gibi gösterip korumaları atlayabilir.
/// </summary>
public interface ICurrentUserService
{
    int? UserId { get; }

    /// <summary>İsteğin geldiği adres ve tarayıcı; oturum açılmadan da doludur.</summary>
    string IpAddress { get; }
    string UserAgent { get; }
}
