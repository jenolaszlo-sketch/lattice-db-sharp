"""Post-response two-token prefix experiment and coherent restore-profile boundary."""
from itertools import product
from pathlib import Path
import sys
from snapshot import save

def main(dest):
    history=("A","B")
    prefixes=[history[:i] for i in range(3)]
    rows=[]
    for wal,left,right in product(prefixes,repeat=3):
        # Independent historical backups contain only authentic older prefixes.
        # Positive witnesses cover payload digest and token identity in this abstraction.
        faults=sum(x!=history for x in (wal,left,right))
        prefix=max((left,right),key=len)
        returned=list(prefix) if wal[:len(prefix)]==prefix else "REFUSE"
        correct=returned==list(history) or faults and returned=="REFUSE"
        rows.append(dict(family="E-F19",case="after both observed successes",caller=list(history),wal=wal,left=left,right=right,
                         replaced_members=faults,actual=returned,oracle="recover A,B or typed refusal on alteration",
                         within_one_replacement=faults<=1,safe=bool(correct)))
    # An equal LSN on an alternate branch does not bind the payload. This is
    # a fork sensitivity experiment, deliberately outside the one-lineage positive result.
    rows.append(dict(family="E-F19",case="equal epoch and count, incomparable token identities",
                     caller=history,backup=("A","C"),weak_comparison=(len(history)==len(("A","C"))),
                     digest_or_token_comparison=(history==("A","C")),expected="refuse incomparable origins"))
    for source_root, wal in product(prefixes,repeat=2):
        ok=(source_root==wal)
        rows.append(dict(family="E-F20",case="coordinated snapshot-set reopen",selected_backup=source_root,returned_ledger=history,
                         wal=wal,validated_lineage=ok,restored_result=list(wal) if ok else "REFUSE",
                         globally_current=ok and wal==history,complete_for_selected_snapshot=ok))
    save(dest/"restore-sets.json",rows)
if __name__=="__main__":main(Path(sys.argv[1]))

