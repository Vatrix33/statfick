using System.Buffers.Binary;

namespace Statventure.Imaging;

/// <summary>
/// What a JPEG file says of itself before it is decoded: whether the engine shows it as Chromium 152 does. stb_image, which decodes it
/// (<see cref="ImageFile"/>), never says when it can't: it leaves the rest of a file that is cut off grey, takes the four inks of a
/// print picture for colours and doesn't look at the EXIF orientation by which Chromium turns a photograph. So those are found here, by
/// the file's markers (ISO/IEC 10918-1, annex B), and refused. Read are pictures of 8 bits, grey or of three colours, baseline or
/// progressive, at any subsampling. A colour profile isn't looked at, as with a PNG. Nor are read those that a few bytes make endless to
/// decode: each scan goes over the whole picture, and a file of 100 kB holds ten thousand.
/// </summary>
internal static class JpegFile
{
    const int StartOfImage = 0xD8, EndOfImage = 0xD9, StartOfScan = 0xDA, App1 = 0xE1, Progressive = 0xC2;

    /// <summary>The most scans a progressive picture may have; programs write about ten. One that isn't progressive has at most one for each colour.</summary>
    const int MostScans = 100;

    /// <summary>Whether <paramref name="file"/> begins as a JPEG does.</summary>
    public static bool Is(ReadOnlySpan<byte> file) => file.StartsWith((ReadOnlySpan<byte>)[0xFF, StartOfImage, 0xFF]);

    /// <summary>
    /// Why the engine can't show this JPEG as Chromium does ("is …"), or null when it can; <paramref name="size"/> is then the size its header
    /// names.
    /// </summary>
    public static string? Problem(ReadOnlySpan<byte> file, out (int Width, int Height) size)
    {
        const string cutOff = "is a JPEG that is cut off", damaged = "is a damaged JPEG";
        size = default;
        var pictured = false;
        var (scans, mostScans) = (0, 0);
        for (var at = 2; ;)
        {
            if (at >= file.Length)
                return cutOff;
            if (file[at] != 0xFF)
                return damaged;
            // Any number of 0xFF may stand before a marker.
            while (at < file.Length && file[at] == 0xFF)
                at++;
            if (at >= file.Length)
                return cutOff;
            var marker = file[at++];
            if (marker == EndOfImage)
                return pictured && scans > 0 ? null : damaged;
            // A marker without a segment (TEM, a restart outside a scan) belongs nowhere here; stb_image stops at one.
            if (marker is 0x01 or >= 0xD0 and <= 0xD7)
                return damaged;
            if (at + 2 > file.Length)
                return cutOff;
            var length = BinaryPrimitives.ReadUInt16BigEndian(file[at..]);
            if (length < 2)
                return damaged;
            if (at + length > file.Length)
                return cutOff;
            var segment = file[(at + 2)..(at + length)];
            at += length;
            switch (marker)
            {
                case App1 when Orientation(segment) is var turned and > 1:
                    return $"is a JPEG to be turned by its EXIF orientation ({turned}), which the engine doesn't do";
                // The frame's header: baseline, extended or progressive; the other kinds (C4, C8 and CC aren't frames) no browser reads.
                case >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC):
                    // One picture has one frame.
                    if (segment.Length < 6 || pictured)
                        return damaged;
                    if (marker > 0xC2)
                        return $"is a JPEG of a kind the engine doesn't read (SOF{marker - 0xC0})";
                    if (segment[0] != 8)
                        return $"is a JPEG of {segment[0]} bits, not 8";
                    if (segment[5] is not (1 or 3))
                        return $"is a JPEG of {segment[5]} colours (a picture for print?), not one or three";
                    pictured = true;
                    size = (BinaryPrimitives.ReadUInt16BigEndian(segment[3..]), BinaryPrimitives.ReadUInt16BigEndian(segment[1..]));
                    mostScans = marker == Progressive ? MostScans : segment[5];
                    break;
                case StartOfScan:
                    if (pictured && ++scans > mostScans)
                        return $"is a JPEG of more than {mostScans} {(mostScans == 1 ? "scan" : "scans")}";
                    // The scan's data: up to the next marker that is neither a stuffed zero nor a restart.
                    while (at + 1 < file.Length && !(file[at] == 0xFF && file[at + 1] is not (0x00 or 0xFF or >= 0xD0 and <= 0xD7)))
                        at++;
                    if (at + 1 >= file.Length)
                        return cutOff;
                    break;
            }
        }
    }

    /// <summary>The EXIF orientation an APP1 segment gives (1: as it is, 2 to 8: to be mirrored or turned), 1 where it gives none.</summary>
    static int Orientation(ReadOnlySpan<byte> segment)
    {
        if (!segment.StartsWith("Exif\0\0"u8))
            return 1;
        var tiff = segment[6..];
        bool little;
        if (tiff.StartsWith("II*\0"u8))
            little = true;
        else if (tiff.StartsWith("MM\0*"u8))
            little = false;
        else
            return 1;
        int U16(ReadOnlySpan<byte> from) => little ? BinaryPrimitives.ReadUInt16LittleEndian(from) : BinaryPrimitives.ReadUInt16BigEndian(from);
        if (tiff.Length < 8)
            return 1;
        long first = little ? BinaryPrimitives.ReadUInt32LittleEndian(tiff[4..]) : BinaryPrimitives.ReadUInt32BigEndian(tiff[4..]);
        if (first + 2 > tiff.Length)
            return 1;
        var directory = tiff[(int)first..];
        var entries = U16(directory);
        for (var i = 0; i < entries && 2 + (i + 1) * 12 <= directory.Length; i++)
        {
            var entry = directory.Slice(2 + i * 12, 12);
            // Orientation, one 16-bit number.
            if (U16(entry) == 0x0112 && U16(entry[2..]) == 3 && U16(entry[8..]) is >= 1 and <= 8 and var orientation)
                return orientation;
        }
        return 1;
    }
}
