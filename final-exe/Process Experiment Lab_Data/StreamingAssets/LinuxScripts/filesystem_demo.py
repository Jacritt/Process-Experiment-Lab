
import os
import sys
import subprocess

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(SCRIPT_DIR, "lab3-root")


def run_command(command):
    """Run a Linux command and display its output."""
    result = subprocess.run(
        command,
        text=True,
        capture_output=True
    )

    if result.stdout:
        print(result.stdout, end="")

    if result.stderr:
        print(result.stderr, end="")

    return result.returncode


def show_normal():
    print("=== NORMAL LINUX FILESYSTEM ===")
    print("This is the regular WSL filesystem view.\n")

    print("Root directory: /")
    run_command(["ls", "-la", "/"])


def show_restricted():
    print("=== ACTUAL CHROOT FILESYSTEM ===")
    print("Entering our controlled filesystem with chroot.\n")

    command = [
        "chroot",
        ROOT,
        "/bin/busybox",
        "sh",
        "-c",
        """
        echo 'Current directory:'
        /bin/busybox pwd

        echo
        echo 'Root directory contents:'
        /bin/busybox ls /

        echo
        echo 'Configuration file:'
        /bin/busybox cat /etc/config.txt

        echo
        echo 'Student notes:'
        /bin/busybox cat /home/student/notes.txt

        echo
        echo 'Temporary file:'
        /bin/busybox cat /tmp/example.txt
        """
    ]

    result = subprocess.run(
        command,
        text=True,
        capture_output=True
    )

    if result.stdout:
        print(result.stdout, end="")

    if result.stderr:
        print(result.stderr, end="")

    if result.returncode != 0:
        print("\nERROR: The chroot experiment failed.")
        print("Make sure it is being run with root privileges.")


def show_comparison():
    show_normal()

    print("\n" + "=" * 50 + "\n")

    show_restricted()

    print("\n=== EXPERIMENT SUMMARY ===")
    print("The normal and restricted filesystem views differ.")
    print("The chroot command changes the apparent root directory.")
    print("Files inside the restricted root are accessible")
    print("using paths relative to that root.")
    print("\nImportant limitation:")
    print("chroot alone is not a complete security boundary.")
    print("It does not independently isolate processes,")
    print("the network, or the shared Linux kernel.")


if __name__ == "__main__":
    if not os.path.isdir(ROOT):
        print("ERROR: Example filesystem directory not found.")
        sys.exit(1)

    if not os.path.isfile(os.path.join(ROOT, "bin", "busybox")):
        print("ERROR: Static BusyBox executable not found.")
        sys.exit(1)

    mode = sys.argv[1] if len(sys.argv) > 1 else "compare"

    if mode == "normal":
        show_normal()
    elif mode == "restricted":
        show_restricted()
    else:
        show_comparison()
