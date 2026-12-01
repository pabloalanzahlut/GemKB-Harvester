using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FinanzasPersonal.Core.Interfaces
{
    /// <summary>
    /// Interfaz para sistema de control de acceso basado en roles (RBAC) - Enterprise Security
    /// </summary>
    public interface IRoleBasedAccessControlService
    {
        /// <summary>
        /// Asigna un rol a un usuario
        /// </summary>
        Task<bool> AssignRoleAsync(int userId, string roleName);

        /// <summary>
        /// Remueve un rol de un usuario
        /// </summary>
        Task<bool> RemoveRoleAsync(int userId, string roleName);

        /// <summary>
        /// Obtiene todos los roles de un usuario
        /// </summary>
        Task<IEnumerable<string>> GetUserRolesAsync(int userId);

        /// <summary>
        /// Verifica si un usuario tiene un rol específico
        /// </summary>
        Task<bool> IsInRoleAsync(int userId, string roleName);

        /// <summary>
        /// Verifica si un usuario tiene un permiso específico
        /// </summary>
        Task<bool> HasPermissionAsync(int userId, string permission);

        /// <summary>
        /// Obtiene todos los permisos de un usuario (acumulados de todos sus roles)
        /// </summary>
        Task<IEnumerable<string>> GetUserPermissionsAsync(int userId);

        /// <summary>
        /// Crea un nuevo rol
        /// </summary>
        Task<bool> CreateRoleAsync(string roleName, IEnumerable<string> permissions);

        /// <summary>
        /// Elimina un rol
        /// </summary>
        Task<bool> DeleteRoleAsync(string roleName);

        /// <summary>
        /// Agrega un permiso a un rol
        /// </summary>
        Task<bool> AddPermissionToRoleAsync(string roleName, string permission);

        /// <summary>
        /// Remueve un permiso de un rol
        /// </summary>
        Task<bool> RemovePermissionFromRoleAsync(string roleName, string permission);

        /// <summary>
        /// Obtiene todos los roles disponibles
        /// </summary>
        Task<IEnumerable<RoleInfo>> GetAllRolesAsync();

        /// <summary>
        /// Obtiene información de un rol específico
        /// </summary>
        Task<RoleInfo?> GetRoleAsync(string roleName);

        /// <summary>
        /// Verifica acceso a un recurso específico
        /// </summary>
        Task<bool> CheckAccessAsync(int userId, string resource, string action);
    }

    /// <summary>
    /// Información de un rol
    /// </summary>
    public class RoleInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public IEnumerable<string> Permissions { get; set; } = new List<string>();
        public DateTime CreatedAt { get; set; }
        public int UserCount { get; set; }
    }

    /// <summary>
    /// Permisos predefinidos del sistema
    /// </summary>
    public static class SystemPermissions
    {
        // Transacciones
        public const string TransactionsView = "transactions.view";
        public const string TransactionsCreate = "transactions.create";
        public const string TransactionsEdit = "transactions.edit";
        public const string TransactionsDelete = "transactions.delete";
        public const string TransactionsImport = "transactions.import";
        public const string TransactionsExport = "transactions.export";

        // Dashboard
        public const string DashboardView = "dashboard.view";
        public const string DashboardExport = "dashboard.export";

        // Reportes
        public const string ReportsView = "reports.view";
        public const string ReportsCreate = "reports.create";
        public const string ReportsExport = "reports.export";

        // Configuración
        public const string SettingsView = "settings.view";
        public const string SettingsEdit = "settings.edit";

        // Administración
        public const string AdminUsers = "admin.users";
        public const string AdminRoles = "admin.roles";
        public const string AdminBackup = "admin.backup";
        public const string AdminRestore = "admin.restore";
        public const string AdminAudit = "admin.audit";
        public const string AdminSystem = "admin.system";

        // Auditoría
        public const string AuditView = "audit.view";
        public const string AuditExport = "audit.export";
    }

    /// <summary>
    /// Roles predefinidos del sistema
    /// </summary>
    public static class SystemRoles
    {
        public const string Administrator = "Administrator";
        public const string Manager = "Manager";
        public const string User = "User";
        public const string Viewer = "Viewer";
        public const string Auditor = "Auditor";
    }
}
