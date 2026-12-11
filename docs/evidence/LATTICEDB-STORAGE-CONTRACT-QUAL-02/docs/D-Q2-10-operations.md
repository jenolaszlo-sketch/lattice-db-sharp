# D-Q2-10 Â· Operational feasibility
D-REM-09 provides the recoverable E-REM-11 estimates: 96 bytes per evidence record, 4,096 per evidence header, 9.6 GB for copying 100 million records, and 96 GB for scanning one billion records. At the stated hypothetical 500 MB/s, the latter is 192 seconds before verification overhead. The model's Q08 runs five named empty-state recoveries and records no byte counter, timings or throughput measurements. No independent observed E-REM-11 benchmark can be recovered from these receipts.

For unbatched commits, let a checkpoint follow every I transactions and append one genesis. After k checkpoints the evidence size is 4096 + 96k(I+1) bytes in the synthetic workload. Total checkpoint evidence writes are 4096k + 96(I+1)k(k+1)/2. These figures exclude the initial generation, WAL frames, data image, journal, storage allocation rounding and device amplification. Full-copy cost rises with lifetime history even at a fixed checkpoint interval. At one million commits per day, unbatched confirmations alone add 35.04 GB per 365 days, or 350.4 GB per decade.

| Workload | Final evidence bytes | Cumulative checkpoint evidence bytes | Coexisting evidence bytes in fixture |
|---|---:|---:|---:|
| 10 Ã— 1,000 transactions, zero additional pinned generations | 965,056 | 5,326,240 | 1,834,016 |
| 365 Ã— 10,000, one additional pinned generation | 350,439,136 | 64,131,107,360 | 1,048,437,120 |
| 100 Ã— 1,000,000, five additional pinned generations | 9,600,013,696 | 484,800,894,400 | 65,184,093,856 |

Simultaneous storage includes the target and current generation plus the selected retained old generations. Temporary space must also accommodate the checkpoint image, new WAL, journal and filesystem overhead. When allocation, copying, validation or sync fails, the currently authorized complete generation must survive. Disk exhaustion cannot justify partial activation or early release of a reader. E-Q2-15 explicitly compares available space against the evidence portion of a copy. Recovery scans O(E) evidence plus the applicable WAL and data validation. The synthetic rows do not measure throughput under read contention.

A conditional planning envelope requires bounded lifetime transaction count, checkpoint frequency, overlapping generations, and capacity for the maximum complete copy. Compaction that removes required history has no qualified rule. Batching may change record growth only if its indivisibility and membership are established. These calculations support capacity planning, not a production performance or safety recommendation. [Synthetic workload results](../evidence/experiment-results.json)
