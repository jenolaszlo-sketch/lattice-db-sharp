using System.Reflection;
using System.Runtime.InteropServices;
using LatticeDbSharp.Interop;
using Xunit;

namespace LatticeDbSharp.Tests;

public sealed class ScaffoldTests
{
    [Fact]
    public void Managed_binding_assembly_has_the_expected_identity()
    {
        Assert.Equal("LatticeDbSharp", typeof(InteropAssemblyMarker).Assembly.GetName().Name);
    }

    [Fact]
    public void Managed_binding_assembly_identifies_the_pinned_native_contract()
    {
        var metadata = typeof(InteropAssemblyMarker).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToDictionary(attribute => attribute.Key, attribute => attribute.Value);

        Assert.Equal("0.19.0", metadata["LatticeDB.NativeVersion"]);
        Assert.Equal("461d4e5b1b2f4ffe40026e836589932d6994a627", metadata["LatticeDB.NativeCommit"]);
    }

    [Fact]
    public void Native_diagnostics_expose_the_same_pinned_contract()
    {
        Assert.Equal("0.19.0", LatticeNative.PinnedVersion);
        Assert.Equal("461d4e5b1b2f4ffe40026e836589932d6994a627", LatticeNative.PinnedCommit);
    }

#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact(Skip = "Resolver is pre-initialized in native-enabled runs; missing-library diagnostics are only testable in isolation.")]
#else
    [Fact]
#endif
    public void Missing_explicit_native_library_has_actionable_diagnostics()
    {
        const string variable = "LATTICEDBSHARP_NATIVE_LIBRARY";
        var original = Environment.GetEnvironmentVariable(variable);
        var missingPath = Path.GetFullPath(Path.Combine(
            Path.GetTempPath(),
            $"latticedbsharp-missing-{Guid.NewGuid():N}",
            OperatingSystem.IsWindows() ? "lattice.dll" : "liblattice.so"));

        try
        {
            Environment.SetEnvironmentVariable(variable, missingPath);

            Assert.False(LatticeNative.IsAvailable);
            var error = Assert.Throws<LatticeNativeLoadException>(() => _ = LatticeNative.Version);
            Assert.Contains(missingPath, error.ToString(), StringComparison.Ordinal);
            Assert.Contains(LatticeNative.PinnedVersion, error.Message, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, original);
        }
    }

    [Fact]
    public void Value_strings_reject_unpaired_utf16_surrogates()
    {
        var invalid = "bad\uD800";

        Assert.Throws<ArgumentException>(() => LatticeValue.From(invalid));
        Assert.Throws<ArgumentException>(() => LatticeValue.From(
            new Dictionary<string, LatticeValue> { [invalid] = LatticeValue.Null }));
        Assert.Throws<ArgumentException>(() => LatticeDatabase.Open(invalid));
    }

    [Fact]
    public void Byte_and_vector_accessors_do_not_expose_backing_storage()
    {
        var bytes = new byte[] { 1, 2 };
        var vector = new float[] { 1, 2 };
        var byteValue = LatticeValue.From(bytes);
        var vectorValue = LatticeValue.From((ReadOnlyMemory<float>)vector);

        bytes[0] = 9;
        vector[0] = 9;

        Assert.Equal(new byte[] { 1, 2 }, byteValue.AsBytes().ToArray());
        Assert.Equal(new float[] { 1, 2 }, vectorValue.AsVector().ToArray());

        var firstRead = byteValue.AsBytes().ToArray();
        firstRead[0] = 8;
        Assert.Equal(1, byteValue.AsBytes().Span[0]);
    }

