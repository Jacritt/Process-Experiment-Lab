
import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(SCRIPT_DIR, "lab3-root")

def display_tree(directory, prefix=""):
    items = sorted(os.listdir(directory))

    for index, item in enumerate(items):
        path = os.path.join(directory, item)
        is_last = index == len(items) - 1

        connector = "└── " if is_last else "├── "
        print(prefix + connector + item)

        if os.path.isdir(path):
            extension = "    " if is_last else "│   "
            display_tree(path, prefix + extension)


def show_normal():
    print("=== NORMAL LINUX FILESYSTEM ===")
    print("The normal Linux filesystem starts at /.\n")
    print("/")
    print("├── home")
    print("├── etc")
    print("├── usr")
    print("├── var")
    print("├── tmp")
    print("└── dev")
    print("\nThis is an illustrative directory structure.")


def show_restricted():
    print("=== RESTRICTED EXAMPLE FILESYSTEM ===")
    print("This is our controlled example directory.\n")
    print("/")
    display_tree(ROOT)
    print("\nThis directory is used to demonstrate")
    print("a restricted filesystem view.")


def show_comparison():
    show_normal()
    print("\n\n" + "=" * 40 + "\n")
    show_restricted()

    print("\n=== EXPERIMENT SUMMARY ===")
    print("The two directory structures are different.")
    print("A chroot environment can change the apparent")
    print("root directory seen by a process.")
    print("\nThis demonstration is a simulation.")
    print("It does not execute the chroot command.")


if __name__ == "__main__":
    if not os.path.isdir(ROOT):
        print("ERROR: Example filesystem directory not found.")
        sys.exit(1)

    mode = sys.argv[1] if len(sys.argv) > 1 else "compare"

    if mode == "normal":
        show_normal()
    elif mode == "restricted":
        show_restricted()
    else:
        show_comparison()
