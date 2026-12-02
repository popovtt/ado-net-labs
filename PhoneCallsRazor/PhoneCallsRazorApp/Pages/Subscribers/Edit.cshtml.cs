using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Subscribers;

public class EditModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    [BindProperty]
    public Subscriber Subscriber { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var subscriber = await db.Subscribers.FindAsync(id);
        if (subscriber is null) return NotFound();
        Subscriber = subscriber;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await db.Subscribers.AnyAsync(s => s.SubscriberId == id)) return NotFound();

        Subscriber.SubscriberId = id;
        ModelState.AddErrors(await rules.CheckSubscriberAsync(Subscriber), nameof(Subscriber));
        if (!ModelState.IsValid) return Page();

        db.Subscribers.Update(Subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Дані абонента «{Subscriber.FullName}» збережено.";
        return RedirectToPage("Index");
    }
}
