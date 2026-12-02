using Microsoft.AspNetCore.Mvc;

namespace PhoneCallsRazorApp.Api;

public static class ApiExtensions
{
    /// <summary>Відповідь 400 з переліком помилок валідації (формат ValidationProblemDetails).</summary>
    public static ActionResult UkrainianValidationProblem(this ControllerBase controller)
    {
        // Тіло запиту відсутнє або не розпізнане, а конкретних помилок немає
        if (controller.ModelState.IsValid)
            controller.ModelState.AddModelError("", "Потрібне тіло запиту у форматі JSON");

        return controller.ValidationProblem(title: "Дані не пройшли перевірку", modelStateDictionary: controller.ModelState);
    }
}
