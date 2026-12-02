using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace PhoneCallsRazorApp.Models;

/// <summary>Місто: назва, телефонний код і тариф за 1 хвилину розмови.</summary>
public class City
{
    public int CityId { get; set; }

    [Display(Name = "Назва міста")]
    [Required(ErrorMessage = "Вкажіть назву міста")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів")]
    public string CityName { get; set; } = "";

    [Display(Name = "Телефонний код")]
    [Required(ErrorMessage = "Вкажіть телефонний код")]
    [RegularExpression(@"^\d{3,6}$", ErrorMessage = "Код має містити від 3 до 6 цифр")]
    public string PhoneCode { get; set; } = "";

    [Display(Name = "Тариф, грн/хв")]
    [Required(ErrorMessage = "Вкажіть тариф")]
    [Range(typeof(decimal), "0.01", "999.99", ParseLimitsInInvariantCulture = true,
           ErrorMessage = "Тариф має бути від {1} до {2} грн")]
    public decimal TariffPerMinute { get; set; }

    [ValidateNever, JsonIgnore]
    public List<Call> Calls { get; set; } = new();

    [NotMapped]
    public string Label => $"{CityName} ({PhoneCode})";
}
