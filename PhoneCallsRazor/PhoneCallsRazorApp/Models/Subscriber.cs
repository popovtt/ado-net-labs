using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace PhoneCallsRazorApp.Models;

/// <summary>Абонент: ПІБ, телефонний номер і домашня адреса.</summary>
public class Subscriber
{
    public int SubscriberId { get; set; }

    [Display(Name = "Прізвище")]
    [Required(ErrorMessage = "Вкажіть прізвище")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string LastName { get; set; } = "";

    [Display(Name = "Ім'я")]
    [Required(ErrorMessage = "Вкажіть ім'я")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string FirstName { get; set; } = "";

    [Display(Name = "По батькові")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string? MiddleName { get; set; }

    [Display(Name = "Телефонний номер")]
    [Required(ErrorMessage = "Вкажіть телефонний номер")]
    [RegularExpression(@"^[\d\-\s\(\)\+]{5,20}$", ErrorMessage = "Номер може містити цифри, пробіли, дефіси, дужки та +")]
    public string PhoneNumber { get; set; } = "";

    [Display(Name = "Вулиця")]
    [Required(ErrorMessage = "Вкажіть вулицю")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів")]
    public string Street { get; set; } = "";

    [Display(Name = "Будинок")]
    [Required(ErrorMessage = "Вкажіть номер будинку")]
    [StringLength(10, ErrorMessage = "Не більше {1} символів")]
    public string House { get; set; } = "";

    [Display(Name = "Квартира")]
    [StringLength(10, ErrorMessage = "Не більше {1} символів")]
    public string? Apartment { get; set; }

    [ValidateNever, JsonIgnore]
    public List<Call> Calls { get; set; } = new();

    [NotMapped]
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();

    [NotMapped]
    public string Address => $"{Street}, буд. {House}" + (Apartment is null ? "" : $", кв. {Apartment}");

    [NotMapped]
    public string Label => $"{LastName} {FirstName} ({PhoneNumber})";
}
