using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using VehoraBackend.DTOs;

namespace VehoraBackend.Services;

/// <summary>
/// Generates PDF documents server-side using QuestPDF.
/// Mirrors the dark-themed HTML email style used in EmailService.
/// </summary>
public class PdfService
{
    // Brand colors matching the dark HTML email theme
    private static readonly string BrandDark = "#0b1c30";
    private static readonly string BrandDeep = "#060e1a";
    private static readonly string BrandMid = "#0f1e30";
    private static readonly string BrandPanel = "#0b1825";
    private static readonly string BrandBorder = "#1e3a5f";
    private static readonly string BrandAccent = "#4f46e5";   // indigo
    private static readonly string BrandViolet = "#818cf8";
    private static readonly string TextPrimary = "#e2e8f0";
    private static readonly string TextMuted = "#94a3b8";
    private static readonly string TextDim = "#64748b";
    private static readonly string GreenPaid = "#6ee7b7";
    private static readonly string GreenBg = "#064e3b";
    private static readonly string AmberUnpaid = "#fcd34d";
    private static readonly string AmberBg = "#78350f";

    private static QuestPDF.Infrastructure.Color C(string hex) =>
        QuestPDF.Infrastructure.Color.FromHex(hex.TrimStart('#'));

    public PdfService()
    {
        // QuestPDF community license — free for open source / small business
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>
    /// Generates a sales invoice PDF as a byte array.
    /// Matches the dark-themed HTML email style.
    /// </summary>
    public byte[] GenerateInvoicePdf(SalesInvoiceResponse inv)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontColor(C(TextPrimary)));
                page.Background().Background(C(BrandDeep));

                page.Content().Column(col =>
                {
                    // ── Header ─────────────────────────────────────────────
                    col.Item().Background(C(BrandDark)).Padding(32).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Row(logoRow =>
                            {
                                logoRow.ConstantItem(36).Background(C(BrandAccent))
                                    .AlignCenter().AlignMiddle()
                                    .Text("V").Bold().FontSize(18).FontColor(Colors.White);

                                logoRow.ConstantItem(8);

                                logoRow.RelativeItem().Column(brand =>
                                {
                                    brand.Item().Text("Vehora")
                                        .Bold().FontSize(20).FontColor(Colors.White);
                                    brand.Item().Text("LOGISTICS PRO")
                                        .FontSize(8).FontColor(C(BrandViolet))
                                        .LetterSpacing(2);
                                });
                            });
                        });

