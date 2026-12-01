using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FinanzasPersonal.Models
{
    /// <summary>
    /// Entidad de usuario para RBAC - Enterprise Security
    /// </summary>
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [MaxLength(256)]
        public string? Salt { get; set; }

        [MaxLength(256)]
        public string? TwoFactorSecret { get; set; }

        public bool IsTwoFactorEnabled { get; set; }

        public int RecoveryCodesRemaining { get; set; }

        [MaxLength(500)]
        public string? TwoFactorRecoveryCodes { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsLocked { get; set; }

        public int FailedLoginAttempts { get; set; }

        public DateTime? LockoutEnd { get; set; }

        public DateTime? LastLoginAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? LastPasswordChangeAt { get; set; }

        [MaxLength(100)]
        public string? PreferredLanguage { get; set; } = "es";

        [MaxLength(50)]
        public string? TimeZone { get; set; } = "UTC";

        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

        public virtual ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
    }

    /// <summary>
    /// Rol del sistema para RBAC
    /// </summary>
    public class Role
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public bool IsSystemRole { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

        public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }

    /// <summary>
    /// Relación Usuario-Rol
    /// </summary>
    public class UserRole
    {
        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        public int RoleId { get; set; }
        public virtual Role Role { get; set; } = null!;

        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        public int? AssignedByUserId { get; set; }
    }

    /// <summary>
    /// Permiso del sistema
    /// </summary>
    public class Permission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [MaxLength(50)]
        public string Category { get; set; } = string.Empty;

        public bool IsSystemPermission { get; set; } = true;

        public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
    }

    /// <summary>
    /// Relación Rol-Permiso
    /// </summary>
    public class RolePermission
    {
        public int RoleId { get; set; }
        public virtual Role Role { get; set; } = null!;

        public int PermissionId { get; set; }
        public virtual Permission Permission { get; set; } = null!;

        public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Sesión de usuario activa
    /// </summary>
    public class UserSession
    {
        [Key]
        public string SessionId { get; set; } = Guid.NewGuid().ToString();

        public int UserId { get; set; }
        public virtual User User { get; set; } = null!;

        [MaxLength(100)]
        public string? IpAddress { get; set; }

        [MaxLength(500)]
        public string? UserAgent { get; set; }

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastActivityAt { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? RevokedAt { get; set; }

        [MaxLength(100)]
        public string? RevokeReason { get; set; }
    }
}
