using SkiaSharp;

namespace DaocUiWerkstatt.Core.Formats;

/// <summary>
/// Dekodiert TGA-Texturen: Typ 2 (unkomprimiert) und Typ 10 (RLE),
/// jeweils 24 oder 32 Bit. Portiert aus <c>decodeTGA</c> der
/// HTML-Fassung. Browser können TGA nicht nativ, .NET auch nicht —
/// daher eigener Dekoder (reine Byte-Arithmetik).
///
/// Eigenheiten, die erhalten bleiben müssen:
/// - Pixel liegen als BGR(A) vor und werden nach RGBA umsortiert.
/// - Bit 5 des Deskriptorbytes (0x20) bestimmt den Ursprung:
///   gesetzt = oben-links, sonst unten-links → senkrecht spiegeln.
/// </summary>
public static class TgaDecoder
{
    public static SKBitmap? Decode(byte[] d)
    {
        if (d.Length < 18) return null;

        int idlen = d[0];
        int cmType = d[1];
        int type = d[2];
        int w = d[12] | (d[13] << 8);
        int h = d[14] | (d[15] << 8);
        int bpp = d[16];
        int desc = d[17];

        if (w == 0 || h == 0) return null;
        if (type != 2 && type != 10) return null;
        int bytes = bpp >> 3;
        if (bytes < 3) return null;

        // Farbtabellenlänge überspringen, falls vorhanden.
        int cmLen = cmType != 0 ? (d[5] | (d[6] << 8)) : 0;
        int cmEntryBytes = cmType != 0 ? (d[7] >> 3) : 0;
        int p = 18 + idlen + cmLen * cmEntryBytes;

        int px = w * h;
        var outp = new byte[px * 4]; // RGBA
        int i = 0;

        if (type == 2)
        {
            for (; i < px; i++)
            {
                if (p + bytes > d.Length) break;
                int o = i * 4;
                outp[o] = d[p + 2];     // R
                outp[o + 1] = d[p + 1]; // G
                outp[o + 2] = d[p];     // B
                outp[o + 3] = bytes == 4 ? d[p + 3] : (byte)255;
                p += bytes;
            }
        }
        else // type == 10, RLE
        {
            while (i < px && p < d.Length)
            {
                int hb = d[p++];
                int cnt = (hb & 0x7f) + 1;
                if ((hb & 0x80) != 0)
                {
                    if (p + bytes > d.Length) break;
                    byte b = d[p], g = d[p + 1], r = d[p + 2];
                    byte a = bytes == 4 ? d[p + 3] : (byte)255;
                    p += bytes;
                    for (int k = 0; k < cnt && i < px; k++, i++)
                    {
                        int o = i * 4;
                        outp[o] = r; outp[o + 1] = g; outp[o + 2] = b; outp[o + 3] = a;
                    }
                }
                else
                {
                    for (int k = 0; k < cnt && i < px; k++, i++)
                    {
                        if (p + bytes > d.Length) break;
                        int o = i * 4;
                        outp[o] = d[p + 2];
                        outp[o + 1] = d[p + 1];
                        outp[o + 2] = d[p];
                        outp[o + 3] = bytes == 4 ? d[p + 3] : (byte)255;
                        p += bytes;
                    }
                }
            }
        }

        bool topLeft = (desc & 0x20) != 0;
        return BitmapBuilder.FromRgba(outp, w, h, flipVertical: !topLeft);
    }
}
