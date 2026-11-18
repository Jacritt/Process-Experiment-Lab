
print("=== LAB 3: FILESYSTEM ISOLATION ===\n")

print("WHAT IS FILESYSTEM ISOLATION?")
print("Filesystem isolation restricts the files and")
print("directories that a process can access.\n")

print("WHAT IS CHROOT?")
print("chroot is a Linux command that changes the")
print("apparent root directory for a running process.\n")

print("HOW DOES IT WORK?")
print("Normally, Linux processes use the system's")
print("root directory (/). With chroot, a process")
print("can be placed inside a different directory")
print("that becomes its apparent root directory.\n")

print("WHY IS IT USEFUL?")
print("It can help create restricted filesystem")
print("environments for certain applications and")
print("experiments.\n")

print("IMPORTANT LIMITATION")
print("chroot alone is not a complete security")
print("boundary. Additional isolation and security")
print("controls may be necessary.\n")

print("LAB OBJECTIVE")
print("Compare a normal filesystem view with a")
print("restricted filesystem view.")