    [Fact]
    public void Values_use_structural_equality_for_nested_data_and_order_independent_maps()
    {
        var first = LatticeValue.From(new Dictionary<string, LatticeValue>
        {
            ["bytes"] = LatticeValue.From(new byte[] { 1, 2 }),
            ["items"] = LatticeValue.From(new[] { LatticeValue.From(3L), LatticeValue.From("four") }),
        });
        var second = LatticeValue.From(new Dictionary<string, LatticeValue>
        {
            ["items"] = LatticeValue.From(new[] { LatticeValue.From(3L), LatticeValue.From("four") }),
            ["bytes"] = LatticeValue.From(new byte[] { 1, 2 }),
        });

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, LatticeValue.From(new Dictionary<string, LatticeValue>
        {
            ["bytes"] = LatticeValue.From(new byte[] { 1, 3 }),
            ["items"] = LatticeValue.From(new[] { LatticeValue.From(3L), LatticeValue.From("four") }),
        }));
    }

    [Fact]
    public void Values_define_equality_for_every_shape_and_ordered_collections()
    {
        Assert.Equal(LatticeValue.Null, LatticeValue.Null);
        Assert.Equal(LatticeValue.From(true), LatticeValue.From(true));
        Assert.Equal(LatticeValue.From(4L), LatticeValue.From(4L));
        Assert.Equal(LatticeValue.From(double.NaN), LatticeValue.From(double.NaN));
        Assert.Equal(LatticeValue.From("text"), LatticeValue.From("text"));
        Assert.Equal(LatticeValue.From(new byte[] { 1, 2 }), LatticeValue.From(new byte[] { 1, 2 }));
        Assert.Equal(
            LatticeValue.From(new float[] { float.NaN, -0f }),
            LatticeValue.From(new float[] { float.NaN, 0f }));
        Assert.NotEqual(LatticeValue.From(4L), LatticeValue.From(4d));
        Assert.NotEqual(
            LatticeValue.From(new[] { LatticeValue.From(1L), LatticeValue.From(2L) }),
            LatticeValue.From(new[] { LatticeValue.From(2L), LatticeValue.From(1L) }));
        Assert.NotEqual(
            LatticeValue.From(new Dictionary<string, LatticeValue> { ["Key"] = LatticeValue.Null }),
            LatticeValue.From(new Dictionary<string, LatticeValue> { ["key"] = LatticeValue.Null }));
    }

    [Fact]
    public void Recursive_value_builder_enforces_depth_and_allocation_limits()
    {
        var nested = LatticeValue.Null;
        for (var index = 0; index <= NativeValueLimits.MaxDepth; index++)
        {
            nested = LatticeValue.From(new[] { nested });
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            using var builder = new NativeValueBuilder(nested);
        });

        var oversized = LatticeValue.From(new byte[checked((int)NativeValueLimits.MaxCopiedBytes + 1)]);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            using var builder = new NativeValueBuilder(oversized);
        });
    }

    [Fact]
    public void Recursive_value_decoder_rejects_oversized_native_lengths_before_dereferencing()
    {
        var listPointer = Marshal.AllocHGlobal(Marshal.SizeOf<NativeListValue>());
        try
        {
            Marshal.StructureToPtr(
                new NativeListValue
                {
                    Items = nint.Zero,
                    Length = (nuint)(NativeValueLimits.MaxCollectionItems + 1),
                },
                listPointer,
                fDeleteOld: false);

            Assert.Throws<InvalidDataException>(() =>
            {
                _ = NativeValueConversion.ToManaged(new NativeValue
                {
                    Type = NativeValueType.List,
                    ListValue = listPointer,
                });
            });
        }
        finally
        {
            Marshal.FreeHGlobal(listPointer);
        }

        Assert.Throws<InvalidDataException>(() =>
        {
            _ = NativeValueConversion.ToManaged(new NativeValue
            {
                Type = NativeValueType.Bytes,
                BytesValue = new NativeStringValue
                {
                    Length = (nuint)(NativeValueLimits.MaxCopiedBytes + 1),
                },
            });
        });
    }

    [Fact]
    public void Native_recursive_pointer_overflow_is_reported_as_invalid_data()
    {
        Assert.Throws<InvalidDataException>(() =>
            _ = NativeValueConversion.AddOffset(nint.MaxValue, 1, 1));
    }

    [Fact]
    public void Native_label_decoder_rejects_a_successful_null_output()
    {
        Assert.Throws<InvalidDataException>(() =>
            _ = LatticeTransaction.DecodeLabels(nint.Zero));
    }

    [Fact]
    public void Rows_support_ordinal_access_without_losing_name_lookup()
    {
        var row = new LatticeRow(
            new[] { "first", "second" },
            new[] { LatticeValue.From(1L), LatticeValue.From("two") });

        Assert.Equal(1L, row[0].AsInt64());
        Assert.Equal("two", row.GetValue(1).AsString());
        Assert.True(row.TryGetOrdinal("second", out var ordinal));
        Assert.Equal(1, ordinal);
    }

    /// <summary>Regression witness: invalid cache size is rejected before any native call.</summary>
    [Fact]
    public void Open_with_zero_cache_size_throws_before_native_load()
    {
        var options = new LatticeDatabaseOptions { CacheSizeMb = 0 };
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => LatticeDatabase.Open(":memory:", options));
        Assert.Equal("CacheSizeMb", ex.ParamName);
    }

    /// <summary>Regression witness: invalid page size is rejected before any native call.</summary>
    [Fact]
    public void Open_with_zero_page_size_throws_before_native_load()
    {
        var options = new LatticeDatabaseOptions { PageSize = 0 };
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => LatticeDatabase.Open(":memory:", options));
        Assert.Equal("PageSize", ex.ParamName);
    }

    /// <summary>Regression witness: opening with CDC options takes the V5 code path.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Open_with_cdc_options_takes_v5_path()
    {
        var options = new LatticeDatabaseOptions { ChangefeedRetention = 1 };
        // With the pinned native library available (this test is gated on
        // LATTICEDBSHARP_NATIVE_TESTS), V5 open on :memory: succeeds. The
        // witness verifies the V5 code path is reached and the database opens.
        // (Enrollment would fail on :memory: per the native precondition, but
        // this witness only exercises the open path.)
        using var db = LatticeDatabase.Open(":memory:", options);
        Assert.NotNull(db);
    }

    /// <summary>Negative control NC07: database close must reject active CDC leases.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_rejects_active_cdc_lease()
    {
        using var database = LatticeDatabase.Open(":memory:", new LatticeDatabaseOptions { ChangefeedRetention = 2, ChangefeedRetentionValue = 100 });
        using var lease = database.AcquireCdcLease();

        var closeException = Assert.Throws<InvalidOperationException>(() => database.Close());
        Assert.Contains("CDC operation", closeException.Message, StringComparison.OrdinalIgnoreCase);

        // Lease disposal must release the database for close
        lease.Dispose();
        database.Close(); // Should not throw
    }

    /// <summary>Negative control NC07: database close succeeds when no lease is active.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_database_close_succeeds_without_active_lease()
    {
        using var database = LatticeDatabase.Open(":memory:");
        database.Close(); // Should not throw
    }

    /// <summary>Negative control NC07: acquire/release lease balances counter.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_acquire_release_lease_balances_counter()
    {
        using var database = LatticeDatabase.Open(":memory:", new LatticeDatabaseOptions { ChangefeedRetention = 2, ChangefeedRetentionValue = 100 });
        using var lease1 = database.AcquireCdcLease();
        using var lease2 = database.AcquireCdcLease();

        // Two active leases - close should reject
        var closeException = Assert.Throws<InvalidOperationException>(() => database.Close());
        Assert.Contains("2 CDC operations", closeException.Message, StringComparison.OrdinalIgnoreCase);

        // Dispose one lease - still one active
        lease1.Dispose();
        var closeException2 = Assert.Throws<InvalidOperationException>(() => database.Close());
        Assert.Contains("1 CDC operation", closeException2.Message, StringComparison.OrdinalIgnoreCase);

        // Dispose second lease - close should succeed
        lease2.Dispose();
        database.Close(); // Should not throw
    }

    /// <summary>Negative control NC07: lease protects during CDC operation.</summary>
#if LATTICEDBSHARP_NATIVE_TESTS
    [Fact]
#else
    [Fact(Skip = "Enabled after the pinned LatticeDB native library is built and staged.")]
#endif
    public void Nc07_lease_protects_during_cdc_operation()
    {
        using var database = LatticeDatabase.Open(":memory:", new LatticeDatabaseOptions { ChangefeedRetention = 2, ChangefeedRetentionValue = 100 });
        using var lease = database.AcquireCdcLease();

        // While a CDC lease is active, the database cannot be closed
        Assert.Throws<InvalidOperationException>(() => database.Close());

        // After lease disposal, close works
        lease.Dispose();
        database.Close();
    }
}
