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

echo "== program: sample/Classes.cs (classes), native output vs .NET output"
./sangre.sh build sample/Classes.cs
dotnet run sample/Classes.cs > out/classes/dotnet.txt
./out/classes/classes > out/classes/native.txt
diff out/classes/dotnet.txt out/classes/native.txt && echo "same output ($(wc -l < out/classes/native.txt | tr -d ' ') lines)"

echo "== program: sample/Words.cs (Dictionary, files), native output vs .NET output"
./sangre.sh build sample/Words.cs
dotnet run sample/Words.cs > out/words/dotnet.txt
./out/words/words > out/words/native.txt
diff out/words/dotnet.txt out/words/native.txt && echo "same output ($(wc -l < out/words/native.txt | tr -d ' ') lines)"

echo "== program: sample/shop (three files), native output vs .NET output"
./sangre.sh build sample/shop
dotnet run --project sample/shop > out/shop/dotnet.txt
./out/shop/shop > out/shop/native.txt
diff out/shop/dotnet.txt out/shop/native.txt && echo "same output ($(wc -l < out/shop/native.txt | tr -d ' ') lines)"

echo "== program: sample/Lists.cs (List<T>), native output vs .NET output"
./sangre.sh build sample/Lists.cs
dotnet run sample/Lists.cs > out/lists/dotnet.txt
./out/lists/lists > out/lists/native.txt
diff out/lists/dotnet.txt out/lists/native.txt && echo "same output ($(wc -l < out/lists/native.txt | tr -d ' ') lines)"

echo "== window: sample/Counter.cs builds (run out/counter/counter to see it)"
./sangre.sh build sample/Counter.cs

echo "== window: sample/Browser.cs builds (run out/browser/browser from this folder to see it)"
./sangre.sh build sample/Browser.cs

echo "== window: sample/Studio.cs builds (run out/studio/studio from this folder to see it)"
./sangre.sh build sample/Studio.cs
echo "== tools: doctor, and check accepts a sample and refuses two names for one object"
./sangre.sh doctor
./sangre.sh check sample/Hello.cs
printf 'class Item { public int Qty; }\nstatic class P { static void Main() { var a = new Item(); var b = a; b.Qty = 1; System.Console.WriteLine(a.Qty); } }\n' > out/Bad.cs
if ./sangre.sh check out/Bad.cs; then echo "check let a shared object through"; exit 1; fi
echo "ALL OK"
