#!/bin/sh
# sangre build <file.cs> [outdir]
exec dotnet run --project "$(dirname "$0")/sangre" -c Release -- "$@"
