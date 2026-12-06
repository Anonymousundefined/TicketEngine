using System.Globalization;
using System.Text;
using TicketEngine.Application.DTOs;
using TicketEngine.Application.Interfaces;

namespace TicketEngine.Infrastructure.Services;

public sealed class PdfTicketGenerator : IPdfTicketGenerator
{
    public byte[] GenerateTicketPdf(BookingTicketPassDto pass)
    {
        var lines = new List<(string Font, int Size, int X, int Y, string Text)>
        {
            ("F2", 18, 48, 760, "TICKETENGINE - OFFICIAL E-TICKET"),
            ("F1", 10, 48, 740, $"Pass Code: {pass.PassCode}    |    Booking ID: {pass.BookingId}"),
            ("F2", 14, 48, 702, Truncate(pass.EventTitle, 64)),
            ("F1", 11, 48, 682, $"Venue: {Truncate(pass.Venue, 68)}"),
            ("F1", 11, 48, 664, $"Event Time (UTC): {pass.StartsAtUtc:ddd, MMM dd, yyyy  HH:mm 'UTC'}"),
            ("F2", 12, 48, 632, $"Seat: {pass.SeatLabel}    |    Amount Paid: INR {pass.AmountPaid.ToString("0.00", CultureInfo.InvariantCulture)}"),
            ("F1", 10, 48, 610, $"Ticket Holder: {Truncate(pass.HolderName, 36)} ({Truncate(pass.HolderEmail, 36)})"),
            ("F1", 10, 48, 592, $"Payment / Idempotency Ref: {Truncate(pass.PaymentReference, 56)}"),
            ("F1", 10, 48, 574, $"Booked At (UTC): {pass.BookedAtUtc:yyyy-MM-dd HH:mm:ss 'UTC'}"),
            ("F1", 9,  48, 536, "Present this e-ticket pass or Pass Code at entry. Keep your Booking ID handy for support.")
        };

        var streamBuilder = new StringBuilder();
        streamBuilder.AppendLine("BT");
        foreach (var (font, size, x, y, text) in lines)
        {
            streamBuilder.AppendLine($"/{font} {size} Tf");
            streamBuilder.AppendLine($"1 0 0 1 {x} {y} Tm");
            streamBuilder.AppendLine($"({EscapePdfString(text)}) Tj");
        }
        streamBuilder.AppendLine("ET");
        var contentBytes = Encoding.ASCII.GetBytes(streamBuilder.ToString());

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
