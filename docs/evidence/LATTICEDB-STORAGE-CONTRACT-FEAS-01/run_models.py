import json,shutil,subprocess,sys
from pathlib import Path
from snapshot import ROOT,save,sha
scratch=Path(sys.argv[1])
scripts=[("model.py","core.json"),("lifecycle.py","lifecycle.json"),("restore_sets.py","restore-sets.json")]
commands=[]
for phase in ["primary","repeat"]:
    target=scratch/"results"/phase
    target.mkdir(parents=True,exist_ok=True)
    for script,output in scripts:
        process=subprocess.run([sys.executable,"-B",ROOT/script,target],capture_output=True,timeout=140)
        commands.append(dict(phase=phase,script=script,command=[sys.executable,"-B",script,str(target)],sha256=sha((ROOT/script).read_bytes()),
                             exit=process.returncode,stdout=process.stdout.decode(),stderr=process.stderr.decode()))
        save(ROOT/"evidence/model-commands.json",commands)
        process.check_returncode()
        assert (target/output).is_file()
for script,output in scripts:
    primary=(scratch/"results/primary"/output).read_bytes()
    assert primary==(scratch/"results/repeat"/output).read_bytes()
    (ROOT/"evidence"/output).write_bytes(primary)

