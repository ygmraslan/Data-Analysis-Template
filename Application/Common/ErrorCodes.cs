namespace DataAnalysis.Application.Common;

public static class ErrorCodes
{
    public static class Auth
    {
        public const string InvalidCredentials = "auth.invalid_credentials";
        public const string UserInactive = "auth.user_inactive";
        public const string AccountLocked = "auth.account_locked";
        public const string FirstLoginPasswordChangeRequired = "auth.first_login_password_change_required";
        public const string TwoFactorSetupRequired = "auth.two_factor_setup_required";
        public const string TwoFactorCodeInvalid = "auth.two_factor_code_invalid";
        public const string InvalidToken = "auth.invalid_token";
        public const string TokenExpired = "auth.token_expired";
        public const string TokenRevoked = "auth.token_revoked";
        public const string CurrentPasswordIncorrect = "auth.current_password_incorrect";
        public const string SamePassword = "auth.same_password";
        public const string MfaTokenAlreadyUsed = "auth.mfa_token_already_used";
        public const string MfaTooManyAttempts = "auth.mfa_too_many_attempts";

    }

    public static class Users
    {
        public const string UserNotFound = "users.user_not_found";
        public const string EmailAlreadyExists = "users.email_already_exists";
        public const string UserNotLocked = "users.user_not_locked";
        public const string MfaNotConfigured = "users.mfa_not_configured";
        public const string UserInactive = "users.user_inactive";
        public const string CannotChangeOwnRole = "users.cannot_change_own_role";
        public const string LastSuperAdmin = "users.last_super_admin";
        public const string CannotDeactivateSelf = "users.cannot_deactivate_self";
        public const string OutOfScope = "users.out_of_scope";
    }

    public static class Permissions
    {
        public const string InvalidPermission = "permissions.invalid_permission";
        public const string NotAssignableToRole = "permissions.not_assignable_to_role";
        public const string NotHeldByActor = "permissions.not_held_by_actor";
        public const string SuperAdminHasAll = "permissions.super_admin_has_all";
        public const string RoleNotEditable = "permissions.role_not_editable";
        public const string RoleNotFound = "permissions.role_not_found";
    }

    public static class Reporting
    {
        public const string ReportNotFound = "reporting.report_not_found";
        public const string InvalidField = "reporting.invalid_field";
        public const string InvalidFilter = "reporting.invalid_filter";
        public const string RequiredFilterMissing = "reporting.required_filter_missing";
        public const string TooManyValues = "reporting.too_many_values";
        public const string TooManyGroupLevels = "reporting.too_many_group_levels";
        public const string MeasureNotSupported = "reporting.measure_not_supported";
        public const string MeasureNotFound = "reporting.measure_not_found";
        public const string MeasureInvalid = "reporting.measure_invalid";
        public const string MeasureNameTaken = "reporting.measure_name_taken";
        public const string DraftNotFound = "reporting.draft_not_found";
        public const string ViewNotFound = "reporting.view_not_found";
        public const string ViewNameTaken = "reporting.view_name_taken";
        public const string ViewInvalid = "reporting.view_invalid";
        public const string ViewLimit = "reporting.view_limit";
    }
}
