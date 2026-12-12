using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BeamTextileERP.Shared.Services;

public sealed record WebInvoicePdfLine(
    string Code,
    string ItemName,
    string Unit,
    decimal Quantity,
    decimal Rate,
    decimal Amount);

public static class WebExportHelper
{
    public static byte[] BuildExcel(
        string sheetName,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var workbook = new XLWorkbook();
        var safeName = sheetName.Length > 31 ? sheetName[..31] : sheetName;
        var ws = workbook.Worksheets.Add(safeName);

        for (var col = 0; col < headers.Count; col++)
        {
            var cell = ws.Cell(1, col + 1);
            cell.Value = headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#173B57");
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (var rowIdx = 0; rowIdx < rows.Count; rowIdx++)
        {
            var row = rows[rowIdx];
            for (var col = 0; col < row.Count; col++)
            {
                var cell = ws.Cell(rowIdx + 2, col + 1);
                if (decimal.TryParse(row[col], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var numeric))
                    cell.Value = numeric;
                else
                    cell.Value = row[col];
            }
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public static byte[] BuildTablePdf(
        string title,
        string subtitle,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(col =>
                {
                    col.Item().Text("BEAM TEXTILE ERP").FontSize(11).Bold().FontColor("#173B57");
                    col.Item().Text(title).FontSize(16).Bold();
                    col.Item().Text(subtitle).FontSize(9).FontColor("#5E6C7B");
                });

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        for (var i = 0; i < headers.Count; i++)
                            columns.RelativeColumn();
                    });

                    table.Header(header =>
                    {
                        foreach (var h in headers)
                        {
                            header.Cell().Background("#173B57").Padding(5)
                                .Text(h).Bold().FontColor(Colors.White);
                        }
                    });

                    foreach (var row in rows)
                    {
                        foreach (var cell in row)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5)
                                .Text(cell);
                        }
                    }
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Generated on " + DateTime.UtcNow.ToString("dd-MMM-yyyy HH:mm") + " UTC  |  Page ");
                    x.CurrentPageNumber();
                });
            });
        }).GeneratePdf();
    }

    public static byte[] BuildInvoicePdf(
        string companyName,
        string companyNtn,
        string companyStrn,
        string documentTitle,
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        string partyLabel,
        string partyName,
        string partyAddress,
        decimal subtotal,
        decimal taxRate,
        decimal taxAmount,
        decimal total,
        decimal paidOrReceived,
        string status,
        IReadOnlyList<WebInvoicePdfLine> lines)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(header =>
                {
                    header.Item().Text(companyName).FontSize(18).Bold().FontColor("#173B57");
                    header.Item().Text($"NTN: {companyNtn}  |  STRN: {companyStrn}").FontSize(8).FontColor("#5E6C7B");
                    header.Item().PaddingTop(12).Text(documentTitle).FontSize(15).Bold();
                });

                page.Content().Column(content =>
                {
                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });
                        table.Cell().Column(party =>
                        {
                            party.Item().Text(partyLabel).Bold().FontColor("#173B57");
                            party.Item().Text(partyName).SemiBold();
                            if (!string.IsNullOrWhiteSpace(partyAddress)) party.Item().Text(partyAddress);
                        });
                        table.Cell().AlignRight().Column(details =>
                        {
                            details.Item().Text($"Invoice #: {invoiceNumber}").SemiBold();
                            details.Item().Text($"Invoice Date: {invoiceDate:dd-MMM-yyyy}");
                            details.Item().Text($"Due Date: {dueDate:dd-MMM-yyyy}");
                            details.Item().Text($"Status: {status}");
                        });
                    });

                    content.Item().PaddingTop(14).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(3f);
                            columns.RelativeColumn(1f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1.2f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(h =>
                        {
                            foreach (var label in new[] { "Code", "Item", "Unit", "Qty", "Rate", "Amount" })
                                h.Cell().Background("#173B57").Padding(6).Text(label).Bold().FontColor(Colors.White);
                        });

                        foreach (var line in lines)
                        {
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).Text(line.Code);
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).Text(line.ItemName);
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).Text(line.Unit);
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).AlignRight().Text(line.Quantity.ToString("N2"));
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).AlignRight().Text(line.Rate.ToString("N2"));
                            table.Cell().BorderBottom(1).BorderColor("#E2E8ED").Padding(5).AlignRight().Text(line.Amount.ToString("N2"));
                        }
                    });

                    content.Item().PaddingTop(16).AlignRight().Width(240).Table(totals =>
                    {
                        totals.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });

                        void Row(string label, string val, bool bold = false)
                        {
                            var t1 = totals.Cell().Padding(3).Text(label);
                            var t2 = totals.Cell().Padding(3).AlignRight().Text(val);
                            if (bold)
                            {
                                t1.Bold();
                                t2.Bold();
                            }
                        }

                        Row("Subtotal", $"PKR {subtotal:N2}");
                        Row($"Tax ({taxRate:N2}%)", $"PKR {taxAmount:N2}");
                        Row("Grand Total", $"PKR {total:N2}", true);
                        Row("Paid / Received", $"PKR {paidOrReceived:N2}");
                        Row("Balance", $"PKR {Math.Max(0m, total - paidOrReceived):N2}", true);
                    });
                });

                page.Footer().AlignCenter().Text("Generated by Beam Textile ERP").FontSize(8).FontColor("#5E6C7B");
            });
        }).GeneratePdf();
    }
}
