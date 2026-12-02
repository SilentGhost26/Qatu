using System.ComponentModel.DataAnnotations;
using Qatu.Domain.Enums;

namespace qatu.application.dto;

public class UpdateStatusRequestDto
{
    [Required(ErrorMessage = "Status is mandatory")]
    public required RequestStatus Status { get; set; }
}