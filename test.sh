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

echo "== program: sample/web (JSON by path, criteria as text, Http.Local, the kv document store), native output vs .NET output"
./sangre.sh build sample/web
rm -rf out/web/store-net out/web/store-native
SANGRE_STORE=out/web/store-net dotnet run --project sample/web > out/web/dotnet.txt
SANGRE_STORE=out/web/store-native ./out/web/web > out/web/native.txt
diff out/web/dotnet.txt out/web/native.txt && echo "same output ($(wc -l < out/web/native.txt | tr -d ' ') lines)"

echo "== program: sample/Lists.cs (List<T>), native output vs .NET output"
./sangre.sh build sample/Lists.cs
dotnet run sample/Lists.cs > out/lists/dotnet.txt
./out/lists/lists > out/lists/native.txt
diff out/lists/dotnet.txt out/lists/native.txt && echo "same output ($(wc -l < out/lists/native.txt | tr -d ' ') lines)"

echo "== program: sample/Names.cs (two names for one object), native output vs .NET output"
./sangre.sh build sample/Names.cs
dotnet run sample/Names.cs > out/names/dotnet.txt
./out/names/names > out/names/native.txt
diff out/names/dotnet.txt out/names/native.txt && echo "same output ($(wc -l < out/names/native.txt | tr -d ' ') lines)"

echo "== program: sample/Shapes.cs (base classes, virtual methods, interfaces), native output vs .NET output"
./sangre.sh build sample/Shapes.cs
dotnet run sample/Shapes.cs > out/shapes/dotnet.txt
./out/shapes/shapes > out/shapes/native.txt
diff out/shapes/dotnet.txt out/shapes/native.txt && echo "same output ($(wc -l < out/shapes/native.txt | tr -d ' ') lines)"

echo "== program: sample/Queries.cs (LINQ), native output vs .NET output"
./sangre.sh build sample/Queries.cs
dotnet run sample/Queries.cs > out/queries/dotnet.txt
./out/queries/queries > out/queries/native.txt
diff out/queries/dotnet.txt out/queries/native.txt && echo "same output ($(wc -l < out/queries/native.txt | tr -d ' ') lines)"

echo "== program: sample/More.cs (switch expressions, patterns, StringBuilder, lambdas in variables), native output vs .NET output"
./sangre.sh build sample/More.cs
dotnet run sample/More.cs > out/more/dotnet.txt
./out/more/more > out/more/native.txt
diff out/more/dotnet.txt out/more/native.txt && echo "same output ($(wc -l < out/more/native.txt | tr -d ' ') lines)"

echo "== tests: sample/checks is an xUnit project; the same [Fact] methods run natively"
./sangre.sh test sample/checks

if command -v lldb >/dev/null; then
  echo "== debugger: a stop at a C# line shows the variables there"
  ./sangre.sh debug sample/Shapes.cs --break Shapes.cs:83 > out/shapes/debug.txt
  grep -q "stopped at sample/Shapes.cs(83)" out/shapes/debug.txt && grep -q "total = 31" out/shapes/debug.txt && echo "stopped at Shapes.cs(83) with total = 31"
fi

echo "== program: sample/Generics.cs (generic classes, more Dictionary), native output vs .NET output"
./sangre.sh build sample/Generics.cs
dotnet run sample/Generics.cs > out/generics/dotnet.txt
./out/generics/generics > out/generics/native.txt
diff out/generics/dotnet.txt out/generics/native.txt && echo "same output ($(wc -l < out/generics/native.txt | tr -d ' ') lines)"

echo "== program: sample/Shared.cs (one object in two lists, linked list, tree), native output vs .NET output"
./sangre.sh build sample/Shared.cs
dotnet run sample/Shared.cs > out/shared/dotnet.txt
./out/shared/shared > out/shared/native.txt
diff out/shared/dotnet.txt out/shared/native.txt && echo "same output ($(wc -l < out/shared/native.txt | tr -d ' ') lines)"

echo "== program: sample/Free.cs (shared objects are freed), native output vs .NET output"
./sangre.sh build sample/Free.cs
dotnet run sample/Free.cs > out/free/dotnet.txt
./out/free/free > out/free/native.txt
diff out/free/dotnet.txt out/free/native.txt && echo "same output ($(wc -l < out/free/native.txt | tr -d ' ') lines)"

echo "== program: sample/FreeInside.cs (shared objects are freed inside any method), native output vs .NET output"
./sangre.sh build sample/FreeInside.cs
dotnet run sample/FreeInside.cs > out/freeinside/dotnet.txt
./out/freeinside/freeinside > out/freeinside/native.txt
diff out/freeinside/dotnet.txt out/freeinside/native.txt && echo "same output ($(wc -l < out/freeinside/native.txt | tr -d ' ') lines)"

