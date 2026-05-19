using System.Net;
using System.Net.Mail;
using System.Text;
using VehoraBackend.DTOs;
using VehoraBackend.Models;

namespace VehoraBackend.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    // ── Existing: Send Invoice Email ──────────────────────────────────────────
    public async Task SendInvoiceEmailAsync(SalesInvoiceResponse invoice, string toEmail, byte[]? pdfAttachment = null)
    {
        var smtpHost = _config["Email:SmtpHost"] ?? "smtp.gmail.com";
        var smtpPort = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var smtpUser = _config["Email:Username"] ?? throw new InvalidOperationException("Email:Username not configured.");
        var smtpPass = _config["Email:Password"] ?? throw new InvalidOperationException("Email:Password not configured.");
        var fromName = _config["Email:FromName"] ?? "Vehora Logistics Pro";

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            Credentials = new NetworkCredential(smtpUser, smtpPass),
            EnableSsl = true,
        };

        var mail = new MailMessage
        {
            From = new MailAddress(smtpUser, fromName),
            Subject = $"Your Invoice #{invoice.Id} from Vehora",
            Body = BuildHtmlBody(invoice),
            IsBodyHtml = true,
        };

        mail.To.Add(toEmail);

        // Attach PDF if provided
        if (pdfAttachment != null && pdfAttachment.Length > 0)
        {
            var stream = new MemoryStream(pdfAttachment);
            var attachment = new Attachment(stream, $"Invoice_{invoice.Id}_Vehora.pdf", "application/pdf");
            mail.Attachments.Add(attachment);
        }

        await client.SendMailAsync(mail);
        _logger.LogInformation("Invoice #{InvoiceId} email sent to {Email}", invoice.Id, toEmail);
    }

    // ── New: Send Overdue Credit Reminder Email ───────────────────────────────
    public async Task SendOverdueReminderAsync(Customer customer, List<SalesInvoice> overdueInvoices)
    {
        var smtpHost = _config["Email:SmtpHost"] ?? "smtp.gmail.com";
        var smtpPort = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var smtpUser = _config["Email:Username"] ?? throw new InvalidOperationException("Email:Username not configured.");
        var smtpPass = _config["Email:Password"] ?? throw new InvalidOperationException("Email:Password not configured.");
        var fromName = _config["Email:FromName"] ?? "Vehora Logistics Pro";

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            Credentials = new NetworkCredential(smtpUser, smtpPass),
            EnableSsl = true,
        };

        var totalOutstanding = overdueInvoices.Sum(i => i.TotalAmount);

        var mail = new MailMessage
        {
            From = new MailAddress(smtpUser, fromName),
            Subject = $"Payment Reminder — Outstanding Balance at Vehora",
            Body = BuildOverdueReminderHtml(customer, overdueInvoices, totalOutstanding),
            IsBodyHtml = true,
        };

        mail.To.Add(customer.Email);

        await client.SendMailAsync(mail);
        _logger.LogInformation(
            "Overdue reminder sent to {Email} for {Count} unpaid invoice(s) totalling Rs. {Total}",
            customer.Email, overdueInvoices.Count, totalOutstanding);
    }

    // ── HTML Builder: Overdue Reminder ────────────────────────────────────────
    private static string BuildOverdueReminderHtml(
        Customer customer,
        List<SalesInvoice> invoices,
        decimal totalOutstanding)
    {
        var invoiceRows = new StringBuilder();
        foreach (var inv in invoices)
        {
            var daysOverdue = (int)(DateTime.UtcNow - inv.InvoiceDate).TotalDays;
            invoiceRows.Append($"""
                <tr>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;color:#e2e8f0;">#{inv.Id}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:13px;color:#94a3b8;">{inv.InvoiceDate:dd MMM yyyy}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;color:#fca5a5;text-align:right;">Rs. {inv.TotalAmount:F2}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:13px;color:#fbbf24;text-align:center;">{daysOverdue} days</td>
                </tr>
            """);
        }

        return $"""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width,initial-scale=1.0" />
  <title>Payment Reminder — Vehora</title>
</head>
<body style="margin:0;padding:0;background-color:#060e1a;font-family:'Segoe UI',Arial,sans-serif;">

  <table width="100%" cellpadding="0" cellspacing="0" style="background:#060e1a;padding:40px 0;">
    <tr>
      <td align="center">
        <table width="620" cellpadding="0" cellspacing="0" style="max-width:620px;width:100%;">

          <!-- Header -->
          <tr>
            <td style="background:linear-gradient(135deg,#0b1c30 0%,#1e3a5f 100%);
                        border-radius:16px 16px 0 0;padding:36px 40px;">
              <table width="100%" cellpadding="0" cellspacing="0">
                <tr>
                  <td>
                    <div style="display:inline-block;">
                        <div style="width:44px;height:44px;background:#4f46e5;border-radius:10px;
                                    display:inline-block;text-align:center;line-height:44px;">
                          <svg xmlns="http://www.w3.org/2000/svg" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="display:inline-block;vertical-align:middle;">
                            <path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/>
                          </svg>
                        </div>
                      <div style="display:inline-block;vertical-align:middle;margin-left:12px;">
                        <div style="font-size:22px;font-weight:900;color:#fff;">Vehora</div>
                        <div style="font-size:10px;color:#818cf8;letter-spacing:3px;font-weight:700;text-transform:uppercase;">Logistics Pro</div>
                      </div>
                    </div>
                  </td>
                  <td align="right">
                    <div style="background:#7f1d1d;border:1px solid #ef4444;border-radius:8px;padding:8px 16px;display:inline-block;">
                      <div style="font-size:13px;font-weight:800;color:#fca5a5;text-transform:uppercase;letter-spacing:1px;">⚠ Payment Reminder</div>
                    </div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- Greeting -->
          <tr>
            <td style="background:#0f1e30;padding:28px 40px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <div style="font-size:18px;font-weight:700;color:#f1f5f9;margin-bottom:12px;">
                Dear {customer.FullName},
              </div>
              <div style="font-size:14px;color:#94a3b8;line-height:1.7;">
                We hope you are doing well. This is a friendly reminder that you have 
                <strong style="color:#fca5a5;">{invoices.Count} unpaid invoice(s)</strong> 
                at Vehora that are overdue by more than one month.
              </div>
            </td>
          </tr>

          <!-- Outstanding Total -->
          <tr>
            <td style="background:#0b1825;padding:20px 40px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <table width="100%" cellpadding="0" cellspacing="0"
                     style="background:#1a0a0a;border:1px solid #7f1d1d;border-radius:10px;overflow:hidden;">
                <tr>
                  <td style="padding:20px 24px;">
                    <div style="font-size:11px;color:#94a3b8;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:6px;">Total Outstanding Balance</div>
                    <div style="font-size:32px;font-weight:900;color:#ef4444;">Rs. {totalOutstanding:F2}</div>
                  </td>
                  <td align="right" style="padding:20px 24px;">
                    <div style="font-size:11px;color:#94a3b8;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:6px;">Unpaid Invoices</div>
                    <div style="font-size:32px;font-weight:900;color:#fbbf24;">{invoices.Count}</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>

          <!-- Invoice Table -->
          <tr>
            <td style="background:#0b1825;padding:0 40px 24px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <div style="font-size:12px;color:#64748b;text-transform:uppercase;letter-spacing:1px;margin-bottom:12px;">Overdue Invoice Details</div>
              <table width="100%" cellpadding="0" cellspacing="0"
                     style="border:1px solid #1e3a5f;border-radius:10px;overflow:hidden;">
                <tr style="background:#0f2744;">
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:left;font-weight:600;">Invoice #</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:left;font-weight:600;">Date</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:right;font-weight:600;">Amount</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:center;font-weight:600;">Overdue By</th>
                </tr>
                {invoiceRows}
              </table>
            </td>
          </tr>

          <!-- Message -->
          <tr>
            <td style="background:#0b1825;padding:0 40px 28px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <div style="background:#0f2744;border-left:3px solid #4f46e5;border-radius:6px;padding:16px 20px;">
                <div style="font-size:14px;color:#cbd5e1;line-height:1.7;">
                  Please visit our service center at your earliest convenience to settle the outstanding balance. 
                  If you have already made the payment, kindly disregard this reminder.
                  <br/><br/>
                  For any queries, please contact us directly.
                </div>
              </div>
            </td>
          </tr>

          <!-- Footer -->
          <tr>
            <td style="background:linear-gradient(135deg,#0b1c30 0%,#1e3a5f 100%);
                        border-radius:0 0 16px 16px;padding:28px 40px;text-align:center;">
              <div style="font-size:13px;color:#64748b;margin-bottom:6px;">
                Thank you for choosing <strong style="color:#818cf8;">Vehora Logistics Pro</strong>
              </div>
              <div style="font-size:11px;color:#334155;">
                This is an automated reminder. Please do not reply to this email.
              </div>
            </td>
          </tr>

        </table>
      </td>
    </tr>
  </table>

</body>
</html>
""";
    }


    // ── Existing: HTML Builder for Invoice ────────────────────────────────────
    private static string BuildHtmlBody(SalesInvoiceResponse inv)
    {
        var sb = new StringBuilder();

        var itemRows = new StringBuilder();
        foreach (var item in inv.Items)
        {
            itemRows.Append($"""
                <tr>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;color:#e2e8f0;">{item.PartName}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:13px;color:#94a3b8;">{item.PartCategory}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;color:#e2e8f0;text-align:center;">{item.Quantity}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;color:#e2e8f0;text-align:right;">Rs. {item.UnitPrice:F2}</td>
                  <td style="padding:12px 16px;border-bottom:1px solid #1e2d42;font-size:14px;font-weight:700;color:#a5b4fc;text-align:right;">Rs. {item.TotalPrice:F2}</td>
                </tr>
            """);
        }

        var discountRow = inv.DiscountAmount > 0 ? $"""
            <tr>
              <td colspan="2" style="padding:8px 16px;font-size:13px;color:#6ee7b7;">
                <span style="display:inline-flex;align-items:center;gap:6px;vertical-align:middle;">
                  <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#6ee7b7" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="display:inline-block;vertical-align:middle;">
                    <polygon points="12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2"/>
                  </svg>
                  Loyalty Discount (10%)
                </span>
              </td>
              <td colspan="3" style="padding:8px 16px;font-size:14px;font-weight:700;color:#6ee7b7;text-align:right;">− Rs. {inv.DiscountAmount:F2}</td>
            </tr>
        """ : "";

        var paidBadge = inv.IsPaid
            ? """<span style="background:#064e3b;color:#6ee7b7;padding:4px 12px;border-radius:20px;font-size:12px;font-weight:700;">✓ PAID</span>"""
            : """<span style="background:#78350f;color:#fcd34d;padding:4px 12px;border-radius:20px;font-size:12px;font-weight:700;">⏳ CREDIT — UNPAID</span>""";

        sb.Append($"""
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width,initial-scale=1.0" />
  <title>Invoice #{inv.Id} — Vehora</title>
</head>
<body style="margin:0;padding:0;background-color:#060e1a;font-family:'Segoe UI',Arial,sans-serif;">

  <table width="100%" cellpadding="0" cellspacing="0" style="background:#060e1a;padding:40px 0;">
    <tr>
      <td align="center">
        <table width="620" cellpadding="0" cellspacing="0" style="max-width:620px;width:100%;">
          <tr>
            <td style="background:linear-gradient(135deg,#0b1c30 0%,#1e3a5f 100%);
                        border-radius:16px 16px 0 0;padding:36px 40px;">
              <table width="100%" cellpadding="0" cellspacing="0">
                <tr>
                  <td>
                    <div style="display:inline-flex;align-items:center;gap:12px;">
                        <div style="width:44px;height:44px;background:#4f46e5;border-radius:10px;
                                    display:inline-block;text-align:center;line-height:44px;">
                          <svg xmlns="http://www.w3.org/2000/svg" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="display:inline-block;vertical-align:middle;">
                            <path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/>
                          </svg>
                        </div>
                      <div style="display:inline-block;vertical-align:middle;margin-left:12px;">
                        <div style="font-size:22px;font-weight:900;color:#fff;letter-spacing:-0.5px;">Vehora</div>
                        <div style="font-size:10px;color:#818cf8;letter-spacing:3px;font-weight:700;text-transform:uppercase;">Logistics Pro</div>
                      </div>
                    </div>
                  </td>
                  <td align="right">
                    <div style="font-size:28px;font-weight:900;color:#fff;">Invoice</div>
                    <div style="font-size:16px;color:#818cf8;font-weight:700;"># {inv.Id}</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="background:#0f1e30;padding:20px 40px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <table width="100%" cellpadding="0" cellspacing="0">
                <tr>
                  <td width="33%">
                    <div style="font-size:10px;color:#64748b;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:4px;">Invoice Date</div>
                    <div style="font-size:14px;color:#e2e8f0;font-weight:600;">{inv.InvoiceDate:dd MMM yyyy}</div>
                  </td>
                  <td width="33%" align="center">
                    <div style="font-size:10px;color:#64748b;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:4px;">Payment Status</div>
                    <div>{paidBadge}</div>
                  </td>
                  <td width="33%" align="right">
                    <div style="font-size:10px;color:#64748b;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:4px;">Prepared By</div>
                    <div style="font-size:14px;color:#e2e8f0;font-weight:600;">{inv.CreatedByName}</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="background:#0b1825;padding:24px 40px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <table width="100%" cellpadding="0" cellspacing="0">
                <tr>
                  <td width="50%">
                    <div style="font-size:10px;color:#64748b;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:8px;">Billed To</div>
                    <div style="font-size:16px;font-weight:700;color:#f1f5f9;margin-bottom:2px;">{inv.CustomerName}</div>
                    <div style="font-size:13px;color:#94a3b8;">{inv.CustomerPhone}</div>
                  </td>
                  <td width="50%" align="right">
                    <div style="font-size:10px;color:#64748b;text-transform:uppercase;letter-spacing:1.5px;margin-bottom:8px;">Vehicle</div>
                    <div style="font-size:16px;font-weight:700;color:#f1f5f9;">{inv.VehicleNumber}</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="background:#0b1825;padding:0 40px 24px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <table width="100%" cellpadding="0" cellspacing="0" style="border:1px solid #1e3a5f;border-radius:10px;overflow:hidden;">
                <tr style="background:#0f2744;">
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:left;font-weight:600;">Part</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:left;font-weight:600;">Category</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:center;font-weight:600;">Qty</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:right;font-weight:600;">Unit Price</th>
                  <th style="padding:12px 16px;font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;text-align:right;font-weight:600;">Total</th>
                </tr>
                {itemRows}
              </table>
            </td>
          </tr>
          <tr>
            <td style="background:#0b1825;padding:0 40px 32px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <table width="100%" cellpadding="0" cellspacing="0" style="border:1px solid #1e3a5f;border-radius:10px;overflow:hidden;">
                <tr>
                  <td colspan="2" style="padding:8px 16px;font-size:13px;color:#94a3b8;border-bottom:1px solid #1e3a5f;">Subtotal</td>
                  <td style="padding:8px 16px;font-size:14px;font-weight:600;color:#e2e8f0;text-align:right;border-bottom:1px solid #1e3a5f;">Rs. {inv.SubTotal:F2}</td>
                </tr>
                {discountRow}
                <tr style="background:#0f2744;">
                  <td colspan="2" style="padding:16px;font-size:15px;font-weight:800;color:#fff;">Grand Total</td>
                  <td style="padding:16px;font-size:20px;font-weight:900;color:#818cf8;text-align:right;">Rs. {inv.TotalAmount:F2}</td>
                </tr>
              </table>
            </td>
          </tr>
          {(string.IsNullOrWhiteSpace(inv.Notes) ? "" : $"""
          <tr>
            <td style="background:#0b1825;padding:0 40px 24px;border-left:1px solid #1e3a5f;border-right:1px solid #1e3a5f;">
              <div style="background:#0f2744;border-left:3px solid #4f46e5;border-radius:6px;padding:12px 16px;">
                <div style="font-size:11px;color:#64748b;text-transform:uppercase;letter-spacing:1px;margin-bottom:4px;">Notes</div>
                <div style="font-size:13px;color:#cbd5e1;">{inv.Notes}</div>
              </div>
            </td>
          </tr>
          """)}
          <tr>
            <td style="background:linear-gradient(135deg,#0b1c30 0%,#1e3a5f 100%);
                        border-radius:0 0 16px 16px;padding:28px 40px;text-align:center;">
              <div style="font-size:13px;color:#64748b;margin-bottom:6px;">
                Thank you for choosing <strong style="color:#818cf8;">Vehora Logistics Pro</strong>
              </div>
              <div style="font-size:11px;color:#334155;">
                This is a system-generated invoice. Please retain it for your records.
              </div>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
""");

        return sb.ToString();
    }
}
