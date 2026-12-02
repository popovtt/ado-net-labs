using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Subscribers;

public class DeleteModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    public Subscriber Subscriber { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var subscriber = await db.Subscribers.Include(s => s.Calls).AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubscriberId == id);
        if (subscriber is null) return NotFound();

        Subscriber = subscriber;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var subscriber = await db.Subscribers.FindAsync(id);
        if (subscriber is null) return RedirectToPage("Index");

        if (await rules.WhyCannotDeleteSubscriberAsync(id) is { } reason)
        {
            TempData["Error"] = reason;
            return RedirectToPage(new { id });
        }

        db.Subscribers.Remove(subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Абонента «{subscriber.FullName}» видалено.";
        return RedirectToPage("Index");
    }
}
