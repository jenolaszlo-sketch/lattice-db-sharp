#include "lattice.h"

#include <stddef.h>
#include <stdio.h>

int main(void) {
    printf(
        "{\"pointerSize\":%zu,\"boolSize\":%zu,\"errorSize\":%zu,"
        "\"transactionModeSize\":%zu,\"queryStageSize\":%zu,\"valueTypeSize\":%zu,"
        "\"nodeIdSize\":%zu,\"edgeIdSize\":%zu,"
        "\"openOptionsV4\":{\"size\":%zu,\"structSize\":%zu,"
        "\"create\":%zu,\"readOnly\":%zu,\"cacheSizeMb\":%zu,"
        "\"pageSize\":%zu,\"enableVector\":%zu,"
        "\"vectorDimensions\":%zu,\"enableWal\":%zu,"
        "\"enableAdjacencyCache\":%zu,\"lock\":%zu},"
        "\"openOptionsV5\":{\"size\":%zu,\"structSize\":%zu,"
        "\"create\":%zu,\"readOnly\":%zu,\"cacheSizeMb\":%zu,"
        "\"pageSize\":%zu,\"enableVector\":%zu,\"vectorDimensions\":%zu,"
        "\"enableWal\":%zu,\"enableAdjacencyCache\":%zu,\"lock\":%zu,"
        "\"syncMode\":%zu,\"fullFsync\":%zu,\"vectorMetric\":%zu,"
        "\"vectorM\":%zu,\"vectorEfConstruction\":%zu,"
        "\"changefeedRetention\":%zu,\"changefeedRetentionValue\":%zu},"
        "\"value\":{\"size\":%zu,\"type\":%zu,\"boolean\":%zu,"
        "\"integer\":%zu,\"float\":%zu,\"string\":%zu,\"bytes\":%zu,"
        "\"vector\":%zu,\"list\":%zu,\"map\":%zu},"
        "\"stringValue\":{\"size\":%zu,\"pointer\":%zu,\"length\":%zu},"
        "\"vectorValue\":{\"size\":%zu,\"pointer\":%zu,\"dimensions\":%zu},"
        "\"list\":{\"size\":%zu,\"items\":%zu,\"length\":%zu},"
        "\"map\":{\"size\":%zu,\"entries\":%zu,\"length\":%zu},"
        "\"mapEntry\":{\"size\":%zu,\"key\":%zu,\"keyLength\":%zu,\"value\":%zu},"
        "\"cdcStatus\":{\"size\":%zu,\"retentionMode\":%zu,\"trackingEnabled\":%zu,"
        "\"anchorsEnabled\":%zu,\"certifiedWhole\":%zu,\"retentionValue\":%zu,"
        "\"logicalFloor\":%zu,\"oldestSequence\":%zu,\"lastSequence\":%zu,"
        "\"history\":%zu},"
        "\"cdcCapabilities\":{\"size\":%zu},\"cdcTokenSize\":%zu,\"cdcAnchorSize\":%zu}}\n",
        sizeof(void *),
        sizeof(bool),
        sizeof(lattice_error),
        sizeof(lattice_txn_mode),
        sizeof(lattice_query_error_stage),
        sizeof(lattice_value_type),
        sizeof(lattice_node_id),
        sizeof(lattice_edge_id),
        sizeof(lattice_open_options_v4),
        offsetof(lattice_open_options_v4, struct_size),
        offsetof(lattice_open_options_v4, create),
        offsetof(lattice_open_options_v4, read_only),
        offsetof(lattice_open_options_v4, cache_size_mb),
        offsetof(lattice_open_options_v4, page_size),
        offsetof(lattice_open_options_v4, enable_vector),
        offsetof(lattice_open_options_v4, vector_dimensions),
        offsetof(lattice_open_options_v4, enable_wal),
        offsetof(lattice_open_options_v4, enable_adjacency_cache),
        offsetof(lattice_open_options_v4, lock),
        sizeof(lattice_open_options_v5),
        offsetof(lattice_open_options_v5, struct_size),
        offsetof(lattice_open_options_v5, create),
        offsetof(lattice_open_options_v5, read_only),
        offsetof(lattice_open_options_v5, cache_size_mb),
        offsetof(lattice_open_options_v5, page_size),
        offsetof(lattice_open_options_v5, enable_vector),
        offsetof(lattice_open_options_v5, vector_dimensions),
        offsetof(lattice_open_options_v5, enable_wal),
        offsetof(lattice_open_options_v5, enable_adjacency_cache),
        offsetof(lattice_open_options_v5, lock),
        offsetof(lattice_open_options_v5, sync_mode),
        offsetof(lattice_open_options_v5, full_fsync),
        offsetof(lattice_open_options_v5, vector_metric),
        offsetof(lattice_open_options_v5, vector_m),
        offsetof(lattice_open_options_v5, vector_ef_construction),
        offsetof(lattice_open_options_v5, changefeed_retention),
        offsetof(lattice_open_options_v5, changefeed_retention_value),
        sizeof(lattice_value),
        offsetof(lattice_value, type),
        offsetof(lattice_value, data.bool_val),
        offsetof(lattice_value, data.int_val),
        offsetof(lattice_value, data.float_val),
        offsetof(lattice_value, data.string_val),
        offsetof(lattice_value, data.bytes_val),
        offsetof(lattice_value, data.vector_val),
        offsetof(lattice_value, data.list_val),
        offsetof(lattice_value, data.map_val),
        sizeof(((lattice_value *)0)->data.string_val),
        offsetof(lattice_value, data.string_val.ptr) - offsetof(lattice_value, data.string_val),
        offsetof(lattice_value, data.string_val.len) - offsetof(lattice_value, data.string_val),
        sizeof(((lattice_value *)0)->data.vector_val),
        offsetof(lattice_value, data.vector_val.ptr) - offsetof(lattice_value, data.vector_val),
        offsetof(lattice_value, data.vector_val.dimensions) - offsetof(lattice_value, data.vector_val),
        sizeof(lattice_list),
        offsetof(lattice_list, items),
        offsetof(lattice_list, len),
        sizeof(lattice_map),
        offsetof(lattice_map, entries),
        offsetof(lattice_map, len),
        sizeof(lattice_map_entry),
        offsetof(lattice_map_entry, key),
        offsetof(lattice_map_entry, key_len),
        offsetof(lattice_map_entry, value),
        sizeof(lattice_cdc_status_v1),
        offsetof(lattice_cdc_status_v1, retention_mode),
        offsetof(lattice_cdc_status_v1, tracking_enabled),
        offsetof(lattice_cdc_status_v1, anchors_enabled),
        offsetof(lattice_cdc_status_v1, certified_whole),
        offsetof(lattice_cdc_status_v1, retention_value),
        offsetof(lattice_cdc_status_v1, logical_floor),
        offsetof(lattice_cdc_status_v1, oldest_sequence),
        offsetof(lattice_cdc_status_v1, last_sequence),
        offsetof(lattice_cdc_status_v1, history),
        sizeof(uint64_t),
        16,
        89);
    return 0;
}
