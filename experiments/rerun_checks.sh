#!/bin/bash
# Run from the folder that contains experiments/:  bash rerun_checks.sh
for f in namespace_compare.sh cpu_test.py memory_test.py; do
    [ -f "experiments/$f" ] || { echo "Missing experiments/$f. Run this from your project folder."; exit 1; }
done
sudo -v || exit 1

run() {
    label="$1"; shift
    echo "##### $label"
    echo "Command: $*"
    "$@" 2>&1
    echo "Exit status: $?"
    echo
}

CPU="python3 experiments/cpu_test.py"
MEM="python3 experiments/memory_test.py"
NS="hostname lab-container; bash experiments/namespace_compare.sh"

{
    # Search for the original commands first, before this script adds new log entries
    echo "##### Earlier unshare commands"
    grep -h unshare ~/.bash_history
    sudo journalctl _COMM=sudo --no-pager | grep unshare
    echo

    run "NS: host"             bash experiments/namespace_compare.sh
    run "NS: fresh /proc"      sudo unshare --pid --uts --fork --mount-proc bash -c "$NS"
    run "NS: no fresh /proc"   sudo unshare --pid --uts --fork bash -c "$NS"

    run "Memory: unlimited, 200 MB"            sudo systemd-run --scope -q $MEM 200
    run "Memory: limit 100M, allocate 200 MB"  sudo systemd-run --scope -q -p MemoryMax=100M -p MemorySwapMax=0 $MEM 200

    echo "##### Kernel out-of-memory messages"
    sudo dmesg | grep -iE 'oom|killed process' | tail -n 20
    echo

    for i in 1 2 3 4 5; do
        run "CPU trial $i: unlimited" sudo systemd-run --scope -q $CPU
        run "CPU trial $i: quota 20%" sudo systemd-run --scope -q -p CPUQuota=20% $CPU
        run "CPU trial $i: quota 50%" sudo systemd-run --scope -q -p CPUQuota=50% $CPU
    done
} 2>&1 | tee rerun_results.txt

echo "Saved to rerun_results.txt"
