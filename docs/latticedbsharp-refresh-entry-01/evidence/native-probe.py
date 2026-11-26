"""Windows x64 entry probes. All writes go to a newly created fixture directory."""

import argparse
import ctypes as c
import hashlib
import json
from pathlib import Path
import shutil
import struct
import subprocess
import sys


class Options(c.Structure):
    _fields_ = [
        ("size", c.c_size_t), ("create", c.c_bool), ("read_only", c.c_bool),
        ("cache", c.c_uint32), ("page", c.c_uint32), ("vector", c.c_bool),
        ("dimensions", c.c_uint16), ("wal", c.c_bool),
        ("adjacency", c.c_bool), ("lock", c.c_bool),
    ]


class ValueData(c.Union):
    _fields_ = [("integer", c.c_int64), ("padding", c.c_uint64 * 2)]


class Value(c.Structure):
    _fields_ = [("tag", c.c_int), ("data", ValueData)]


def check(result):
    if result != 0:
        raise RuntimeError(f"native status {result}")


class Engine:
    def __init__(self, path):
        self.dll = c.CDLL(str(path.resolve()))
        ptr, u64, u32, size, string = c.c_void_p, c.c_uint64, c.c_uint32, c.c_size_t, c.c_char_p
        self.function("version", string)
        self.function("open_v4", c.c_int, string, c.POINTER(Options), c.POINTER(ptr))
        self.function("close", c.c_int, ptr)
        self.function("begin", c.c_int, ptr, c.c_int, c.POINTER(ptr))
        for name in ("commit", "rollback"):
            self.function(name, c.c_int, ptr)
        self.function("node_create", c.c_int, ptr, string, c.POINTER(u64))
        self.function("node_delete", c.c_int, ptr, u64)
        self.function("node_set_property", c.c_int, ptr, u64, string, c.POINTER(Value))
        self.function("node_get_property", c.c_int, ptr, u64, string, c.POINTER(Value))
        self.function("value_free", None, c.POINTER(Value))
        self.function("edge_create", c.c_int, ptr, u64, u64, string, c.POINTER(u64))
        self.function("get_nodes_by_label_txn", c.c_int, ptr, string, size, c.POINTER(c.POINTER(u64)), c.POINTER(size))
        self.function("free_node_ids", None, c.POINTER(u64), size)
        self.function("serialize", c.c_int, ptr, c.POINTER(ptr), c.POINTER(size))
        self.function("free_bytes", None, ptr, size)
        self.function("deserialize", c.c_int, ptr, size, c.POINTER(Options), c.POINTER(ptr))
        self.function("node_set_vector", c.c_int, ptr, u64, string, c.POINTER(c.c_float), u32)
        if hasattr(self.dll, "lattice_node_detach_delete"):
            self.function("node_detach_delete", c.c_int, ptr, u64)

    def function(self, name, result, *args):
        function = getattr(self.dll, "lattice_" + name)
        function.restype = result
        function.argtypes = args
        setattr(self, name, function)

    def open(self, path, create=False, read_only=False, vector=False):
        options = Options(c.sizeof(Options), create, read_only, 16, 4096, vector, 2, True, False, True)
        db = c.c_void_p()
        encoded = b":memory:" if path == Path(":memory:") else str(path.resolve()).encode()
        return self.open_v4(encoded, c.byref(options), c.byref(db)), db

    def transaction(self, db, write):
        txn = c.c_void_p()
        check(self.begin(db, int(write), c.byref(txn)))
        return txn

    def insert(self, txn, logical):
        node = c.c_uint64()
        check(self.node_create(txn, b"EntryMirror", c.byref(node)))
        value = Value(2, ValueData(integer=logical))
        check(self.node_set_property(txn, node, b"logical", c.byref(value)))
        return node.value

    def read_rows(self, db):
        txn = self.transaction(db, False)
        nodes = c.POINTER(c.c_uint64)()
        count = c.c_size_t()
        label = b"EntryMirror"
        check(self.get_nodes_by_label_txn(txn, label, len(label), c.byref(nodes), c.byref(count)))
        try:
            rows = []
            for index in range(count.value):
                value = Value()
                check(self.node_get_property(txn, nodes[index], b"logical", c.byref(value)))
                try:
                    assert value.tag == 2
                    rows.append([nodes[index], value.data.integer])
                finally:
                    self.value_free(c.byref(value))
            return sorted(rows)
        finally:
            self.free_node_ids(nodes, count)
            check(self.rollback(txn))

    def reopen(self, path, read_only=False):
        status, db = self.open(path, read_only=read_only)
        if status != 0:
            return {"open": status}
        try:
            return {"open": status, "rows": self.read_rows(db)}
        finally:
            check(self.close(db))

    def read_snapshot(self, image):
        restored = c.c_void_p()
        storage = c.create_string_buffer(image)
        status = self.deserialize(storage, len(image), None, c.byref(restored))
        if status != 0:
            return {"open": status}
        try:
            return {"open": status, "rows": self.read_rows(restored)}
        finally:
            check(self.close(restored))


