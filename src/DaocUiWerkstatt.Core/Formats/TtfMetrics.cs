namespace DaocUiWerkstatt.Core.Formats;

/// <summary>
/// Liest die Zeilenhöhe (in em) direkt aus den <c>head</c>- und
/// <c>hhea</c>-Tabellen einer TTF. Portiert aus <c>ttfLineHeight</c>.
///
/// Hintergrund (siehe docs/ARCHITEKTUR.md, §3.4): In DAoC ist
/// <c>&lt;TTFFont&gt;&lt;Height&gt;</c> die Zeilenhöhe in Pixeln, nicht
/// die Schriftgröße. Die tatsächliche Schriftgröße ergibt sich als
/// <c>Height / Zeilenhöhe</c>, wobei die Zeilenhöhe hier aus den
/// TTF-Metriken kommt: <c>(ascender - descender + lineGap) / unitsPerEm</c>.
/// Ohne diese Umrechnung wird alles ~25 % zu groß gezeichnet.
/// </summary>
public static class TtfMetrics
{
    /// <returns>
    /// Zeilenhöhe in em (typisch ~1,3) oder 0, wenn die Datei nicht
    /// lesbar ist oder das Ergebnis außerhalb des Plausibilitätsbands
    /// (0,5..4) liegt.
    /// </returns>
    public static double LineHeightEm(byte[] buf)
    {
        try
        {
            if (buf.Length < 12) return 0;
            int num = U16(buf, 4);
            int head = 0, hhea = 0;
            for (int i = 0; i < num; i++)
            {
                int o = 12 + i * 16;
                if (o + 12 > buf.Length) break;
                string tag = "" + (char)buf[o] + (char)buf[o + 1] + (char)buf[o + 2] + (char)buf[o + 3];
                if (tag == "head") head = (int)U32(buf, o + 8);
                else if (tag == "hhea") hhea = (int)U32(buf, o + 8);
            }
            if (head == 0 || hhea == 0) return 0;

            int upem = U16(buf, head + 18);
            int asc = I16(buf, hhea + 4);
            int desc = I16(buf, hhea + 6);
            int gap = I16(buf, hhea + 8);
            if (upem == 0) return 0;

            double lh = (asc - desc + gap) / (double)upem;
            return (lh > 0.5 && lh < 4) ? lh : 0;
        }
        catch
        {
            return 0;
        }
    }

    // TTF-Tabellen sind big-endian.
    private static int U16(byte[] b, int o) => (b[o] << 8) | b[o + 1];

    private static short I16(byte[] b, int o) => (short)((b[o] << 8) | b[o + 1]);

    private static uint U32(byte[] b, int o) =>
        (uint)((b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]);
}
