using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace StudioHair.Models;

/// <summary>
/// Usuário do sistema (cliente ou administrador), estendendo o IdentityUser.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    [PersonalData]
    [Display(Name = "Nome")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Cliente desde")]
    public DateTime RegistrationDate { get; set; }

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
