using System.Runtime.InteropServices;
using System.Text.Json;
using LatticeDbSharp;

if (args is ["reject"])
{
    try
    {
        using var database = LatticeDatabase.OpenMemory();
        throw new InvalidOperationException("The wrapper accepted the wrong native version.");
    }
    catch (LatticeNativeCompatibilityException ex)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { RuntimeInformation.FrameworkDescription, Refusal = ex.Message }));
        return;
    }
}

if (args is not [var path] || File.Exists(path) || File.Exists(path + "-wal"))
{
    throw new ArgumentException("Pass a fresh disposable database path or 'reject'.");
}

LatticeNodeId first;
LatticeNodeId second;
bool storedNull;
int? fileSerializeError = null;
using (var database = LatticeDatabase.Open(path, new LatticeDatabaseOptions { Create = true, CacheSizeMb = 16 }))
{
    using (var write = database.BeginWriteTransaction())
    {
        first = write.CreateNode("EntryMirror");
        second = write.CreateNode("EntryMirror");
        write.SetProperty(first, "logical", LatticeValue.From(42L));
        write.SetProperty(second, "logical", LatticeValue.From(42L));
        write.SetProperty(second, "nullProbe", LatticeValue.Null);
        write.Commit();
    }
    using (var staged = database.BeginWriteTransaction())
    {
        staged.CreateNode("EntryMirror");
        staged.Rollback();
    }
    storedNull = database.ExecuteRead(read => read.TryGetProperty(second, "nullProbe", out _));
    try
    {
        _ = database.Serialize();
    }
    catch (LatticeException ex)
    {
        fileSerializeError = ex.NativeErrorCode;
    }
}

using var reopened = LatticeDatabase.Open(path, new LatticeDatabaseOptions { CacheSizeMb = 16 });
var observed = reopened.ExecuteRead(read => read.GetNodesByLabel("EntryMirror").OrderBy(id => id.Value).ToArray());
if (!observed.SequenceEqual(new[] { first, second }) || first == second)
{
    throw new InvalidOperationException("Unexpected duplicate-identity or reopen census.");
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    RuntimeInformation.FrameworkDescription,
    LatticeNative.Version,
    PhysicalIds = observed.Select(id => id.Value),
    StoredNull = storedNull,
    FileSerializeError = fileSerializeError
}));