def hold(dll, path):
    engine = Engine(dll)
    status, db = engine.open(path, create=True)
    check(status)
    committed = []
    for logical in (101, 102, 103):
        txn = engine.transaction(db, True)
        committed.append(engine.insert(txn, logical))
        check(engine.commit(txn))
    txn = engine.transaction(db, True)
    pending = engine.insert(txn, 999)
    print(json.dumps({"committed": committed, "pending": pending}), flush=True)
    sys.stdin.read()


def crash_fixture(dll, path):
    child = subprocess.Popen(
        [sys.executable, str(Path(__file__).resolve()), "hold", str(dll.resolve()), str(path.resolve())],
        stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True,
    )
    try:
        receipt = json.loads(child.stdout.readline())
        child.kill()
        _, errors = child.communicate(timeout=15)
        assert not errors, errors
        return receipt
    finally:
        if child.poll() is None:
            child.kill()
            child.communicate(timeout=15)


def copy_family(source, target):
    for suffix in ("", "-wal", "-journal"):
        member = Path(f"{source}{suffix}")
        if member.exists():
            shutil.copyfile(member, Path(f"{target}{suffix}"))


def observe(dll, path):
    result = subprocess.run(
        [sys.executable, str(Path(__file__).resolve()), "observe", str(dll.resolve()), str(path.resolve())],
        capture_output=True, text=True, timeout=20,
    )
    if result.returncode == 0:
        return json.loads(result.stdout)
    raise RuntimeError(f"observer failed with 0x{result.returncode & 0xFFFFFFFF:08x}: {result.stderr}")


def family_hashes(path):
    return {
        suffix or "database": hashlib.sha256(member.read_bytes()).hexdigest()
        for suffix in ("", "-wal", "-journal")
        if (member := Path(f"{path}{suffix}")).exists()
    }


def clean_and_semantics(engine, path):
    status, db = engine.open(path, create=True)
    check(status)
    write = engine.transaction(db, True)
    a = engine.insert(write, 42)
    b = engine.insert(write, 42)
    check(engine.commit(write))
    write = engine.transaction(db, True)
    engine.insert(write, 999)
    check(engine.rollback(write))
    found = engine.read_rows(db)
    assert found == [[a, 42], [b, 42]], found
    snapshot, length = c.c_void_p(), c.c_size_t()
    file_serialize = engine.serialize(db, c.byref(snapshot), c.byref(length))
    if file_serialize == 0:
        engine.free_bytes(snapshot, length)
    check(engine.close(db))
    reopened = engine.reopen(path)
    assert reopened == {"open": 0, "rows": found}, reopened

    status, db = engine.open(Path(":memory:"), create=True)
    check(status)
    write = engine.transaction(db, True)
    engine.insert(write, 42)
    engine.insert(write, 42)
    check(engine.commit(write))
    check(engine.serialize(db, c.byref(snapshot), c.byref(length)))
    try:
        image = c.string_at(snapshot, length.value)
    finally:
        engine.free_bytes(snapshot, length)
    assert engine.read_snapshot(image) == {"open": 0, "rows": found}
    path.with_suffix(".snapshot").write_bytes(image)
    check(engine.close(db))

    status, db = engine.open(path.with_suffix(".behavior"), create=True)
    check(status)
    write = engine.transaction(db, True)
    node = engine.insert(write, 1)
    peer = engine.insert(write, 2)
    edge = c.c_uint64()
    check(engine.edge_create(write, node, peer, b"LINK", c.byref(edge)))
    null_value = Value()
    check(engine.node_set_property(write, node, b"logical", c.byref(null_value)))
    got = Value()
    property_status = engine.node_get_property(write, node, b"logical", c.byref(got))
    property_kind = got.tag if property_status == 0 else None
    if property_status == 0:
        engine.value_free(c.byref(got))
    vector = (c.c_float * 2)(3, 4)
    vector_status = engine.node_set_vector(write, node, b"embedding", vector, 2)
    delete_status = engine.node_delete(write, node)
    detach_status = engine.node_detach_delete(write, node) if hasattr(engine, "node_detach_delete") else None
    check(engine.rollback(write))
    check(engine.close(db))
    return {"duplicate_logical_rows": found, "same_version_reopen": reopened,
            "snapshot_bytes": len(image), "file_serialize": file_serialize, "null_read_status": property_status,
            "null_read_tag": property_kind, "vector_without_index": vector_status,
            "plain_delete_with_edge": delete_status, "detach_delete": detach_status}


