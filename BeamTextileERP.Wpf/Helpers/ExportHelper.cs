using System.IO;
using ClosedXML.Excel;
using Microsoft.Win32;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BeamTextileERP.Wpf.Helpers;

public sealed record InvoicePdfLine(string Code, string ItemName, string Unit, decimal Quantity, decimal Rate, decimal Amount);

public static class ExportHelper
{
    public static string? PromptSavePath(string defaultFileName, string filter)
    {
        var dialog = new SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public static void ExportToExcel(
        string filePath,
        string sheetName,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(sheetName.Length > 31 ? sheetName[..31] : sheetName);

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
                if (decimal.TryParse(row[col], out var numeric))
                    cell.Value = numeric;
                else
                    cell.Value = row[col];
            }
        }

        ws.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }

    public static void ExportToPdf(
        string filePath,
        string title,
        string subtitle,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        Document.Create(container =>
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
                    x.Span("Generated on " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") + "  |  Page ");
                    x.CurrentPageNumber();
                });
            });
        }).GeneratePdf(filePath);
    }

    public static void ExportInvoiceToPdf(
        string filePath,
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
        IReadOnlyList<InvoicePdfLine> lines)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        Document.Create(container =>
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
                            columns.ConstantColumn(55);
                            columns.RelativeColumn(3);
                            columns.ConstantColumn(55);
                            columns.ConstantColumn(70);
                            columns.ConstantColumn(80);
                            columns.ConstantColumn(85);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#173B57").Padding(5).Text("Code").Bold().FontColor(Colors.White);
                            header.Cell().Background("#173B57").Padding(5).Text("Item").Bold().FontColor(Colors.White);
                            header.Cell().Background("#173B57").Padding(5).Text("Unit").Bold().FontColor(Colors.White);
                            header.Cell().Background("#173B57").Padding(5).Text("Quantity").Bold().FontColor(Colors.White);
                            header.Cell().Background("#173B57").Padding(5).Text("Rate").Bold().FontColor(Colors.White);
                            header.Cell().Background("#173B57").Padding(5).Text("Amount").Bold().FontColor(Colors.White);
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

                    content.Item().PaddingTop(12).AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Subtotal: PKR {subtotal:N2}");
                        totals.Item().Text($"Tax ({taxRate:N2}%): PKR {taxAmount:N2}");
                        totals.Item().PaddingTop(4).Text($"Grand Total: PKR {total:N2}").FontSize(12).Bold();
                        totals.Item().Text($"Paid / Received: PKR {paidOrReceived:N2}");
                        totals.Item().Text($"Balance: PKR {(total - paidOrReceived):N2}").Bold();
                    });
                });

                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("Generated on " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") + "  |  Page ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf(filePath);
    }
}
