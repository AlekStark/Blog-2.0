using System.ComponentModel.DataAnnotations;

namespace Blog.ViewModels.Roles;

public class RoleListViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int UserCount { get; set; } // сколько пользователей имеют эту роль
}