def run(base_dll, target_dll, root):
    root.mkdir(parents=True, exist_ok=False)
    base, target = Engine(base_dll), Engine(target_dll)
    assert base.version() == b"0.15.0" and target.version() == b"0.18.1"
    base_file, target_file = root / "baseline.ltdb", root / "target.ltdb"
    results = {"versions": [base.version().decode(), target.version().decode()],
               "baseline": clean_and_semantics(base, base_file),
               "target": clean_and_semantics(target, target_file)}
    migrated = root / "migrated-copy.ltdb"
    copy_family(base_file, migrated)
    before = family_hashes(migrated)
    results["target_reads_clean_base"] = target.reopen(migrated, read_only=True)
    results["read_only_preserved_clean_bytes"] = family_hashes(migrated) == before
    assert results["target_reads_clean_base"]["rows"] == results["baseline"]["duplicate_logical_rows"]
    status, db = target.open(migrated)
    check(status)
    write = target.transaction(db, True)
    target.insert(write, 43)
    check(target.commit(write))
    check(target.close(db))
    results["target_reopens_written_copy"] = target.reopen(migrated)
    results["base_reads_target_written_copy"] = base.reopen(migrated, read_only=True)
    results["base_reads_new_target_file"] = base.reopen(target_file, read_only=True)
    results["target_reads_baseline_snapshot"] = target.read_snapshot(base_file.with_suffix(".snapshot").read_bytes())
    results["baseline_reads_target_snapshot"] = base.read_snapshot(target_file.with_suffix(".snapshot").read_bytes())
    for label, dll in (("legacy", base_dll), ("target", target_dll)):
        crashed = root / f"{label}-crashed.ltdb"
        receipt = crash_fixture(dll, crashed)
        evidence = {"holder": receipt, "pre_recovery": family_hashes(crashed)}
        overlay = root / f"{label}-read-only.ltdb"
        copy_family(crashed, overlay)
        before_overlay = family_hashes(overlay)
        evidence["target_read_only_overlay"] = target.reopen(overlay, read_only=True)
        evidence["preserved_overlay_input"] = family_hashes(overlay) == before_overlay
        consumers = (("baseline", base, base_dll), ("target", target, target_dll)) if label == "legacy" else (("target", target, target_dll),)
        for reader, engine, reader_dll in consumers:
            for how in ("clean_tail", "short_final", "bad_middle", "bad_final"):
                replica = root / f"{label}-{reader}-{how}.ltdb"
                copy_family(crashed, replica)
                wal = Path(f"{replica}-wal")
                raw = bytearray(wal.read_bytes())
                frame_size, declared = struct.unpack_from("<IQ", raw, 4)
                assert declared >= 3 and len(raw) >= 4096 + frame_size * declared
                evidence["wal_frame_size"] = frame_size
                evidence["wal_declared_frames"] = declared
                evidence["wal_version"] = struct.unpack_from("<H", raw, 40)[0]
                if how == "short_final":
                    wal.write_bytes(raw[:4096 + frame_size * (declared - 1) + frame_size // 2])
                if how.startswith("bad_"):
                    index = 0 if how == "bad_middle" else declared - 1
                    raw[4096 + frame_size * index + 32] ^= 0x40
                    wal.write_bytes(raw)
                result = observe(reader_dll, replica)
                if how == "clean_tail":
                    assert result == {"open": 0, "rows": [[n, v] for n, v in zip(receipt["committed"], (101, 102, 103))]}, result
                if how == "bad_middle":
                    assert result.get("open") != 0, result
                evidence[f"{reader}_{how}"] = result
                if how == "short_final" and result.get("open") == 0:
                    status, db = engine.open(replica)
                    check(status)
                    txn = engine.transaction(db, True)
                    node = engine.insert(txn, 104)
                    check(engine.commit(txn))
                    check(engine.close(db))
                    appended = observe(reader_dll, replica)
                    assert appended == {"open": 0, "rows": sorted(result["rows"] + [[node, 104]])}, appended
                    evidence[f"{reader}_{how}_append_reopen"] = appended
        results[f"{label}_crash"] = evidence
    print(json.dumps(results, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["run", "hold", "observe"])
    parser.add_argument("first", type=Path)
    parser.add_argument("second", type=Path)
    parser.add_argument("third", type=Path, nargs="?")
    args = parser.parse_args()
    if args.mode == "hold":
        hold(args.first, args.second)
    elif args.mode == "observe":
        try:
            print(json.dumps(Engine(args.first).reopen(args.second)))
        except OSError as error:
            if error.winerror is None:
                raise
            print(json.dumps({"windows_exception": f"0x{error.winerror & 0xFFFFFFFF:08x}"}))
    else:
        if args.third is None:
            parser.error("run needs baseline DLL, target DLL, and a new fixture directory")
        run(args.first, args.second, args.third)
