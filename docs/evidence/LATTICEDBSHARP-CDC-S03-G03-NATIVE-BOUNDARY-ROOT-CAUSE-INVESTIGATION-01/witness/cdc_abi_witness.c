/*
 * LATTICEDBSHARP-CDC-S03-G03-NATIVE-BOUNDARY-ROOT-CAUSE-INVESTIGATION-01
 * Deliverable D09 - Standalone public C ABI behavioural witness.
 *
 * Discriminating experiment for F-01 (cdc/enroll PROTOCOL -16):
 *   W1: file-backed V5 open (create, retention=ALL) -> enroll   => expect OK (0)
 *   W2: in-memory  V5 open (create, retention=ALL) -> enroll   => expect the
 *       observed F-01 outcome (PROTOCOL -16) if the root-cause hypothesis
 *       (in-memory databases are refused by the enrollment precondition check)
 *       is correct.
 *   W3: in-memory  V5 open (retention=DEFAULT 0)   -> enroll   => expect
 *       DISABLED (-3) (negative control: retention off).
 *   W4: file-backed re-enroll with a foreign history          => expect refusal.
 *   W5: on W1's enrolled database: create node, commit, status, anchor.
 *
 * Loads the qualified native library at runtime (LoadLibraryA/GetProcAddress
 * on Windows, dlopen/dlsym elsewhere), mirroring the managed P/Invoke path:
 * no import library, no build-time link. Portable across the registered
 * matrix (linux-x64, win-x64, osx-arm64).
 *
 * Exit code 0 = every expectation held; 1 = expectation violated.
 */

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#ifdef _WIN32
#include <windows.h>
static void* portable_open(const char* path) { return (void*)LoadLibraryA(path); }
static void* portable_sym(void* lib, const char* name) {
    return (void*)GetProcAddress((HMODULE)lib, name);
}
static void portable_close_lib(void* lib) { (void)lib; }
static unsigned long portable_last_error(void) { return GetLastError(); }
#else
#include <dlfcn.h>
static void* portable_open(const char* path) { return dlopen(path, RTLD_NOW | RTLD_LOCAL); }
static void* portable_sym(void* lib, const char* name) { return dlsym(lib, name); }
static void portable_close_lib(void* lib) { if (lib) dlclose(lib); }
static unsigned long portable_last_error(void) { return 0; }
#endif

typedef int (*cdc_info_fn)(unsigned long long* bits, unsigned char* build_id);
typedef int (*cdc_enroll_fn)(void* db, const unsigned char* history);
typedef int (*cdc_status_fn)(void* db, unsigned char* status);
/* lattice_error is a C enum (i32 default) */
typedef int lattice_error;
typedef int (*open_v5_fn)(const char* path, const void* options, void** db_out);
typedef lattice_error (*close_fn)(void* db);
typedef lattice_error (*begin_fn)(void* db, int mode, void** txn_out);
typedef lattice_error (*commit_fn)(void* txn);
typedef lattice_error (*node_create_fn)(void* txn, const char* label, unsigned long long* node_out);
typedef const char* (*error_message_fn)(lattice_error code);

static void* g_lib;
static cdc_info_fn cdc_info;
static cdc_enroll_fn cdc_enroll;
static cdc_status_fn cdc_status;
static open_v5_fn open_v5;
static close_fn close_db;
static begin_fn begin_txn;
static commit_fn commit_txn;
static node_create_fn node_create;
static error_message_fn error_message;

static int failures = 0;

static void* must_proc(const char* name) {
    void* p = portable_sym(g_lib, name);
    if (!p) {
        printf("FATAL: export missing: %s\n", name);
        exit(2);
    }
    return p;
}

