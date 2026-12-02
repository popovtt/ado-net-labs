using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace PhoneCallsRazorApp.Models;

/// <summary>Телефонна розмова абонента з містом.</summary>
public class Call
{
    public int CallId { get; set; }

    [Display(Name = "Абонент")]
    [Required(ErrorMessage = "Оберіть абонента")]
    public int SubscriberId { get; set; }

    [Display(Name = "Місто")]
    [Required(ErrorMessage = "Оберіть місто")]
    public int CityId { get; set; }

    [Display(Name = "Дата й час розмови")]
    [Required(ErrorMessage = "Вкажіть дату розмови")]
    public DateTime CallDate { get; set; }

    [Display(Name = "Тривалість, хв")]
    [Required(ErrorMessage = "Вкажіть тривалість")]
    [Range(1, 1440, ErrorMessage = "Тривалість має бути від {1} до {2} хв")]
    public int DurationMin { get; set; }

    [ValidateNever, JsonIgnore]
    public Subscriber Subscriber { get; set; } = null!;

    [ValidateNever, JsonIgnore]
    public City City { get; set; } = null!;

    /// <summary>Вартість розмови: обчислюється, у БД не зберігається (3НФ).</summary>
    [NotMapped]
    public decimal Cost => City is null ? 0 : DurationMin * City.TariffPerMinute;
}
