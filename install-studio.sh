#!/bin/sh
# Installs Sangre Studio as a macOS app: the `sangre` tool from this repo as a global dotnet tool, and
# "Sangre Studio.app" in ~/Applications. The app opens ~/SangreProjects as its solution.
set -eu
cd "$(dirname "$0")"
dotnet pack sangre -c Release -o pkg -v q
dotnet tool update -g Sangre --add-source pkg >/dev/null 2>&1 || dotnet tool install -g Sangre --add-source pkg
./sangre.sh app sample/Studio.cs out/studio --name "Sangre Studio" --folder SangreProjects
mkdir -p "$HOME/Applications"
rm -rf "$HOME/Applications/Sangre Studio.app"
cp -R "out/studio/Sangre Studio.app" "$HOME/Applications/"
echo "installed: $HOME/Applications/Sangre Studio.app (opens ~/SangreProjects)"