static void load_library(const char* path) {
    g_lib = portable_open(path);
    if (!g_lib) {
        printf("FATAL: cannot load %s (last-error=%lu)\n", path, portable_last_error());
        exit(2);
    }
    cdc_info = (cdc_info_fn)must_proc("lattice_cdc_info_v1");
    cdc_enroll = (cdc_enroll_fn)must_proc("lattice_cdc_enroll_v1");
    cdc_status = (cdc_status_fn)must_proc("lattice_cdc_status_v1");
    open_v5 = (open_v5_fn)must_proc("lattice_open_v5");
    close_db = (close_fn)must_proc("lattice_close");
    begin_txn = (begin_fn)must_proc("lattice_begin");
    commit_txn = (commit_fn)must_proc("lattice_commit");
    node_create = (node_create_fn)must_proc("lattice_node_create");
    error_message = (error_message_fn)must_proc("lattice_error_message");
}

/* lattice_open_options_v5 layout, transcribed from include/lattice.h lines
 * 316..337. Field order and types must match the header exactly. */
typedef struct {
    size_t struct_size;            /* Must be sizeof(lattice_open_options_v5) */
    unsigned char create;
    unsigned char read_only;
    unsigned int cache_size_mb;
    unsigned int page_size;
    unsigned char enable_vector;
    unsigned short vector_dimensions;
    unsigned char enable_wal;
    unsigned char enable_adjacency_cache;
    unsigned char lock;
    unsigned char sync_mode;
    unsigned char full_fsync;
    unsigned char vector_metric;
    unsigned short vector_m;
    unsigned short vector_ef_construction;
    unsigned char changefeed_retention;   /* lattice_changefeed_retention */
    unsigned long long changefeed_retention_value;
} open_options_v5;

#define LATTICE_CHANGEFEED_RETENTION_DEFAULT 0
#define LATTICE_CHANGEFEED_RETENTION_ALL 1

/* 16-byte history identity (non-zero, fixed for the witness) */
static const unsigned char HISTORY[16] = {
    0x9f, 0x2c, 0x40, 0x11, 0x8b, 0x5e, 0x4d, 0x7a,
    0xa1, 0xb2, 0xc3, 0xd4, 0xe5, 0xf6, 0x07, 0x18
};
static const unsigned char FOREIGN[16] = {
    0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11,
    0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11
};

static open_options_v5 default_v5(void) {
    open_options_v5 o;
    memset(&o, 0, sizeof(o));
    o.struct_size = sizeof(open_options_v5);
    o.create = 1;
    o.read_only = 0;
    o.cache_size_mb = 16;
    o.page_size = 4096;
    o.enable_vector = 0;
    o.vector_dimensions = 128;
    o.enable_wal = 1;
    o.enable_adjacency_cache = 0;
    o.lock = 1;
    o.sync_mode = 0;
    o.full_fsync = 0;
    o.vector_metric = 0;
    o.vector_m = 0;
    o.vector_ef_construction = 0;
    o.changefeed_retention = LATTICE_CHANGEFEED_RETENTION_ALL;
    o.changefeed_retention_value = 0;
    return o;
}

static void expect(const char* label, int condition) {
    if (condition) {
        printf("PASS %s\n", label);
    } else {
        printf("FAIL %s\n", label);
        failures++;
    }
}

