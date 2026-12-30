#!/bin/sh
# Copies what a Linux program is linked against (the C library's files, about 8 MB) from a Linux x64 machine into
# ~/.sangre/sysroots/linux-x64, and writes the small compiler wrapper `sangre build --target linux-x64` hands to
# Blood. Needs: ssh to that machine, gcc installed on it, and lld here (brew install lld).
#   tools/linux-sysroot.sh my-linux-box
set -e
[ -n "$1" ] || { echo "usage: tools/linux-sysroot.sh <ssh host>"; exit 2; }
R="$HOME/.sangre/sysroots/linux-x64"
T=x86_64-linux-gnu
mkdir -p "$R/bin" "$R/lib64"
G=$(ssh "$1" "ls -d /usr/lib/gcc/$T/* | sort -V | tail -1")
[ -n "$G" ] || { echo "no gcc on $1: install it there (apt install gcc)"; exit 1; }
ssh "$1" "cd / && tar czhf - ${G#/}/crt*.o ${G#/}/libgcc*.a ${G#/}/libgcc_s.so usr/lib/$T/*crt*.o usr/lib/$T/libc.so* usr/lib/$T/libc_nonshared.a usr/lib/$T/libm.so* usr/lib/$T/libmvec.so* usr/lib/$T/libdl.* usr/lib/$T/libpthread.* usr/lib/$T/librt.* usr/lib/$T/libutil.* usr/lib/$T/libresolv.* usr/lib/$T/libgcc_s.so.1 usr/lib/$T/ld-linux-x86-64.so.2 2>/dev/null" | tar xzf - -C "$R"
ln -sfn usr/lib "$R/lib"
ln -sf ../usr/lib/$T/ld-linux-x86-64.so.2 "$R/lib64/"
cat > "$R/bin/x86_64-unknown-linux-gnu-clang" <<W
#!/bin/sh
# Clang aimed at Linux x64, with the libraries copied from a Linux machine. Blood links with it (BLOOD_CC).
exec clang --target=x86_64-unknown-linux-gnu --sysroot=$R -B$R$G -L$R$G -fuse-ld=lld "\$@"
W
chmod +x "$R/bin/x86_64-unknown-linux-gnu-clang"
echo "Linux system libraries from $1 are in $R ($(du -sh "$R" | cut -f1))"
