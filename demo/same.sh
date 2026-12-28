#!/bin/sh
# The proof, live: run one C# file on .NET and as a native program, and compare what they print.
#   ../same.sh Orders.cs
set -eu
name=$(basename "$1" .cs | tr 'A-Z' 'a-z')
red=$(printf '\033[1;31m'); dim=$(printf '\033[2m'); off=$(printf '\033[0m')
sangre build "$1" > /dev/null
dotnet run "$1" > "out/$name/dotnet.txt"
"./out/$name/$name" > "out/$name/native.txt"
printf '  %s%-40s %-40s%s\n' "$dim" "on .NET (dotnet run $1)" "native (out/$name/$name)" "$off"
paste -d '\t' "out/$name/dotnet.txt" "out/$name/native.txt" | while IFS="$(printf '\t')" read -r a b; do
    [ "$a" = "$b" ] && mark="$(printf '\033[32m')same$off" || mark="${red}DIFFERENT$off"
    printf '  %-40.40s %-40.40s %s\n' "$a" "$b" "$mark"
    sleep 0.15
done
echo
if diff -q "out/$name/dotnet.txt" "out/$name/native.txt" > /dev/null
then echo "${red}IDENTICAL${off}: $(wc -l < "out/$name/native.txt" | tr -d ' ') lines, and a native program of $(du -h "out/$name/$name" | cut -f1 | tr -d ' ')"
else echo "DIFFERENT"; diff "out/$name/dotnet.txt" "out/$name/native.txt"; exit 1
fi
