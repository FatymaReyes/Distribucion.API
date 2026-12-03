using System.ComponentModel.DataAnnotations;

namespace Distribucion.Application.DTOs.Authentication;

public sealed class RefreshRequest
{
    [Required, StringLength(128, MinimumLength = 1)]
    public string RefreshToken { get; init; } = string.Empty;
}