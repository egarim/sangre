#!/bin/sh
# The proof, live: run one C# file on .NET and as a native program, and compare what they print.
#   ../same.sh Orders.cs
set -eu
name=$(basename "$1" .cs | tr 'A-Z' 'a-z')
red=$(printf '\033[1;31m'); dim=$(printf '\033[2m'); off=$(printf '\033[0m')
sangre build "$1" > /dev/null
echo "${dim}--- on .NET (dotnet run $1)${off}"
dotnet run "$1" | tee "out/$name/dotnet.txt"
echo "${dim}--- native (out/$name/$name)${off}"
"./out/$name/$name" | tee "out/$name/native.txt"
echo
if diff -q "out/$name/dotnet.txt" "out/$name/native.txt" > /dev/null
then echo "${red}IDENTICAL${off}: $(wc -l < "out/$name/native.txt" | tr -d ' ') lines, and a native program of $(du -h "out/$name/$name" | cut -f1 | tr -d ' ')"
else echo "DIFFERENT"; diff "out/$name/dotnet.txt" "out/$name/native.txt"; exit 1
fi
