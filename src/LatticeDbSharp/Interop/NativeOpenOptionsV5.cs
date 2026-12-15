using System.Runtime.InteropServices;

namespace LatticeDbSharp.Interop;

/// <summary>Versioned open options for CDC provisioning. Struct size is the first field for ABI stability.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct NativeOpenOptionsV5
{
    internal nuint StructSize;
    internal byte Create;
    internal byte ReadOnly;
    internal uint CacheSizeMb;
    internal uint PageSize;
    internal byte EnableVector;
    internal ushort VectorDimensions;
    internal byte EnableWal;
    internal byte EnableAdjacencyCache;
    internal byte Lock;
    internal byte SyncMode;
    internal byte FullFsync;
    internal byte VectorMetric;
    internal ushort VectorM;
    internal ushort VectorEfConstruction;
    internal byte ChangefeedRetention;
    internal ulong ChangefeedRetentionValue;

    internal static NativeOpenOptionsV5 CreateDefault(bool create, bool readOnly)
    {
        return new NativeOpenOptionsV5
        {
            StructSize = (nuint)Marshal.SizeOf<NativeOpenOptionsV5>(),
            Create = Convert.ToByte(create),
            ReadOnly = Convert.ToByte(readOnly),
            CacheSizeMb = 100,
            PageSize = 4096,
            EnableVector = 0,
            VectorDimensions = 128,
            EnableWal = 1,
            EnableAdjacencyCache = 0,
            Lock = 1,
            SyncMode = 0,
            FullFsync = 0,
            VectorMetric = 0,
            VectorM = 0,
            VectorEfConstruction = 0,
            ChangefeedRetention = 0,
            ChangefeedRetentionValue = 0,
        };
    }

    /// <summary>Creates options for CDC fresh provisioning with explicit retention policy.</summary>
    internal static NativeOpenOptionsV5 CreateForCdc(
        bool create,
        bool readOnly,
        byte retentionMode,
        ulong retentionValue)
    {
        var opts = CreateDefault(create, readOnly);
        opts.ChangefeedRetention = retentionMode;
        opts.ChangefeedRetentionValue = retentionValue;
        return opts;
    }
}

/// <summary>CDC retention mode values matching the native lattice_changefeed_retention enum.</summary>
internal enum NativeChangefeedRetention : byte
{
    Default = 0,
    All = 1,
    Last = 2,
    Age = 3,
    Off = 4,
}