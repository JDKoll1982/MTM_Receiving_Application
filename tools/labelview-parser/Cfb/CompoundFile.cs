using System.Buffers.Binary;

namespace LabelViewParser.Cfb;

/// <summary>
/// Minimal reader for the Compound File Binary Format (OLE2 structured storage), which is what a
/// TEKLYNX LABELVIEW <c>.lbl</c> file actually is. Only what the label parser needs is implemented:
/// the directory and the streams it names.
/// </summary>
public sealed class CompoundFile
{
    private const long SectorSizeOffset = 0x1E;
    private const long MiniSectorSizeOffset = 0x20;
    private const long FatSectorCountOffset = 0x2C;
    private const long DirectoryStartOffset = 0x30;
    private const long MiniCutoffOffset = 0x38;
    private const long MiniFatStartOffset = 0x3C;
    private const long MiniFatCountOffset = 0x40;
    private const long DifatStartOffset = 0x44;
    private const long DifatCountOffset = 0x48;
    private const long DifatEntriesOffset = 0x4C;
    private const int DifatEntriesInHeader = 109;

    private const uint EndOfChain = 0xFFFFFFFE;
    private const uint MaxRegSector = 0xFFFFFFFA;

    private static readonly byte[] s_signature = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];

    private readonly byte[] _data;
    private readonly int _sectorSize;
    private readonly int _miniSectorSize;
    private readonly uint _miniStreamCutoff;
    private readonly uint[] _fat;
    private readonly uint[] _miniFat;
    private readonly byte[] _miniStream = [];

    private CompoundFile(byte[] data)
    {
        _data = data;

        if (data.Length < 512 || !data.AsSpan(0, 8).SequenceEqual(s_signature))
        {
            throw new InvalidDataException("Not a compound file: signature mismatch.");
        }

        _sectorSize = 1 << BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)SectorSizeOffset));
        _miniSectorSize = 1 << BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)MiniSectorSizeOffset));
        _miniStreamCutoff = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)MiniCutoffOffset));

        _fat = ReadFat();
        _miniFat = ReadFatChain(
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)MiniFatStartOffset)),
            BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)MiniFatCountOffset)));

        Entries = ReadDirectory();

        var root = Entries.FirstOrDefault(static e => e.Type == EntryType.Root);
        if (root is not null && root.StreamSize > 0)
        {
            _miniStream = ReadChain(root.StartSector, (long)root.StreamSize, useMiniFat: false);
        }
    }

    public IReadOnlyList<CompoundFileEntry> Entries { get; }

    public static CompoundFile Open(string path) => new(File.ReadAllBytes(path));

    public static CompoundFile FromBytes(byte[] data) => new(data);

    public CompoundFileEntry? Find(string name) =>
        Entries.FirstOrDefault(e =>
            e.Type is EntryType.Stream or EntryType.Storage
            && string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));

    public bool Exists(string name) => Find(name) is not null;

    public byte[] ReadStream(string name)
    {
        var entry = Find(name) ?? throw new FileNotFoundException($"Stream '{name}' was not found.");
        return ReadStream(entry);
    }

    public byte[] ReadStream(CompoundFileEntry entry)
    {
        if (entry.StreamSize == 0)
        {
            return [];
        }

        var useMini = entry.Type == EntryType.Stream && entry.StreamSize < _miniStreamCutoff;
        return ReadChain(entry.StartSector, (long)entry.StreamSize, useMini);
    }

    private uint[] ReadFat()
    {
        var fatSectors = new List<uint>();
        var difat = new List<uint>();

        for (var i = 0; i < DifatEntriesInHeader; i++)
        {
            var sector = BinaryPrimitives.ReadUInt32LittleEndian(
                _data.AsSpan((int)DifatEntriesOffset + (i * 4)));
            if (sector <= MaxRegSector)
            {
                difat.Add(sector);
            }
        }

        var difatSector = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan((int)DifatStartOffset));
        var difatSectorCount = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan((int)DifatCountOffset));
        var perSector = (_sectorSize / 4) - 1;

        for (var i = 0u; i < difatSectorCount && difatSector <= MaxRegSector; i++)
        {
            var offset = SectorOffset(difatSector);
            for (var j = 0; j < perSector; j++)
            {
                var sector = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + (j * 4)));
                if (sector <= MaxRegSector)
                {
                    difat.Add(sector);
                }
            }

            difatSector = BinaryPrimitives.ReadUInt32LittleEndian(
                _data.AsSpan(offset + (perSector * 4)));
        }

        var fatSectorCount = BinaryPrimitives.ReadUInt32LittleEndian(
            _data.AsSpan((int)FatSectorCountOffset));

        foreach (var sector in difat.Take((int)Math.Min(fatSectorCount, (uint)difat.Count)))
        {
            fatSectors.Add(sector);
        }

        var fat = new uint[fatSectors.Count * (_sectorSize / 4)];
        for (var i = 0; i < fatSectors.Count; i++)
        {
            var offset = SectorOffset(fatSectors[i]);
            for (var j = 0; j < _sectorSize / 4; j++)
            {
                fat[(i * (_sectorSize / 4)) + j] =
                    BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + (j * 4)));
            }
        }

        return fat;
    }

    private uint[] ReadFatChain(uint startSector, uint sectorCount)
    {
        if (startSector > MaxRegSector || sectorCount == 0)
        {
            return [];
        }

        var values = new List<uint>((int)sectorCount * (_sectorSize / 4));
        var sector = startSector;
        var guard = 0;

        while (sector <= MaxRegSector && guard++ < 4096)
        {
            var offset = SectorOffset(sector);
            for (var j = 0; j < _sectorSize / 4; j++)
            {
                values.Add(BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + (j * 4))));
            }

            sector = sector < _fat.Length ? _fat[sector] : EndOfChain;
        }

        return [.. values];
    }

    private List<CompoundFileEntry> ReadDirectory()
    {
        var directoryStart = BinaryPrimitives.ReadUInt32LittleEndian(
            _data.AsSpan((int)DirectoryStartOffset));
        var directory = ReadChain(directoryStart, long.MaxValue, useMiniFat: false);

        var entries = new List<CompoundFileEntry>();
        for (var offset = 0; offset + 128 <= directory.Length; offset += 128)
        {
            var type = (EntryType)directory[offset + 66];
            if (type == EntryType.Empty)
            {
                continue;
            }

            var nameLength = BinaryPrimitives.ReadUInt16LittleEndian(directory.AsSpan(offset + 64));
            nameLength = Math.Min(nameLength, (ushort)64);
            var name = System.Text.Encoding.Unicode.GetString(
                directory,
                offset,
                Math.Max(0, nameLength - 2));

            // Property-set streams are prefixed with a control character (0x05) by OLE writers.
            name = new string([.. name.Where(static c => c >= 0x20)]);

            entries.Add(new CompoundFileEntry(
                name,
                type,
                BinaryPrimitives.ReadUInt32LittleEndian(directory.AsSpan(offset + 116)),
                BinaryPrimitives.ReadUInt64LittleEndian(directory.AsSpan(offset + 120))));
        }

        return entries;
    }

    private byte[] ReadChain(uint startSector, long size, bool useMiniFat)
    {
        var fat = useMiniFat ? _miniFat : _fat;
        var unit = useMiniFat ? _miniSectorSize : _sectorSize;
        var output = new List<byte>();
        var sector = startSector;
        var guard = 0;

        while (sector <= MaxRegSector && sector < fat.Length && guard++ < 1_000_000)
        {
            var offset = useMiniFat ? MiniSectorOffset(sector) : SectorOffset(sector);
            var available = Math.Min(unit, (useMiniFat ? _miniStream.Length : _data.Length) - offset);
            if (available <= 0)
            {
                break;
            }

            output.AddRange((useMiniFat ? _miniStream : _data).AsSpan(offset, available));

            if (size != long.MaxValue && output.Count >= size)
            {
                break;
            }

            sector = fat[sector];
        }

        if (size != long.MaxValue && output.Count > size)
        {
            output.RemoveRange((int)size, output.Count - (int)size);
        }

        return [.. output];
    }

    private int SectorOffset(uint sector) => checked((int)((sector + 1) * _sectorSize));

    private int MiniSectorOffset(uint sector) => checked((int)(sector * _miniSectorSize));
}

public enum EntryType : byte
{
    Empty = 0,
    Storage = 1,
    Stream = 2,
    LockBytes = 3,
    Property = 4,
    Root = 5,
}

public sealed record CompoundFileEntry(string Name, EntryType Type, uint StartSector, ulong StreamSize);