echo "== program: sample/Order.cs (string order as in .NET), native output vs .NET output"
./sangre.sh build sample/Order.cs
dotnet run sample/Order.cs > out/order/dotnet.txt
./out/order/order > out/order/native.txt
diff out/order/dotnet.txt out/order/native.txt && echo "same output ($(wc -l < out/order/native.txt | tr -d ' ') lines)"

echo "== program: sample/Gaps.cs (initializers after constructors, tuples, HashSet, virtual generic methods), native output vs .NET output"
./sangre.sh build sample/Gaps.cs
dotnet run sample/Gaps.cs > out/gaps/dotnet.txt
./out/gaps/gaps > out/gaps/native.txt
diff out/gaps/dotnet.txt out/gaps/native.txt && echo "same output ($(wc -l < out/gaps/native.txt | tr -d ' ') lines)"

echo "== program: sample/Lambdas.cs (lambdas and methods as values, captured variables), native output vs .NET output"
./sangre.sh build sample/Lambdas.cs
dotnet run sample/Lambdas.cs > out/lambdas/dotnet.txt
./out/lambdas/lambdas > out/lambdas/native.txt
diff out/lambdas/dotnet.txt out/lambdas/native.txt && echo "same output ($(wc -l < out/lambdas/native.txt | tr -d ' ') lines)"

echo "== program: sample/GenericFamilies.cs (generic classes with base classes and interfaces), native output vs .NET output"
./sangre.sh build sample/GenericFamilies.cs
dotnet run sample/GenericFamilies.cs > out/genericfamilies/dotnet.txt
./out/genericfamilies/genericfamilies > out/genericfamilies/native.txt
diff out/genericfamilies/dotnet.txt out/genericfamilies/native.txt && echo "same output ($(wc -l < out/genericfamilies/native.txt | tr -d ' ') lines)"

echo "== program: sample/Nulls.cs (string?, int?, objects that may be null), native output vs .NET output"
./sangre.sh build sample/Nulls.cs
dotnet run sample/Nulls.cs > out/nulls/dotnet.txt
./out/nulls/nulls > out/nulls/native.txt
diff out/nulls/dotnet.txt out/nulls/native.txt && echo "same output ($(wc -l < out/nulls/native.txt | tr -d ' ') lines)"

echo "== program: sample/Exceptions.cs (throw, try, catch, finally, uncaught), native output and exit code vs .NET"
./sangre.sh build sample/Exceptions.cs
dotnet run sample/Exceptions.cs > out/exceptions/dotnet.txt 2> out/exceptions/dotnet.err && exit 1 || echo $? > out/exceptions/dotnet.code
./out/exceptions/exceptions > out/exceptions/native.txt 2> out/exceptions/native.err && exit 1 || echo $? > out/exceptions/native.code
diff out/exceptions/dotnet.txt out/exceptions/native.txt && diff out/exceptions/dotnet.code out/exceptions/native.code && echo "same output ($(wc -l < out/exceptions/native.txt | tr -d ' ') lines), same exit code"
head -1 out/exceptions/dotnet.err > out/exceptions/dotnet.first; diff out/exceptions/dotnet.first out/exceptions/native.err && echo "same message for the uncaught exception"

echo "== tests: sample/calc ([Test] methods), run natively"
./sangre.sh test sample/calc

echo "== window: sample/Counter.cs builds (run out/counter/counter to see it)"
./sangre.sh build sample/Counter.cs

echo "== window: sample/Team.cs builds (a window whose state holds shared objects)"
./sangre.sh build sample/Team.cs

echo "== window: sample/Browser.cs builds (run out/browser/browser from this folder to see it)"
./sangre.sh build sample/Browser.cs

echo "== window: sample/Fetch.cs builds (a window that asks a server for JSON)"
./sangre.sh build sample/Fetch.cs

echo "== window: sample/Form.cs builds (a data form and a grid: dropdown, radio, checkbox, slider, dialog)"
./sangre.sh build sample/Form.cs

echo "== window: sample/Schema.cs builds (a form drawn from a JSON Schema)"
./sangre.sh build sample/Schema.cs

echo "== window: sample/Gallery.cs builds (every control; the pictures in docs/CONTROLS.md come from it)"
./sangre.sh build sample/Gallery.cs

echo "== window: sample/Studio.cs builds (run out/studio/studio from this folder to see it)"
./sangre.sh build sample/Studio.cs
echo "== tools: doctor, and check accepts a sample and refuses a list with two owners"
./sangre.sh doctor
./sangre.sh check sample/Hello.cs
printf 'using System.Collections.Generic;\nclass Box { public List<int> Items = new List<int>(); }\nstatic class P { static void Main() { var items = new List<int>(); var box = new Box(); box.Items = items; items.Add(1); System.Console.WriteLine(box.Items.Count); } }\n' > out/Bad.cs
if ./sangre.sh check out/Bad.cs; then echo "check let a list through that has two owners"; exit 1; fi
echo "ALL OK"
