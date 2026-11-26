#include "lattice.h"

#include <stddef.h>
#include <stdio.h>

#define FIELD(name) printf(" " #name "=%zu", offsetof(lattice_open_options_v5, name))

int main(void) {
    printf("v5 size=%zu alignment=%zu", sizeof(lattice_open_options_v5), _Alignof(lattice_open_options_v5));
    FIELD(struct_size);
    FIELD(create);
    FIELD(read_only);
    FIELD(cache_size_mb);
    FIELD(page_size);
    FIELD(enable_vector);
    FIELD(vector_dimensions);
    FIELD(enable_wal);
    FIELD(enable_adjacency_cache);
    FIELD(lock);
    FIELD(sync_mode);
    FIELD(full_fsync);
    FIELD(vector_metric);
    FIELD(vector_m);
    FIELD(vector_ef_construction);
    FIELD(changefeed_retention);
    FIELD(changefeed_retention_value);
    printf("\nerrors: relationships=%d configuration=%d newer_writer=%d\n",
           LATTICE_ERROR_HAS_RELATIONSHIPS, LATTICE_ERROR_CONFIG_MISMATCH, LATTICE_ERROR_NEEDS_NEWER_WRITER);
    return 0;
}
