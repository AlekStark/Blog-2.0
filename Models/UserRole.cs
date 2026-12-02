using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Blog.Models;

public class UserRole
{
    [Key]
    [Column(Order = 0)]
    public int UserId { get; set; }

    [ForeignKey("UserId")] // ← указываем имя FK-поля
    public User? User { get; set; }

    [Key]
    [Column(Order = 1)]
    public int RoleId { get; set; }

    [ForeignKey("RoleId")] // ← указываем имя FK-поля
    public Role? Role { get; set; }
}