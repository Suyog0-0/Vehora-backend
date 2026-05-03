using System.Net;
using System.Net.Mail;
using System.Text;
using VehoraBackend.DTOs;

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

    public async Task SendInvoiceEmailAsync(SalesInvoiceResponse invoice, string toEmail)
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

        await client.SendMailAsync(mail);
        _logger.LogInformation("Invoice #{InvoiceId} email sent to {Email}", invoice.Id, toEmail);
    }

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
              <td colspan="2" style="padding:8px 16px;font-size:13px;color:#6ee7b7;">🎉 Loyalty Discount (10%)</td>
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
                                  display:inline-block;text-align:center;line-height:44px;
                                  font-size:22px;">🔧</div>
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
                <!-- thead -->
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