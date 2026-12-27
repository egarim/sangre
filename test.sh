#!/bin/sh
# Builds every sample with sangre and checks the native result against .NET running the same C#.
set -eu
cd "$(dirname "$0")"

echo "== library: sample/Logic.cs called from C# through P/Invoke"
./sangre.sh build sample/Logic.cs
dotnet run --project host -c Release

echo "== program: sample/Hello.cs, native output vs .NET output"
./sangre.sh build sample/Hello.cs
dotnet run sample/Hello.cs > out/hello/dotnet.txt
./out/hello/hello > out/hello/native.txt
diff out/hello/dotnet.txt out/hello/native.txt && echo "same output ($(wc -l < out/hello/native.txt | tr -d ' ') lines)"

echo "== program: sample/Lists.cs (List<T>), native output vs .NET output"
./sangre.sh build sample/Lists.cs
dotnet run sample/Lists.cs > out/lists/dotnet.txt
./out/lists/lists > out/lists/native.txt
diff out/lists/dotnet.txt out/lists/native.txt && echo "same output ($(wc -l < out/lists/native.txt | tr -d ' ') lines)"

echo "== window: sample/Counter.cs builds (run out/counter/counter to see it)"
./sangre.sh build sample/Counter.cs
echo "== tools: doctor, and check accepts a sample and refuses a class"
./sangre.sh doctor
./sangre.sh check sample/Hello.cs
printf 'class Order { public int Id; }\n' > out/Bad.cs
if ./sangre.sh check out/Bad.cs; then echo "check let a class through"; exit 1; fi
echo "ALL OK"
