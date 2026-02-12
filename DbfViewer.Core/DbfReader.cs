using System.Text;

namespace DbfViewer.Core;

public static class DbfReader
{
    private static readonly Dictionary<byte, int> CodePageMap = new()
    {
        { 0x00, 1252 },
        { 0x01, 437 },
        { 0x02, 850 },
        { 0x03, 1252 },
        { 0x04, 10000 }, // Mac Roman
        { 0x08, 865 },
        { 0x09, 437 },
        { 0x0A, 850 },
        { 0x0B, 437 },
        { 0x0D, 437 },
        { 0x0E, 850 },
        { 0x0F, 865 },
        { 0x10, 866 },
        { 0x11, 437 },
        { 0x12, 850 },
        { 0x13, 932 },  // Japanese Shift-JIS
        { 0x14, 850 },
        { 0x15, 437 },
        { 0x16, 850 },
        { 0x17, 865 },
        { 0x18, 437 },
        { 0x19, 850 },
        { 0x1A, 437 },
        { 0x1B, 437 },
        { 0x1C, 863 },
        { 0x1D, 850 },
        { 0x1F, 852 },
        { 0x22, 852 },
        { 0x23, 852 },
        { 0x24, 860 },
        { 0x25, 850 },
        { 0x26, 866 },
        { 0x37, 850 },
        { 0x40, 852 },
        { 0x4D, 936 },  // Chinese GBK
        { 0x4E, 949 },  // Korean
        { 0x4F, 950 },  // Chinese Big5
        { 0x50, 874 },  // Thai
        { 0x57, 1252 },
        { 0x58, 1252 },
        { 0x59, 1252 },
        { 0x64, 852 },
        { 0x65, 866 },
        { 0x66, 865 },
        { 0x67, 861 },
        { 0x68, 895 },
        { 0x69, 620 },
        { 0x6A, 737 },
        { 0x6B, 857 },
        { 0x78, 950 },
        { 0x79, 949 },
        { 0x7A, 936 },
        { 0x7B, 932 },
        { 0x7C, 874 },
        { 0x7D, 1255 }, // Hebrew
        { 0x7E, 1256 }, // Arabic
        { 0xC8, 1250 },
        { 0xC9, 1251 },
        { 0xCA, 1252 },
        { 0xCB, 1253 },
        { 0xCC, 1254 },
        { 0xCD, 1255 },
        { 0xCE, 1256 },
        { 0xCF, 1257 },
    };

    public static DbfTable Read(string filePath)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new BinaryReader(stream);

        var header = ReadHeader(reader);
        var fields = ReadFieldDescriptors(reader, header);
        var records = ReadRecords(reader, header, fields);

        return new DbfTable
        {
            Header = header,
            Fields = fields,
            Records = records
        };
    }

    private static DbfHeader ReadHeader(BinaryReader reader)
    {
        var header = new DbfHeader();

        header.Version = reader.ReadByte();

        byte yy = reader.ReadByte();
        byte mm = reader.ReadByte();
        byte dd = reader.ReadByte();
        int year = yy > 80 ? 1900 + yy : 2000 + yy;
        try
        {
            header.LastModified = new DateTime(year, Math.Max(1, (int)mm), Math.Max(1, (int)dd));
        }
        catch
        {
            header.LastModified = DateTime.MinValue;
        }

        header.RecordCount = reader.ReadInt32();
        header.HeaderSize = reader.ReadInt16();
        header.RecordSize = reader.ReadInt16();

        reader.ReadBytes(17); // reserved bytes (offset 12-28)

        header.LanguageDriver = reader.ReadByte(); // offset 29

        reader.ReadBytes(2); // reserved (offset 30-31)

        // Determine encoding
        if (CodePageMap.TryGetValue(header.LanguageDriver, out int codePage))
        {
            try
            {
                header.Encoding = Encoding.GetEncoding(codePage);
            }
            catch
            {
                header.Encoding = Encoding.GetEncoding(1252);
            }
        }
        else
        {
            header.Encoding = Encoding.GetEncoding(1252);
        }

        return header;
    }

    private static List<DbfFieldDescriptor> ReadFieldDescriptors(BinaryReader reader, DbfHeader header)
    {
        var fields = new List<DbfFieldDescriptor>();

        while (reader.BaseStream.Position < header.HeaderSize)
        {
            byte firstByte = reader.ReadByte();
            if (firstByte == 0x0D)
                break;

            var nameBytes = new byte[11];
            nameBytes[0] = firstByte;
            reader.Read(nameBytes, 1, 10);

            var field = new DbfFieldDescriptor
            {
                Name = header.Encoding.GetString(nameBytes).TrimEnd('\0').Trim(),
                Type = (char)reader.ReadByte(),
            };

            reader.ReadBytes(4); // reserved (data address)

            field.Length = reader.ReadByte();
            field.DecimalCount = reader.ReadByte();

            reader.ReadBytes(14); // remaining reserved bytes

            if (!string.IsNullOrEmpty(field.Name))
                fields.Add(field);
        }

        // Position to start of records
        reader.BaseStream.Seek(header.HeaderSize, SeekOrigin.Begin);

        return fields;
    }

    private static List<DbfRecord> ReadRecords(BinaryReader reader, DbfHeader header, List<DbfFieldDescriptor> fields)
    {
        var records = new List<DbfRecord>(header.RecordCount);

        for (int i = 0; i < header.RecordCount; i++)
        {
            if (reader.BaseStream.Position + header.RecordSize > reader.BaseStream.Length)
                break;

            byte deletionFlag = reader.ReadByte();
            bool isDeleted = deletionFlag == 0x2A;

            var record = new DbfRecord { IsDeleted = isDeleted };

            foreach (var field in fields)
            {
                byte[] rawValue = reader.ReadBytes(field.Length);
                string value = FormatFieldValue(rawValue, field, header.Encoding);
                record.Values[field.Name] = value;
            }

            if (!isDeleted)
                records.Add(record);
        }

        return records;
    }

    private static string FormatFieldValue(byte[] rawValue, DbfFieldDescriptor field, Encoding encoding)
    {
        string value = encoding.GetString(rawValue).Trim();

        return field.Type switch
        {
            'D' when value.Length == 8 => FormatDate(value),
            'L' => FormatLogical(value),
            _ => value
        };
    }

    private static string FormatDate(string value)
    {
        try
        {
            string yyyy = value[..4];
            string mm = value[4..6];
            string dd = value[6..8];
            return $"{dd}/{mm}/{yyyy}";
        }
        catch
        {
            return value;
        }
    }

    private static string FormatLogical(string value)
    {
        return value.ToUpperInvariant() switch
        {
            "T" or "Y" => "True",
            "F" or "N" => "False",
            _ => value
        };
    }
}
