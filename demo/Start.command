#!/bin/zsh
# Double-click before the talk: a terminal in this folder where `sangre` works, and the presentation in the browser.
cd "$(dirname "$0")"
export PATH="$PATH:$HOME/.dotnet/tools"
command -v dotnet > /dev/null || export PATH="$PATH:/opt/homebrew/share/dotnet:/usr/local/share/dotnet"
[ -n "${DOTNET_ROOT:-}" ] || export DOTNET_ROOT="$(dirname "$(realpath "$(command -v dotnet)")")"
rm -rf */out(N)
clear
sangre doctor
open presentation/index.html
echo
echo "Ready. The steps are in STEPS.md. Start with: cd 1-hello"
exec zsh -i
