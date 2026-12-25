namespace DataAnalysis.Domain.Entities.Logging;

/// <summary>İşlem kaydının türü. 0, sütun eklenmeden önce yazılmış satırdır; açılışta doldurulur (LogBackfill).</summary>
public enum AuditCategory
{
    Unknown = 0,
    /// <summary>Kullanıcı, yetki, formül gibi bir şeyi değiştiren işlem.</summary>
    Admin = 1,
    Download = 2,
    View = 3,
}

public enum AuditResult
{
    Unknown = 0,
    Success = 1,
    Forbidden = 2,
    Error = 3,
}

/// <summary>Giriş hareketinin türü. 0, sütun eklenmeden önce yazılmış satırdır.</summary>
public enum AuthEvent
{
    Unknown = 0,
    Login = 1,
    Logout = 2,
    /// <summary>Başarısız ya da yarım kalmış giriş denemesi.</summary>
    Failed = 3,
    Lockout = 4,
    /// <summary>Şifre değiştirme, sıfırlama ve yenileme.</summary>
    Password = 5,
}

public enum AuthResult
{
    Unknown = 0,
    Success = 1,
    Failed = 2,
    /// <summary>Şifre doğru ama giriş bitmedi (ör. doğrulama kodu girilmedi).</summary>
    Incomplete = 3,
}
