using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text.Json;
using LatticeDbSharp.Interop;
using LatticeDbSharp.NativeWorker;
using Xunit;

namespace LatticeDbSharp.IntegrationTests;

public sealed class CdcAbiTests
{
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Pinned_native_library_opens_and_reports_its_version()
    {
        Assert.True(LatticeNative.IsAvailable);
        Assert.Equal(LatticeNative.PinnedVersion, LatticeNative.Version);
        Assert.Equal("0.15.0", LatticeNative.Version);
        Assert.NotNull(LatticeNative.LibraryPath);
        Assert.True(Path.IsPathFullyQualified(LatticeNative.LibraryPath));
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned ABI probe has run.")]
#endif
    public void Managed_open_options_match_the_pinned_native_abi()
    {
        var path = Environment.GetEnvironmentVariable("LATTICEDBSHARP_ABI_MANIFEST");
        Assert.False(string.IsNullOrWhiteSpace(path));
        Assert.True(Path.IsPathFullyQualified(path));

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var options = root.GetProperty("openOptionsV5");
        var value = root.GetProperty("value");
        var stringValue = root.GetProperty("stringValue");
        var vectorValue = root.GetProperty("vectorValue");
        var list = root.GetProperty("list");
        var map = root.GetProperty("map");
        var mapEntry = root.GetProperty("mapEntry");

        Assert.Equal(nint.Size, root.GetProperty("pointerSize").GetInt32());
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

    private static void AssertStruct<T>(JsonElement element, params (string fieldName, string expectedField)[] fields)
        where T : struct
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
        Assert.Equal(NativeCdcCapabilities.RequiredMask, (ulong)caps & NativeCdcCapabilities.RequiredMask);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged with CDC.")]
#endif
    public void Cdc_enroll_provision_and_verify_round_trip()
    {
        using var directory = TemporaryDirectory.Create();
        var path = Path.Combine(directory.Path, "cdc-enroll.ltdb");
        Directory.CreateDirectory(directory.Path);

        var history = Guid.NewGuid();
        var generation = Guid.NewGuid();
        var retention = new LatticeChangeRetention(LatticeChangeRetentionMode.All, 0);

        using (var database = LatticeDatabase.CreateWithChangeFeed(path, new LatticeDatabaseOptions
        {
            Create = true,
            EnableWal = true,
            Lock = true,
            ChangefeedRetention = (byte)LatticeChangeRetentionMode.All,
            ChangefeedRetentionValue = 0,
        }, history, generation, retention))
        {
            // Database is enrolled and verified by reopen in CreateWithChangeFeed
        }

        using (var database = LatticeDatabase.OpenWithChangeFeed(path, new LatticeDatabaseOptions
        {
            EnableWal = true,
            Lock = true,
        }, history, generation))
        {
            var feed = database.ChangeFeed;
            var caps = feed.Capabilities;
            Assert.Equal(NativeCdcCapabilities.RequiredMask, (ulong)caps & NativeCdcCapabilities.RequiredMask);

            var status = feed.GetStatus();
            Assert.Equal(history, status.History);
            Assert.Equal(LatticeChangeRetentionMode.All, status.Retention.Mode);
            Assert.True(status.Tracking);
            Assert.True(status.Anchors);
            Assert.True(status.WholeFloor);
            Assert.Equal(0, status.Floor);
            Assert.Null(status.Oldest);
            Assert.Equal(0, status.Last);

            // Verify origin
            var origin = feed.Origin();
            Assert.Equal(history, origin.Position.History);
            Assert.Equal(generation, origin.Position.Generation);
            Assert.Equal(0, origin.Position.Sequence);
            Assert.Null(origin.Anchor);

            // Verify with anchor
            feed.Verify(origin);
        }
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged with CDC.")]
#endif
    public void Cdc_write_and_read_transaction_via_managed_api()
    {
        using var directory = TemporaryDirectory.Create();
        var path = Path.Combine(directory.Path, "cdc-read.ltdb");
        Directory.CreateDirectory(directory.Path);

        var history = Guid.NewGuid();
        var generation = Guid.NewGuid();
        var retention = new LatticeChangeRetention(LatticeChangeRetentionMode.All, 0);

        using (var database = LatticeDatabase.CreateWithChangeFeed(path, new LatticeDatabaseOptions
        {
            Create = true,
            EnableWal = true,
            Lock = true,
            ChangefeedRetention = (byte)LatticeChangeRetentionMode.All,
            ChangefeedRetentionValue = 0,
        }, history, generation, retention))
        {
            // Write two transactions
            using (var txn = database.BeginWriteTransaction())
            {
                var n1 = txn.CreateNode("Person");
                txn.SetProperty(n1, "name", LatticeValue.From("Alice"));
                txn.Commit();
            }

            using (var txn = database.BeginWriteTransaction())
            {
                var n2 = txn.CreateNode("Person");
                txn.SetProperty(n2, "name", LatticeValue.From("Bob"));
                txn.Commit();
            }
        }

        using (var database = LatticeDatabase.OpenWithChangeFeed(path, new LatticeDatabaseOptions
        {
            EnableWal = true,
            Lock = true,
        }, history, Guid.NewGuid()))
        {
            var feed = database.ChangeFeed;
            var start = feed.Origin();
            feed.Verify(start);

            using var reader = feed.CreateReader(start);
            var read1 = reader.TryRead();
            Assert.Equal(LatticeChangeReadKind.Batch, read1.Kind);
            Assert.NotNull(read1.Batch);
            Assert.Single(read1.Batch!.Events);
            var e1 = read1.Batch.Events[0];
            Assert.Equal(LatticeChangeOperation.NodeInsert, e1.Operation);
            Assert.Equal("Person", e1.Name);
            Assert.True(e1.NewValue?.Value is LatticeValue { Type: LatticeValueType.Map } map && map.Value.Any(kv => kv.Key == "name"));

            var read2 = reader.TryRead();
            Assert.Equal(LatticeChangeReadKind.Batch, read2.Kind);
            Assert.NotNull(read2.Batch);
            Assert.Single(read2.Batch!.Events);
            var e2 = read2.Batch.Events[0];
            Assert.Equal(LatticeChangeOperation.NodeInsert, e2.Operation);
            Assert.Equal("Person", e2.Name);

            var read3 = reader.TryRead();
            Assert.Equal(LatticeChangeReadKind.Empty, read3.Kind);
            Assert.Null(read3.Batch);
        }
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged with CDC.")]
#endif
    public void Cdc_trim_removes_events_and_updates_status()
    {
        using var directory = TemporaryDirectory.Create();
        var path = Path.Combine(directory.Path, "cdc-trim.ltdb");
        Directory.CreateDirectory(directory.Path);

        var history = Guid.NewGuid();
        var generation = Guid.NewGuid();
        var retention = new LatticeChangeRetention(LatticeChangeRetentionMode.Last, 2);

        using (var database = LatticeDatabase.CreateWithChangeFeed(path, new LatticeDatabaseOptions
        {
            Create = true,
            EnableWal = true,
            Lock = true,
            ChangefeedRetention = (byte)LatticeChangeRetentionMode.Last,
            ChangefeedRetentionValue = 2,
        }, history, generation, retention))
        {
            // Write 4 transactions (4 events)
            for (int i = 0; i < 4; i++)
            {
                using var txn = database.BeginWriteTransaction();
                txn.CreateNode("Item");
                txn.Commit();
            }
        }

        using (var database = LatticeDatabase.OpenWithChangeFeed(path, new LatticeDatabaseOptions
        {
            EnableWal = true,
            Lock = true,
        }, history, generation))
        {
            var feed = database.ChangeFeed;
            var statusBefore = feed.GetStatus();
            Assert.Equal(4, statusBefore.Last);
            Assert.Equal(1, statusBefore.Oldest);

            // Trim - should keep last 2 events
            var removed = feed.Trim();
            Assert.Equal(2, removed);

            var statusAfter = feed.GetStatus();
            Assert.Equal(4, statusAfter.Last);
            Assert.Equal(3, statusAfter.Oldest); // oldest is now 3 (events 1-2 removed, 3-4 kept)
            Assert.False(statusAfter.WholeFloor); // floor moved, not certified whole
        }
    }
}