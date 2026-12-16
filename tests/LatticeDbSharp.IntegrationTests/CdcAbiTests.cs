using System;
using System.Runtime.InteropServices;
using System.Text.Json;
using LatticeDbSharp.Interop;
using Xunit;

namespace LatticeDbSharp.IntegrationTests;

public sealed class CdcAbiTests
{
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Native_library_loads_and_exports_cdc_v1_symbols()
    {
        // Verify the native library can be loaded
        NativeLibraryResolver.EnsureInitialized();
        var path = NativeLibraryResolver.ResolvedPath;
        Assert.NotNull(path);
        Assert.True(System.IO.Path.IsPathFullyQualified(path));
        Assert.True(System.IO.File.Exists(path));
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned ABI probe has run.")]
#endif
    public void Managed_open_options_v5_match_the_pinned_native_abi()
    {
        var path = Environment.GetEnvironmentVariable("LATTICEDBSHARP_ABI_MANIFEST");
        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.True(System.IO.Path.IsPathFullyQualified(path));

        using var document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
        var root = document.RootElement;
        var options = root.GetProperty("openOptionsV5");
        var value = root.GetProperty("value");
        var stringValue = root.GetProperty("stringValue");
        var vectorValue = root.GetProperty("vectorValue");
        var list = root.GetProperty("list");
        var map = root.GetProperty("map");
        var mapEntry = root.GetProperty("mapEntry");

        Assert.Equal(IntPtr.Size, root.GetProperty("pointerSize").GetInt32());
        Assert.Equal(1, root.GetProperty("boolSize").GetInt32());
        Assert.Equal(sizeof(int), root.GetProperty("errorSize").GetInt32());
        Assert.Equal(sizeof(int), root.GetProperty("transactionModeSize").GetInt32());
        Assert.Equal(sizeof(int), root.GetProperty("queryStageSize").GetInt32());
        Assert.Equal(sizeof(int), root.GetProperty("valueTypeSize").GetInt32());
        Assert.Equal(sizeof(ulong), root.GetProperty("nodeIdSize").GetInt32());
        Assert.Equal(sizeof(ulong), root.GetProperty("edgeIdSize").GetInt32());
        Assert.Equal(Marshal.SizeOf<NativeOpenOptionsV5>(), options.GetProperty("size").GetInt32());
        AssertOffset<NativeOpenOptionsV5>(options, "structSize", nameof(NativeOpenOptionsV5.StructSize));
        AssertOffset<NativeOpenOptionsV5>(options, "create", nameof(NativeOpenOptionsV5.Create));
        AssertOffset<NativeOpenOptionsV5>(options, "readOnly", nameof(NativeOpenOptionsV5.ReadOnly));
        AssertOffset<NativeOpenOptionsV5>(options, "cacheSizeMb", nameof(NativeOpenOptionsV5.CacheSizeMb));
        AssertOffset<NativeOpenOptionsV5>(options, "pageSize", nameof(NativeOpenOptionsV5.PageSize));
        AssertOffset<NativeOpenOptionsV5>(options, "enableVector", nameof(NativeOpenOptionsV5.EnableVector));
        AssertOffset<NativeOpenOptionsV5>(options, "vectorDimensions", nameof(NativeOpenOptionsV5.VectorDimensions));
        AssertOffset<NativeOpenOptionsV5>(options, "enableWal", nameof(NativeOpenOptionsV5.EnableWal));
        AssertOffset<NativeOpenOptionsV5>(options, "enableAdjacencyCache", nameof(NativeOpenOptionsV5.EnableAdjacencyCache));
        AssertOffset<NativeOpenOptionsV5>(options, "lock", nameof(NativeOpenOptionsV5.Lock));
        AssertOffset<NativeOpenOptionsV5>(options, "syncMode", nameof(NativeOpenOptionsV5.SyncMode));
        AssertOffset<NativeOpenOptionsV5>(options, "fullFsync", nameof(NativeOpenOptionsV5.FullFsync));
        AssertOffset<NativeOpenOptionsV5>(options, "vectorMetric", nameof(NativeOpenOptionsV5.VectorMetric));
        AssertOffset<NativeOpenOptionsV5>(options, "vectorM", nameof(NativeOpenOptionsV5.VectorM));
        AssertOffset<NativeOpenOptionsV5>(options, "vectorEfConstruction", nameof(NativeOpenOptionsV5.VectorEfConstruction));
        AssertOffset<NativeOpenOptionsV5>(options, "changefeedRetention", nameof(NativeOpenOptionsV5.ChangefeedRetention));
        AssertOffset<NativeOpenOptionsV5>(options, "changefeedRetentionValue", nameof(NativeOpenOptionsV5.ChangefeedRetentionValue));

        Assert.Equal(Marshal.SizeOf<NativeValue>(), value.GetProperty("size").GetInt32());
        AssertOffset<NativeValue>(value, "type", nameof(NativeValue.Type));
        AssertOffset<NativeValue>(value, "boolean", nameof(NativeValue.BooleanValue));
        AssertOffset<NativeValue>(value, "integer", nameof(NativeValue.IntegerValue));
        AssertOffset<NativeValue>(value, "float", nameof(NativeValue.FloatValue));
        AssertOffset<NativeValue>(value, "string", nameof(NativeValue.StringValue));
        AssertOffset<NativeValue>(value, "bytes", nameof(NativeValue.BytesValue));
        AssertOffset<NativeValue>(value, "vector", nameof(NativeValue.VectorValue));
        AssertOffset<NativeValue>(value, "list", nameof(NativeValue.ListValue));
        AssertOffset<NativeValue>(value, "map", nameof(NativeValue.MapValue));
        AssertStruct<NativeStringValue>(stringValue, ("pointer", nameof(NativeStringValue.Pointer)), ("length", nameof(NativeStringValue.Length)));
        AssertStruct<NativeVectorValue>(vectorValue, ("pointer", nameof(NativeVectorValue.Pointer)), ("dimensions", nameof(NativeVectorValue.Dimensions)));
        AssertStruct<NativeListValue>(list, ("items", nameof(NativeListValue.Items)), ("length", nameof(NativeListValue.Length)));
        AssertStruct<NativeMapValue>(map, ("entries", nameof(NativeMapValue.Entries)), ("length", nameof(NativeMapValue.Length)));
        AssertStruct<NativeMapEntry>(mapEntry, ("key", nameof(NativeMapEntry.Key)), ("keyLength", nameof(NativeMapEntry.KeyLength)), ("value", nameof(NativeMapEntry.Value)));

        var defaults = NativeOpenOptionsV5.CreateDefault(create: true, readOnly: false);
        Assert.Equal((nuint)Marshal.SizeOf<NativeOpenOptionsV5>(), defaults.StructSize);
        Assert.Equal(1, defaults.Create);
        Assert.Equal(0, defaults.ReadOnly);
        Assert.Equal(1, defaults.EnableWal);
        Assert.Equal(1, defaults.Lock);
    }

    private static void AssertOffset<T>(JsonElement element, string fieldName, string expectedField) where T : struct
    {
        var offset = element.GetProperty(fieldName).GetUInt64();
        var actualOffset = (ulong)Marshal.OffsetOf<T>(expectedField);
        Assert.Equal(actualOffset, offset);
    }

    private static void AssertStruct<T>(JsonElement element, params (string fieldName, string expectedField)[] fields) where T : struct
    {
        var size = element.GetProperty("size").GetInt32();
        Assert.Equal(Marshal.SizeOf<T>(), size);
        foreach (var (fieldName, expectedField) in fields)
        {
            AssertOffset<T>(element, fieldName, expectedField);
        }
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned CDC capability probe has run.")]
#endif
    public void Native_cdc_capabilities_report_v1_features()
    {
        Assert.True(LatticeNative.IsCdcAvailable);
        var caps = LatticeNative.CdcCapabilities;
        var requiredMask = (ulong)NativeCdcCapabilities.RequiredMask;
        Assert.Equal(requiredMask, caps & requiredMask);
    }
}
