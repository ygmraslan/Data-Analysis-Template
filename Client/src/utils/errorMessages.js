const errorMessages = {
  // Auth
  'auth.invalid_credentials': 'E-posta adresi veya şifre hatalı.',
  'auth.user_inactive': 'Hesabınız aktif değil. Lütfen yöneticinizle iletişime geçin.',
  'auth.account_locked': 'Hesabınız kilitlenmiştir. Lütfen daha sonra tekrar deneyin.',
  'auth.first_login_password_change_required': 'İlk girişte şifrenizi değiştirmeniz gerekmektedir.',
  'auth.two_factor_setup_required': 'İki faktörlü doğrulama kurulumu gereklidir.',
  'auth.two_factor_code_invalid': 'Doğrulama kodu hatalı veya süresi dolmuş.',
  'auth.invalid_token': 'Geçersiz token. Lütfen tekrar giriş yapın.',
  'auth.token_expired': 'Oturumunuzun süresi dolmuştur. Lütfen tekrar giriş yapın.',
  'auth.token_revoked': 'Oturumunuz sonlandırılmıştır. Lütfen tekrar giriş yapın.',
  'auth.current_password_incorrect': 'Mevcut şifre hatalı.',
  'auth.same_password': 'Yeni şifre mevcut şifreyle aynı olamaz.',
  'auth.mfa_token_already_used': 'MFA oturumunuz zaten kullanıldı veya süresi doldu. Lütfen yeniden giriş yapın.',
  'auth.mfa_too_many_attempts': 'Çok fazla hatalı doğrulama denemesi yapıldı. Güvenlik nedeniyle oturum sonlandırıldı, lütfen tekrar giriş yapın.',

  // Users
  'users.user_not_found': 'Kullanıcı bulunamadı.',
  'users.email_already_exists': 'Bu e-posta adresi zaten kullanımda.',
  'users.user_not_locked': 'Kullanıcı kilitli değil.',
  'users.mfa_not_configured': 'Kullanıcıda aktif MFA bulunamadı.',
  'users.user_inactive': 'Pasif kullanıcıya şifre gönderilemez. Önce hesabı aktive edin.',
  'users.cannot_change_own_role': 'Kendi rolünüzü değiştiremezsiniz. Bunu başka bir Süper Admin yapabilir.',
  'users.last_super_admin': 'Sistemdeki son aktif Süper Admin düşürülemez veya pasife alınamaz.',
  'users.cannot_deactivate_self': 'Kendi hesabınızı pasife alamazsınız.',
  'users.out_of_scope': 'Bu işlem için yetkiniz yok.',

  // Permissions
  'permissions.invalid_permission': 'Geçersiz yetki seçimi. Sayfayı yenileyip tekrar deneyin.',
  'permissions.not_assignable_to_role': 'Seçilen yetkilerden bazıları bu role atanamaz (yalnızca yönetici rollerine açık).',
  'permissions.not_held_by_actor': 'Kendinizde olmayan yetkileri veremez veya alamazsınız.',
  'permissions.super_admin_has_all': 'Süper Admin tüm yetkilere sahiptir; ayrıca yetki atanmaz.',
  'permissions.role_not_editable': 'Bu rolün varsayılan yetkileri düzenlenemez.',

  // Veri Yenileme
  'acc.refresh_already_running': 'Şu an bir yenileme çalışıyor; bitince tekrar deneyin.',
  'acc.source_busy': "Kaynak tablo şu an kaynak veritabanı yenileniyor; birkaç dakika sonra tekrar deneyin.",
  'acc.refreshed_recently': 'Rapor az önce yenilendi; veri güncel.',

  // Job Durumları
  'data_flows.not_found': 'Bu rapor için veri akışı yok.',
  'source_jobs.access_denied': 'kaynak veritabanı kullanıcısının job bilgilerini okuma yetkisi yok.',
  'source_jobs.unavailable': 'kaynak veritabanı sunucusuna şu an ulaşılamıyor; birazdan tekrar deneyin.',
  'source_jobs.not_found': 'Bu job kaynak veritabanı sunucusunda bulunamadı.',

  // Default
  'default': 'Bir hata oluştu. Lütfen tekrar deneyin.',
}

export const getErrorMessage = (errorCode) => {
  return errorMessages[errorCode] || errorMessages['default']
}

export default errorMessages
