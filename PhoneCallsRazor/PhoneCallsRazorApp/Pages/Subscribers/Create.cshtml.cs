using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Subscribers;

public class CreateModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    [BindProperty]
    public Subscriber Subscriber { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        Subscriber.SubscriberId = 0;
        ModelState.AddErrors(await rules.CheckSubscriberAsync(Subscriber), nameof(Subscriber));
        if (!ModelState.IsValid) return Page();

        db.Subscribers.Add(Subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Абонента «{Subscriber.FullName}» додано.";
        return RedirectToPage("Index");
    }
}
