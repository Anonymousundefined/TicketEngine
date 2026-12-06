using System.Globalization;
using System.Text;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.Infrastructure.Services;

public sealed class PdfTicketGenerator : IPdfTicketGenerator
{
    public byte[] GenerateTicketPdf(BookingTicketPassDto pass)
    {
        // US Letter: 612 x 792 pt (origin bottom-left)
        const int left = 42;
        const int right = 570;
        const int width = right - left; // 528 pt

        var ops = new StringBuilder();

        // 1. Top Header Banner (y: 696..752)
        FillRect(ops, left, 696, width, 56, "0.06 0.09 0.16"); // Dark slate header (#0F172A)
        FillRect(ops, left, 692, width, 4, "0.31 0.27 0.90");  // Indigo accent bar (#4F46E5)

        DrawText(ops, "F2", 16, left + 18, 728, "1.00 1.00 1.00", "TICKETENGINE");
        DrawText(ops, "F1", 9,  left + 18, 710, "0.75 0.80 0.88", "OFFICIAL ELECTRONIC ENTRY PASS");

        DrawText(ops, "F2", 9,  right - 155, 728, "0.20 0.83 0.60", "STATUS: CONFIRMED");
        DrawText(ops, "F1", 9,  right - 155, 710, "0.85 0.88 0.94", $"PASS: {Truncate(pass.PassCode, 18)}");

        // 2. Event Summary Card (y: 604..676)
        FillRect(ops, left, 604, width, 72, "0.97 0.98 0.99");
        StrokeRect(ops, left, 604, width, 72, "0.82 0.85 0.90", 0.8);

        DrawText(ops, "F1", 8,  left + 16, 658, "0.39 0.45 0.55", "EVENT");
        DrawText(ops, "F2", 14, left + 16, 639, "0.06 0.09 0.16", Truncate(pass.EventTitle, 58));
        DrawText(ops, "F1", 10, left + 16, 617, "0.28 0.33 0.41",
            $"Venue: {Truncate(pass.Venue, 36)}   |   Starts: {pass.StartsAtUtc:ddd, MMM dd, yyyy  HH:mm 'UTC'}");

        // 3. Structured Ticket Details Table (y: 416..586)
        const int tableTop = 586;
        const int rowHeight = 28;
        const int labelX = left + 14;
        const int valueX = left + 175;

        var rows = new (string Label, string Value, bool HighlightValue)[]
        {
            ("SEAT ASSIGNMENT", pass.SeatLabel, true),
            ("AMOUNT PAID", $"INR {pass.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture)}", true),
            ("TICKET HOLDER", Truncate(string.IsNullOrWhiteSpace(pass.HolderName) ? "Ticket Holder" : pass.HolderName, 44), false),
            ("HOLDER EMAIL", Truncate(string.IsNullOrWhiteSpace(pass.HolderEmail) ? "-" : pass.HolderEmail, 48), false),
            ("BOOKING ID", pass.BookingId.ToString(), false),
            ("PAYMENT / IDEMPOTENCY REF", Truncate(pass.PaymentReference, 44), false),
            ("BOOKED AT (UTC)", pass.BookedAtUtc.ToString("yyyy-MM-dd  HH:mm:ss 'UTC'"), false)
        };

        int tableHeight = rows.Length * rowHeight;
        int tableBottom = tableTop - tableHeight;

        StrokeRect(ops, left, tableBottom, width, tableHeight, "0.82 0.85 0.90", 0.8);

        for (int i = 0; i < rows.Length; i++)
        {
            int rowTop = tableTop - (i * rowHeight);
            int rowBottom = rowTop - rowHeight;
            int textY = rowBottom + 10;

            if (i % 2 == 1)
            {
                FillRect(ops, left + 0.5, rowBottom + 0.5, width - 1, rowHeight - 1, "0.98 0.99 1.00");
            }

            if (i > 0)
            {
                DrawLine(ops, left, rowTop, right, rowTop, "0.88 0.90 0.93", 0.6);
            }

            DrawText(ops, "F2", 8.5, labelX, textY, "0.39 0.45 0.55", rows[i].Label);
            var valColor = rows[i].HighlightValue ? "0.19 0.25 0.65" : "0.09 0.13 0.20";
            var valFont = rows[i].HighlightValue ? "F2" : "F1";
            DrawText(ops, valFont, 10, valueX, textY, valColor, rows[i].Value);
        }

        // 4. Gate Entry & Verification Footer (y: 336..396)
        DrawDashedLine(ops, left, 396, right, 396, "0.65 0.70 0.78", 0.8);

        FillRect(ops, left, 336, width, 48, "0.95 0.97 1.00");
        StrokeRect(ops, left, 336, width, 48, "0.78 0.82 0.90", 0.8);

        DrawText(ops, "F2", 9.5, left + 14, 365, "0.19 0.25 0.65", "GATE ADMISSION INSTRUCTIONS");
        DrawText(ops, "F1", 9,   left + 14, 347, "0.28 0.33 0.41",
            $"Show Pass Code {Truncate(pass.PassCode, 18)} or Booking ID at entry. Keep this PDF for your records.");

        var contentBytes = Encoding.ASCII.GetBytes(ops.ToString());

        var objects = new List<byte[]>
        {
            Encoding.ASCII.GetBytes("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"),
            Encoding.ASCII.GetBytes("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n"),
            Encoding.ASCII.GetBytes(
                "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] " +
                "/Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n"),
            Encoding.ASCII.GetBytes("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n"),
            Encoding.ASCII.GetBytes("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n")
        };

        var header = Encoding.ASCII.GetBytes($"6 0 obj\n<< /Length {contentBytes.Length} >>\nstream\n");
        var footer = Encoding.ASCII.GetBytes("\nendstream\nendobj\n");
        var streamObj = new byte[header.Length + contentBytes.Length + footer.Length];
        Buffer.BlockCopy(header, 0, streamObj, 0, header.Length);
        Buffer.BlockCopy(contentBytes, 0, streamObj, header.Length, contentBytes.Length);
        Buffer.BlockCopy(footer, 0, streamObj, header.Length + contentBytes.Length, footer.Length);
        objects.Add(streamObj);

        using var ms = new MemoryStream();
        var pdfHeader = Encoding.ASCII.GetBytes("%PDF-1.4\n");
        ms.Write(pdfHeader, 0, pdfHeader.Length);

        var offsets = new long[objects.Count + 1];
        for (int i = 0; i < objects.Count; i++)
        {
            offsets[i + 1] = ms.Position;
            ms.Write(objects[i], 0, objects[i].Length);
        }

        var xrefStart = ms.Position;
        var xref = new StringBuilder();
        xref.AppendLine($"xref\n0 {objects.Count + 1}");
        xref.AppendLine("0000000000 65535 f ");
        for (int i = 1; i <= objects.Count; i++)
        {
            xref.AppendLine($"{offsets[i]:0000000000} 00000 n ");
        }
        xref.AppendLine($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>");
        xref.AppendLine($"startxref\n{xrefStart}\n%%EOF");

        var xrefBytes = Encoding.ASCII.GetBytes(xref.ToString());
        ms.Write(xrefBytes, 0, xrefBytes.Length);

        return ms.ToArray();
    }

    private static void FillRect(StringBuilder sb, double x, double y, double w, double h, string rgb)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine($"q {rgb} rg {x.ToString("0.##", inv)} {y.ToString("0.##", inv)} {w.ToString("0.##", inv)} {h.ToString("0.##", inv)} re f Q");
    }

    private static void StrokeRect(StringBuilder sb, double x, double y, double w, double h, string rgb, double lineWidth)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine($"q {rgb} RG {lineWidth.ToString("0.##", inv)} w {x.ToString("0.##", inv)} {y.ToString("0.##", inv)} {w.ToString("0.##", inv)} {h.ToString("0.##", inv)} re S Q");
    }

    private static void DrawLine(StringBuilder sb, double x1, double y1, double x2, double y2, string rgb, double lineWidth)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine($"q {rgb} RG {lineWidth.ToString("0.##", inv)} w {x1.ToString("0.##", inv)} {y1.ToString("0.##", inv)} m {x2.ToString("0.##", inv)} {y2.ToString("0.##", inv)} l S Q");
    }

    private static void DrawDashedLine(StringBuilder sb, double x1, double y1, double x2, double y2, string rgb, double lineWidth)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine($"q {rgb} RG {lineWidth.ToString("0.##", inv)} w [4 3] 0 d {x1.ToString("0.##", inv)} {y1.ToString("0.##", inv)} m {x2.ToString("0.##", inv)} {y2.ToString("0.##", inv)} l S Q");
    }

    private static void DrawText(StringBuilder sb, string font, double size, double x, double y, string rgb, string text)
    {
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine("BT");
        sb.AppendLine($"{rgb} rg");
        sb.AppendLine($"/{font} {size.ToString("0.##", inv)} Tf");
        sb.AppendLine($"1 0 0 1 {x.ToString("0.##", inv)} {y.ToString("0.##", inv)} Tm");
        sb.AppendLine($"({EscapePdfString(text)}) Tj");
        sb.AppendLine("ET");
    }

    private static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            return value;
        return value[..(maxLength - 3)] + "...";
    }

    private static string EscapePdfString(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (char ch in input)
        {
            char c = ch <= 127 ? ch : '?';
            if (c is '\\' or '(' or ')')
                sb.Append('\\');
            if (c >= 32)
                sb.Append(c);
        }
        return sb.ToString();
    }
}
