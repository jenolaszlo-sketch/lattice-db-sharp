"""C ABI declarations and graph read/write helpers from the historical qualification harness.
No historical fixture, oracle, mutation or campaign logic is imported."""
import ctypes as c
from pathlib import Path
LABEL = b"ArchProbe"
class Options(c.Structure):
    _fields_ = [
        ("size", c.c_size_t), ("create", c.c_bool), ("read_only", c.c_bool),
        ("cache_size_mb", c.c_uint32), ("page_size", c.c_uint32),
        ("enable_vector", c.c_bool), ("vector_dimensions", c.c_uint16),
        ("enable_wal", c.c_bool), ("enable_adjacency_cache", c.c_bool),
        ("lock", c.c_bool),
    ]


class ValueData(c.Union):
    _fields_ = [("integer", c.c_int64), ("padding", c.c_uint64 * 2)]


class Value(c.Structure):
    _fields_ = [("tag", c.c_int), ("data", ValueData)]


def check(status, operation="native"):
    if status != 0:
        raise RuntimeError(f"{operation} returned {status}")


class Engine:
    def __init__(self, dll):
        self.dll = c.CDLL(str(Path(dll).resolve()))
        ptr, u64, u32, size, string = c.c_void_p, c.c_uint64, c.c_uint32, c.c_size_t, c.c_char_p
        self.fn("version", string)
        self.fn("open_v4", c.c_int, string, c.POINTER(Options), c.POINTER(ptr))
        self.fn("close", c.c_int, ptr)
        self.fn("begin", c.c_int, ptr, c.c_int, c.POINTER(ptr))
        self.fn("commit", c.c_int, ptr)
        self.fn("rollback", c.c_int, ptr)
        self.fn("node_create", c.c_int, ptr, string, c.POINTER(u64))
        self.fn("node_set_property", c.c_int, ptr, u64, string, c.POINTER(Value))
        self.fn("node_get_property", c.c_int, ptr, u64, string, c.POINTER(Value))
        self.fn("value_free", None, c.POINTER(Value))
        self.fn("get_nodes_by_label_txn", c.c_int, ptr, string, size,
                c.POINTER(c.POINTER(u64)), c.POINTER(size))
        self.fn("free_node_ids", None, c.POINTER(u64), size)

    def fn(self, name, result, *args):
        function = getattr(self.dll, "lattice_" + name)
        function.restype = result
        function.argtypes = args
        setattr(self, name, function)

    def open(self, path, create=False, read_only=False):
        options = Options(c.sizeof(Options), create, read_only, 16, 4096, False, 2, True, False, True)
        db = c.c_void_p()
        status = self.open_v4(str(path.resolve()).encode(), c.byref(options), c.byref(db))
        return status, db

    def txn(self, db, write):
        txn = c.c_void_p()
        check(self.begin(db, int(write), c.byref(txn)), "begin")
        return txn

    def insert(self, txn, logical, payload=None):
        node = c.c_uint64()
        check(self.node_create(txn, LABEL, c.byref(node)), "node_create")
        value = Value(2, ValueData(integer=logical))
        check(self.node_set_property(txn, node, b"logical", c.byref(value)), "set logical")
        if payload is not None:
            buffer = c.create_string_buffer(payload)
            blob = Value(4, ValueData(padding=(c.c_uint64 * 2)(c.addressof(buffer), len(payload))))
            check(self.node_set_property(txn, node, b"payload", c.byref(blob)), "set payload")
        return node.value

    def rows(self, db):
        txn = self.txn(db, False)
        try:
            ids = c.POINTER(c.c_uint64)()
            count = c.c_size_t()
            check(self.get_nodes_by_label_txn(txn, LABEL, len(LABEL), c.byref(ids), c.byref(count)), "list")
            out = []
            try:
                for index in range(count.value):
                    value = Value()
                    check(self.node_get_property(txn, ids[index], b"logical", c.byref(value)), "get logical")
                    try:
                        out.append([ids[index], value.data.integer])
                    finally:
                        self.value_free(c.byref(value))
            finally:
                self.free_node_ids(ids, count)
            return sorted(out)
        finally:
            check(self.rollback(txn), "rollback read")


