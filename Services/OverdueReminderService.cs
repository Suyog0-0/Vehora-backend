using Microsoft.EntityFrameworkCore;
using VehoraBackend.Data;

namespace VehoraBackend.Services;

/// <summary>
/// Background service that runs every 24 hours and sends
/// email reminders to customers with unpaid invoices older than 1 month.
/// Only sends once per invoice — tracks sent status using EmailSent field.
/// </summary>
public class OverdueReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueReminderService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(24);

    public OverdueReminderService(
        IServiceScopeFactory scopeFactory,
        ILogger<OverdueReminderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Overdue Reminder Service started.");

        // Wait 30 seconds after startup before first run
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await SendOverdueRemindersAsync();
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task SendOverdueRemindersAsync()
    {
        _logger.LogInformation("Checking for overdue invoices at {Time}", DateTime.UtcNow);

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<EmailService>();

        var cutoffDate = DateTime.UtcNow.AddMonths(-1);

        // Only get invoices that are:
        // 1. Unpaid
        // 2. Older than 1 month
        // 3. Reminder NOT yet sent (EmailSent = false)
        var overdueInvoices = await db.SalesInvoices
            .Include(s => s.Customer)
            .Where(s => !s.IsPaid
                     && s.InvoiceDate.ToUniversalTime() < cutoffDate
                     && !s.EmailSent)
            .ToListAsync();

        if (!overdueInvoices.Any())
        {
            _logger.LogInformation("No new overdue invoices to remind. All caught up.");
            return;
        }

        // Group by customer so one customer gets one email with all their overdue invoices
        var grouped = overdueInvoices
            .GroupBy(s => s.Customer)
            .ToList();

        _logger.LogInformation(
            "Found {CustomerCount} customer(s) with new overdue invoices. Sending reminders...",
            grouped.Count);

        foreach (var group in grouped)
        {
            var customer = group.Key;

            if (customer == null || string.IsNullOrWhiteSpace(customer.Email))
            {
                _logger.LogWarning("Skipping customer with no email.");
                continue;
            }

            try
            {
                await emailService.SendOverdueReminderAsync(customer, group.ToList());

                // Mark all invoices in this group as reminder sent
                foreach (var invoice in group)
                {
                    invoice.EmailSent = true;
                    invoice.EmailSentAt = DateTime.UtcNow;
                    invoice.EmailSentTo = customer.Email;
                }

                await db.SaveChangesAsync();

                _logger.LogInformation(
                    "Reminder sent to {CustomerName} ({Email}) for {Count} overdue invoice(s). Marked as sent.",
                    customer.FullName, customer.Email, group.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send reminder to {Email}.", customer.Email);
            }
        }

        _logger.LogInformation("Overdue reminder job completed at {Time}.", DateTime.UtcNow);
    }
}
