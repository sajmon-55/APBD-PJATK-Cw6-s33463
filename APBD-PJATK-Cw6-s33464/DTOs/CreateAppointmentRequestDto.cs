using System.ComponentModel.DataAnnotations;

namespace APBD_PJATK_Cw6_s33464.DTOs;

public class CreateAppointmentRequestDto
{
    [Required]
    public int IdPatient { get; set; }
    [Required]
    public int IdDoctor { get; set; }
    [Required]
    public DateTime AppointmentDate { get; set; }
    [Required(ErrorMessage = "Reason is required.")]
    [MaxLength(250, ErrorMessage = "Reason cannot exceed 250 characters.")]
    public string Reason { get; set; } = string.Empty;
}