                        row.RelativeItem().AlignRight().Column(right =>
                        {
                            right.Item().AlignRight()
                                .Text("INVOICE").Bold().FontSize(24).FontColor(Colors.White);
                            right.Item().AlignRight()
                                .Text($"# {inv.Id}").FontSize(15).FontColor(C(BrandViolet)).Bold();
                        });
                    });

                    // ── Meta Row (date, status, prepared by) ───────────────
                    col.Item().Background(C(BrandMid)).Padding(20).PaddingLeft(32).PaddingRight(32)
                        .Row(meta =>
                        {
                            // Invoice Date
                            meta.RelativeItem().Column(c =>
                            {
                                c.Item().Text("INVOICE DATE")
                                    .FontSize(8).FontColor(C(TextDim)).LetterSpacing(1);
                                c.Item().Text(inv.InvoiceDate.ToString("dd MMM yyyy"))
                                    .FontSize(13).FontColor(C(TextPrimary)).Bold();
                            });

                            // Payment Status
                            meta.RelativeItem().AlignCenter().Column(c =>
                            {
                                c.Item().AlignCenter().Text("PAYMENT STATUS")
                                    .FontSize(8).FontColor(C(TextDim)).LetterSpacing(1);
                                c.Item().AlignCenter().Element(e =>
                                {
                                    if (inv.IsPaid)
                                        e.Background(C(GreenBg)).Padding(4).PaddingLeft(10).PaddingRight(10)
                                            .Text("✓  PAID").Bold().FontSize(11).FontColor(C(GreenPaid));
                                    else
                                        e.Background(C(AmberBg)).Padding(4).PaddingLeft(10).PaddingRight(10)
                                            .Text("⏳  CREDIT — UNPAID").Bold().FontSize(11).FontColor(C(AmberUnpaid));
                                });
                            });

                            // Prepared By
                            meta.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Text("PREPARED BY")
                                    .FontSize(8).FontColor(C(TextDim)).LetterSpacing(1);
                                c.Item().AlignRight().Text(inv.CreatedByName)
                                    .FontSize(13).FontColor(C(TextPrimary)).Bold();
                            });
                        });

                    // ── Billed To / Vehicle ────────────────────────────────
                    col.Item().Background(C(BrandPanel)).Padding(24).PaddingLeft(32).PaddingRight(32)
                        .Row(bill =>
                        {
                            bill.RelativeItem().Column(c =>
                            {
                                c.Item().Text("BILLED TO")
                                    .FontSize(8).FontColor(C(TextDim)).LetterSpacing(1);
                                c.Item().Text(inv.CustomerName)
                                    .Bold().FontSize(16).FontColor(Colors.White);
                                c.Item().Text(inv.CustomerPhone)
                                    .FontSize(12).FontColor(C(TextMuted));
                            });

                            bill.RelativeItem().AlignRight().Column(c =>
                            {
                                c.Item().AlignRight().Text("VEHICLE")
                                    .FontSize(8).FontColor(C(TextDim)).LetterSpacing(1);
                                c.Item().AlignRight().Text(inv.VehicleNumber)
                                    .Bold().FontSize(16).FontColor(Colors.White);
                            });
                        });

                    // ── Items Table ────────────────────────────────────────
                    col.Item().Background(C(BrandPanel)).PaddingLeft(32).PaddingRight(32).PaddingBottom(24)
                        .Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(3);   // Part
                                cols.RelativeColumn(2);   // Category
                                cols.ConstantColumn(40);  // Qty
                                cols.RelativeColumn(2);   // Unit Price
                                cols.RelativeColumn(2);   // Total
                            });

                            // Table Header
                            static IContainer HeaderCell(IContainer c) =>
                                c.Background(QuestPDF.Infrastructure.Color.FromHex("0f2744"))
                                 .Padding(10).PaddingLeft(12);

                            table.Header(h =>
                            {
                                h.Cell().Element(HeaderCell)
                                    .Text("PART").FontSize(9).FontColor(C(TextDim)).Bold().LetterSpacing(1);
                                h.Cell().Element(HeaderCell)
                                    .Text("CATEGORY").FontSize(9).FontColor(C(TextDim)).Bold().LetterSpacing(1);
                                h.Cell().Element(HeaderCell).AlignCenter()
                                    .Text("QTY").FontSize(9).FontColor(C(TextDim)).Bold().LetterSpacing(1);
                                h.Cell().Element(HeaderCell).AlignRight()
                                    .Text("UNIT PRICE").FontSize(9).FontColor(C(TextDim)).Bold().LetterSpacing(1);
                                h.Cell().Element(HeaderCell).AlignRight()
                                    .Text("TOTAL").FontSize(9).FontColor(C(TextDim)).Bold().LetterSpacing(1);
                            });

                            // Rows
                            bool alternate = false;
                            foreach (var item in inv.Items)
                            {
                                var rowBg = alternate ? "#0d2038" : BrandPanel;
                                alternate = !alternate;

                                static IContainer BodyCell(IContainer c, string bg) =>
                                    c.Background(QuestPDF.Infrastructure.Color.FromHex(bg.TrimStart('#')))
                                     .BorderBottom(1).BorderColor(QuestPDF.Infrastructure.Color.FromHex("1e2d42"))
                                     .Padding(10).PaddingLeft(12);

                                table.Cell().Element(c => BodyCell(c, rowBg))
                                    .Text(item.PartName).FontSize(12).FontColor(C(TextPrimary));
                                table.Cell().Element(c => BodyCell(c, rowBg))
                                    .Text(item.PartCategory).FontSize(11).FontColor(C(TextMuted));
                                table.Cell().Element(c => BodyCell(c, rowBg)).AlignCenter()
                                    .Text(item.Quantity.ToString()).FontSize(12).FontColor(C(TextPrimary));
                                table.Cell().Element(c => BodyCell(c, rowBg)).AlignRight()
                                    .Text($"Rs. {item.UnitPrice:F2}").FontSize(12).FontColor(C(TextPrimary));
                                table.Cell().Element(c => BodyCell(c, rowBg)).AlignRight()
                                    .Text($"Rs. {item.TotalPrice:F2}").Bold().FontSize(12)
                                    .FontColor(C(BrandViolet));
                            }
                        });

                    // ── Totals ─────────────────────────────────────────────
                    col.Item().Background(C(BrandPanel)).PaddingLeft(32).PaddingRight(32).PaddingBottom(24)
                        .AlignRight().Width(260).Column(totals =>
                        {
                            totals.Item().BorderBottom(1).BorderColor(C(BrandBorder))
                                .PaddingBottom(6).PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text("Subtotal")
                                        .FontSize(13).FontColor(C(TextMuted));
                                    r.RelativeItem().AlignRight()
                                        .Text($"Rs. {inv.SubTotal:F2}")
                                        .FontSize(13).FontColor(C(TextPrimary));
                                });

                            if (inv.DiscountAmount > 0)
                            {
                                totals.Item().BorderBottom(1).BorderColor(C(BrandBorder))
                                    .PaddingBottom(6).PaddingTop(4).Row(r =>
                                    {
                                        r.RelativeItem()
                                            .Text("Loyalty Discount (10%)")
                                            .FontSize(13).FontColor(C(GreenPaid));
                                        r.RelativeItem().AlignRight()
                                            .Text($"- Rs. {inv.DiscountAmount:F2}")
                                            .Bold().FontSize(13).FontColor(C(GreenPaid));
                                    });
                            }

                            totals.Item().Background(C(BrandMid)).Padding(12).Row(r =>
                            {
                                r.RelativeItem().Text("Grand Total")
                                    .Bold().FontSize(15).FontColor(Colors.White);
                                r.RelativeItem().AlignRight()
                                    .Text($"Rs. {inv.TotalAmount:F2}")
                                    .Bold().FontSize(18).FontColor(C(BrandViolet));
                            });
                        });

                    // ── Notes ──────────────────────────────────────────────
                    if (!string.IsNullOrWhiteSpace(inv.Notes))
                    {
                        col.Item().Background(C(BrandPanel)).PaddingLeft(32).PaddingRight(32).PaddingBottom(16)
                            .BorderLeft(3).BorderColor(C(BrandAccent)).PaddingLeft(16).Column(n =>
                            {
                                n.Item().Text("NOTES").FontSize(9).FontColor(C(TextDim)).LetterSpacing(1);
                                n.Item().Text(inv.Notes).FontSize(12).FontColor(C(TextPrimary));
                            });
                    }

                    // ── Footer ─────────────────────────────────────────────
                    col.Item().Background(C(BrandDark)).Padding(24).AlignCenter().Column(f =>
                    {
                        f.Item().AlignCenter()
                            .Text("Thank you for choosing Vehora Logistics Pro")
                            .FontSize(12).FontColor(C(TextDim));
                        f.Item().AlignCenter()
                            .Text("This is a system-generated invoice. Please retain for your records.")
                            .FontSize(10).FontColor(C("#334155"));
                    });
                });
            });
        }).GeneratePdf();
    }
}