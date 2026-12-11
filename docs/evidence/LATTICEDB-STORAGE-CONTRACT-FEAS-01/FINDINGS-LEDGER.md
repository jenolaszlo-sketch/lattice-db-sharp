# Findings ledger

### F-001 Â· FEAS-F01

Q2-F01 is a proof of incompatibility for the sealed local recovery predicate under the admitted restore and intact-kill obligations. [Evidence](docs/D-F03-indistinguishability.md)

### F-002 Â· FEAS-F02

Caller observation and durable commitment admit identical store images even without external restoration. [Evidence](docs/D-F05-transaction-semantics.md)

### F-003 Â· FEAS-F03

A pivotal independently restorable update cannot distinguish an exact unreturned pre-fault decision from a clean earlier cut. [Evidence](docs/D-F08-authority.md)

### F-004 Â· FEAS-F04

Post-success protection on a comparable positive lineage needs information outside any allowed stale subset. The f+1 bound depends on its hypotheses. [Evidence](docs/D-F08-authority.md)

### F-005 Â· FEAS-F05

Self-contained roots and local quorums each admit stale valid versions under the tested exact-decision profiles. [Evidence](docs/D-F07-architecture.md)

### F-006 Â· FEAS-F06

Protected authority can restore freshness at the cost of dependencies on its durability, trust and availability. [Evidence](docs/D-F15-minimum.md)

### F-007 Â· FEAS-F07

A coordinated snapshot profile can give practical local recovery relative to the selected snapshot. Partial member restores require different guarantees. [Evidence](docs/D-F14-profiles.md)

### F-008 Â· FEAS-F08

Premature retirement, forgotten token state and incompatible migration origins remain observable failure cases. [Evidence](docs/D-F12-lifecycle.md)
