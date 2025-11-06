using System.ComponentModel.DataAnnotations;

namespace SampleApi.Models;

public sealed class CreateUserRequest
{
    [Required, StringLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(320)]
    public string Email { get; set; } = string.Empty;
}
