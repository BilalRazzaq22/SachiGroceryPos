using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using POSModern.Api.Data;
using POSModern.Api.Dtos;
using POSModern.Api.Models;
using POSModern.Api.Services;

namespace POSModern.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class QuotesController : ControllerBase
{
    private readonly PosDbContext _db;
    private readonly EmailService _email;
    private readonly NotificationService _notify;
    public QuotesController(PosDbContext db, EmailService email, NotificationService notify)
    {
        _db = db;
        _email = email;
        _notify = notify;
    }

    /// <summary>Emails a quotation to the customer before the order is placed.</summary>
    [HttpPost("email")]
    public async Task<IActionResult> EmailQuote(QuoteRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ToEmail))
            return BadRequest(new { message = "A recipient email address is required." });
        if (req.Items is null || req.Items.Count == 0)
            return BadRequest(new { message = "Add at least one item to the quote." });

        var store = await _db.StoreSettings.OrderBy(s => s.Id).FirstOrDefaultAsync() ?? new StoreSetting();
        var html = BuildHtml(req, store);
        var sent = await _email.SendAsync(req.ToEmail, $"Your Quotation from {store.StoreName}", html);

        await _notify.NotifyAsync(
            sent ? "Quote emailed" : "Quote prepared (email not sent)",
            sent
                ? $"Quotation sent to {req.ToEmail} for {req.CustomerName ?? "customer"}."
                : $"Quotation for {req.ToEmail} was prepared but SMTP is not configured.",
            sent ? "success" : "warning");

        if (!sent)
            return Ok(new { sent = false, message = "Quote prepared. Configure SMTP in appsettings.json to actually send emails.", previewHtml = html });

        return Ok(new { sent = true, message = $"Quotation emailed to {req.ToEmail}." });
    }

    private static string BuildHtml(QuoteRequest req, StoreSetting store)
    {
        var cur = store.Currency;
        var total = req.Items.Sum(i => i.TotalPrice);
        var rows = new StringBuilder();
        foreach (var i in req.Items)
            rows.Append($@"<tr>
                <td style='padding:8px;border-bottom:1px solid #eee'>{i.ItemName}</td>
                <td style='padding:8px;border-bottom:1px solid #eee;text-align:center'>{i.Quantity}</td>
                <td style='padding:8px;border-bottom:1px solid #eee;text-align:right'>{cur} {i.Price:N2}</td>
                <td style='padding:8px;border-bottom:1px solid #eee;text-align:right'>{cur} {i.Discount:N2}</td>
                <td style='padding:8px;border-bottom:1px solid #eee;text-align:right'>{cur} {i.TotalPrice:N2}</td>
            </tr>");

        var contact = string.Join(" · ", new[] { store.Address, store.Phone, store.Email }
            .Where(x => !string.IsNullOrWhiteSpace(x)));

        return $@"
        <div style='font-family:Segoe UI,Arial,sans-serif;max-width:640px;margin:auto;color:#1e293b'>
          <div style='background:linear-gradient(135deg,#4f46e5,#7c3aed);padding:24px;border-radius:12px 12px 0 0;color:#fff'>
            <h1 style='margin:0;font-size:22px'>{store.StoreName}</h1>
            <p style='margin:4px 0 0;opacity:.9'>Quotation</p>
          </div>
          <div style='border:1px solid #e2e8f0;border-top:none;padding:24px;border-radius:0 0 12px 12px'>
            <p>Dear <strong>{req.CustomerName ?? "Customer"}</strong>,</p>
            <p>Thank you for your interest. Please find your quotation below.</p>
            <table style='width:100%;border-collapse:collapse;margin:16px 0'>
              <thead><tr style='background:#f1f5f9'>
                <th style='padding:8px;text-align:left'>Item</th>
                <th style='padding:8px'>Qty</th>
                <th style='padding:8px;text-align:right'>Price</th>
                <th style='padding:8px;text-align:right'>Disc.</th>
                <th style='padding:8px;text-align:right'>Total</th>
              </tr></thead>
              <tbody>{rows}</tbody>
            </table>
            <div style='text-align:right;font-size:18px;font-weight:700'>Grand Total: {cur} {total:N2}</div>
            <p style='margin-top:16px'>Payment type: {req.PaymentType}</p>
            {(string.IsNullOrWhiteSpace(req.Notes) ? "" : $"<p style='background:#f8fafc;padding:12px;border-radius:8px'>{req.Notes}</p>")}
            <p style='color:#64748b;font-size:13px;margin-top:24px'>This quotation is valid for 7 days. Prices are subject to change.</p>
            <p style='color:#94a3b8;font-size:12px;margin-top:16px'>{store.StoreName}{(string.IsNullOrWhiteSpace(contact) ? "" : " · " + contact)}</p>
          </div>
        </div>";
    }
}
