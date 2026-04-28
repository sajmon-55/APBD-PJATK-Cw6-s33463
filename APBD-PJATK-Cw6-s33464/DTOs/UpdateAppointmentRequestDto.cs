using System.ComponentModel.DataAnnotations;

namespace APBD_PJATK_Cw6_s33464.DTOs;

public class UpdateAppointmentRequestDto
{
    [Required]
    public int IdPatient { get; set; }
    [Required]
    public int IdDoctor { get; set; }
    [Required]
    public DateTime AppointmentDate { get; set; }
    
    [Required]
    [RegularExpression("^(Scheduled|Completed|Cancelled)$", ErrorMessage = "Status must be Scheduled, Completed, or Cancelled.")]
    public string Status { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Reason is required.")]
    [MaxLength(250, ErrorMessage = "Reason cannot exceed 250 characters.")]
    public string Reason { get; set; } = string.Empty;
    
    public string InternalNotes { get; set; } = string.Empty;
}