int main(int argc, char** argv) {
    if (argc < 2) {
        printf("usage: cdc_abi_witness <path-to-native-library>\n");
        return 2;
    }
    /* Defensive cleanup so a reused machine cannot inject a pre-enrolled
     * database with a foreign history (enrollment would then fail with
     * corrupt -11 instead of exercising the intended scenarios). */
    remove("witness_file.ltdb");
    remove("witness_file.ltdb-wal");
    remove("witness_file.ltdb-journal");
    load_library(argv[1]);

    /* --- Capability discovery (documented step 1) --- */
    unsigned long long bits = 0;
    unsigned char build_id[32];
    memset(build_id, 0, sizeof(build_id));
    int rc = cdc_info(&bits, build_id);
    printf("W0 cdc_info rc=%d bits=0x%llx\n", rc, (unsigned long long)bits);
    expect("W0 cdc_info returns OK", rc == 0);
    expect("W0 all 7 capability bits reported", (bits & 0x7fULL) == 0x7fULL);

    /* --- W1: file-backed enrollment (the native contract's own fixture shape) --- */
    open_options_v5 opts = default_v5();
    void* db = NULL;
    lattice_error erc = open_v5("witness_file.ltdb", &opts, &db);
    printf("W1 open_v5(file) rc=%d (%s)\n", erc, erc == 0 ? "ok" : error_message(erc));
    expect("W1 file-backed V5 open succeeds", erc == 0 && db != NULL);
    if (db) {
        rc = cdc_enroll(db, HISTORY);
        printf("W1 cdc_enroll(file) rc=%d\n", rc);
        expect("W1 file-backed enrollment succeeds (rc==0)", rc == 0);

        /* W4: foreign identity after enrollment must be refused */
        rc = cdc_enroll(db, FOREIGN);
        printf("W4 cdc_enroll(file, foreign) rc=%d\n", rc);
        expect("W4 foreign identity refused (rc!=0)", rc != 0);

        /* W5: committed operation then status */
        void* txn = NULL;
        erc = begin_txn(db, 1 /* LATTICE_TXN_READ_WRITE */, &txn);
        expect("W5 begin succeeds", erc == 0);
        if (erc == 0) {
            unsigned long long node = 0;
            erc = node_create(txn, "Witness", &node);
            expect("W5 node_create succeeds", erc == 0);
            erc = commit_txn(txn);
            expect("W5 commit succeeds", erc == 0);
        }
        unsigned char status[56];
        memset(status, 0, sizeof(status));
        rc = cdc_status(db, status);
        printf("W5 cdc_status rc=%d retention_mode=%u tracking=%u anchors=%u last_seq=%llu\n",
               rc, status[0], status[1], status[2],
               (unsigned long long)*(unsigned long long*)(status + 32));
        expect("W5 cdc_status returns OK", rc == 0);
        expect("W5 status reports tracking enrolled", status[1] != 0);
        expect("W5 status reports anchors enrolled", status[2] != 0);
        expect("W5 status reports last_sequence > 0",
               *(unsigned long long*)(status + 32) > 0);

        erc = close_db(db);
        printf("W1 lattice_close rc=%d\n", erc);
        expect("W1 close succeeds", erc == 0);
    }

    /* --- W2: F-01 reproduction on an in-memory database --- */
    opts = default_v5();
    db = NULL;
    erc = open_v5(":memory:", &opts, &db);
    printf("W2 open_v5(:memory:) rc=%d\n", erc);
    expect("W2 in-memory V5 open succeeds", erc == 0 && db != NULL);
    if (db) {
        rc = cdc_enroll(db, HISTORY);
        printf("W2 cdc_enroll(:memory:) rc=%d  <-- F-01 observation\n", rc);
        expect("W2 in-memory enrollment fails (rc!=0)", rc != 0);
        /* The hypothesis predicts the native precondition check rejects the
         * memory VFS with InvalidArgument, which the C layer folds into
         * PROTOCOL (-16). Record the exact code either way. */
        printf("W2 observed in-memory enrollment code: %d\n", rc);
        close_db(db);
    }

    /* --- W3: negative control - retention off on in-memory --- */
    opts = default_v5();
    opts.changefeed_retention = LATTICE_CHANGEFEED_RETENTION_DEFAULT;
    db = NULL;
    erc = open_v5(":memory:", &opts, &db);
    expect("W3 in-memory V5 open (default retention) succeeds", erc == 0 && db != NULL);
    if (db) {
        rc = cdc_enroll(db, HISTORY);
        printf("W3 cdc_enroll(:memory:, retention=default) rc=%d\n", rc);
        expect("W3 retention-off enrollment is DISABLED (-3)", rc == -3);
        close_db(db);
    }

    printf("\n=== witness summary: %d failure(s) ===\n", failures);
    return failures == 0 ? 0 : 1;
}
