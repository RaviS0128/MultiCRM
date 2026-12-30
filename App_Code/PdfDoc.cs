using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Minimal PDF writer (A4, Helvetica). No external library needed.
// Text is limited to Latin-1 letters; other characters are shown as "?".
public class PdfDoc
{
    public const double PageWidth = 595;
    public const double PageHeight = 842;

    // Helvetica glyph widths (per 1000 units) for character codes 32..255
    static readonly int[] RegularWidths = { 278,278,355,556,556,889,667,191,333,333,389,584,278,333,278,278,556,556,556,556,556,556,556,556,556,556,278,278,584,584,584,556,1015,667,667,722,722,667,611,778,722,278,500,667,556,833,722,778,667,778,722,667,611,722,667,944,667,667,611,278,278,278,469,556,333,556,556,500,556,556,278,556,556,222,222,500,222,833,556,556,556,556,333,500,278,556,500,722,500,500,500,334,260,334,584,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,556,333,556,556,556,556,260,556,333,737,370,556,584,333,737,333,400,584,333,333,333,556,537,278,333,333,365,556,834,834,834,611,667,667,667,667,667,667,1000,722,667,667,667,667,278,278,278,278,722,722,778,778,778,778,778,584,778,722,722,722,722,667,667,611,556,556,556,556,556,556,889,500,556,556,556,556,278,278,278,278,556,556,556,556,556,556,556,584,611,556,556,556,556,500,556,500 };
    static readonly int[] BoldWidths = { 278,333,474,556,556,889,722,238,333,333,389,584,278,333,278,278,556,556,556,556,556,556,556,556,556,556,333,333,584,584,584,611,975,722,722,722,722,667,611,778,722,278,556,722,611,833,722,778,667,778,722,667,611,722,667,944,667,667,611,333,278,333,584,556,333,556,611,556,611,556,333,611,611,278,278,556,278,889,611,611,611,611,389,556,333,611,556,778,556,556,500,389,280,389,584,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,611,333,556,556,556,556,280,556,333,737,370,556,584,333,737,333,400,584,333,333,333,611,556,278,333,333,365,556,834,834,834,611,722,722,722,722,722,722,1000,722,667,667,667,667,278,278,278,278,722,722,778,778,778,778,778,584,778,722,722,722,722,667,667,611,556,556,556,556,556,556,889,556,556,556,556,556,278,278,278,278,611,611,611,611,611,611,611,584,611,611,611,611,611,556,611,556 };

    readonly List<StringBuilder> pages = new List<StringBuilder>();
    StringBuilder current;

    public PdfDoc() { NewPage(); }

    public int PageCount { get { return pages.Count; } }

    public void NewPage()
    {
        current = new StringBuilder();
        pages.Add(current);
    }

    static string Num(double v)
    {
        return v.ToString("0.##", CultureInfo.InvariantCulture);
    }

    // Keep only characters the font can show
    static string Clean(string s)
    {
        if (s == null) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch == '\t') sb.Append(' ');
            else if (ch >= 32 && ch <= 126) sb.Append(ch);
            else if (ch >= 161 && ch <= 255) sb.Append(ch);
            else if (ch == 160) sb.Append(' ');
            else sb.Append('?');
        }
        return sb.ToString();
    }

    public static double Width(string text, double size, bool bold)
    {
        var table = bold ? BoldWidths : RegularWidths;
        double w = 0;
        foreach (var ch in Clean(text)) w += table[ch - 32];
        return w * size / 1000.0;
    }

    // y is measured from the top of the page
    public void Text(double x, double y, double size, bool bold, string text)
    {
        var t = Clean(text).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        current.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(Num(size)).Append(" Tf ")
            .Append(Num(x)).Append(' ').Append(Num(PageHeight - y)).Append(" Td (").Append(t).Append(") Tj ET\n");
    }

    public void TextRight(double xRight, double y, double size, bool bold, string text)
    {
        Text(xRight - Width(text, size, bold), y, size, bold, text);
    }

    public void Line(double x1, double y1, double x2, double y2, double width, double gray)
    {
        current.Append(Num(gray)).Append(" G ").Append(Num(width)).Append(" w ")
            .Append(Num(x1)).Append(' ').Append(Num(PageHeight - y1)).Append(" m ")
            .Append(Num(x2)).Append(' ').Append(Num(PageHeight - y2)).Append(" l S\n");
    }

    public void FillRect(double x, double yTop, double w, double h, double r, double g, double b)
    {
        current.Append(Num(r)).Append(' ').Append(Num(g)).Append(' ').Append(Num(b)).Append(" rg ")
            .Append(Num(x)).Append(' ').Append(Num(PageHeight - yTop - h)).Append(' ').Append(Num(w)).Append(' ').Append(Num(h)).Append(" re f\n");
        current.Append("0 g\n");
    }

    // Splits text into lines that fit the width (explicit line breaks are kept)
    public static List<string> Wrap(string text, double maxWidth, double size, bool bold)
    {
        var lines = new List<string>();
        foreach (var rawPara in (text ?? "").Replace("\r", "").Split('\n'))
        {
            var para = Clean(rawPara);
            var line = "";
            foreach (var word in para.Split(' '))
            {
                var w = word;
                // break very long words
                while (Width(w, size, bold) > maxWidth && w.Length > 1)
                {
                    int cut = w.Length - 1;
                    while (cut > 1 && Width(w.Substring(0, cut), size, bold) > maxWidth) cut--;
                    if (line.Length > 0) { lines.Add(line); line = ""; }
                    lines.Add(w.Substring(0, cut));
                    w = w.Substring(cut);
                }
                var candidate = line.Length == 0 ? w : line + " " + w;
                if (Width(candidate, size, bold) <= maxWidth || line.Length == 0) line = candidate;
                else { lines.Add(line); line = w; }
            }
            lines.Add(line);
        }
        return lines;
    }

    public byte[] ToBytes()
    {
        var latin1 = Encoding.GetEncoding(28591);
        var offsets = new List<long>();
        using (var ms = new MemoryStream())
        {
            Action<string> write = s => { var b = latin1.GetBytes(s); ms.Write(b, 0, b.Length); };
            write("%PDF-1.4\n");

            // object numbers: 1 catalog, 2 pages, 3 regular font, 4 bold font, then page/content pairs
            int count = pages.Count;
            var kids = new StringBuilder();
            for (int i = 0; i < count; i++) kids.Append(5 + i * 2).Append(" 0 R ");

            Action<string> obj = body => { offsets.Add(ms.Position); write((offsets.Count) + " 0 obj\n" + body + "\nendobj\n"); };
            obj("<< /Type /Catalog /Pages 2 0 R >>");
            obj("<< /Type /Pages /Kids [ " + kids + "] /Count " + count + " >>");
            obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
            for (int i = 0; i < count; i++)
            {
                int contentNo = 6 + i * 2;
                obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents " + contentNo + " 0 R >>");
                var content = latin1.GetBytes(pages[i].ToString());
                offsets.Add(ms.Position);
                write(contentNo + " 0 obj\n<< /Length " + content.Length + " >>\nstream\n");
                ms.Write(content, 0, content.Length);
                write("\nendstream\nendobj\n");
            }

            long xref = ms.Position;
            write("xref\n0 " + (offsets.Count + 1) + "\n0000000000 65535 f \n");
            foreach (var o in offsets) write(o.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
            write("trailer\n<< /Size " + (offsets.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
            return ms.ToArray();
        }
    }
}
