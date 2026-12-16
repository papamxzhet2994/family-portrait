#!/usr/bin/env bash
# Runs production layout/planner sources against authored Unity assets (not a Unity runtime test).
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../../.." && pwd)"
dotnet="${DOTNET_BIN:-$(command -v dotnet)}"
sdkbase="$(dirname "$(realpath "$dotnet")")"
sdk="$(find "$sdkbase/sdk" -mindepth 1 -maxdepth 1 -type d -name '8.*' | sort -V | tail -1)"
refs="$(find "$sdkbase/packs/Microsoft.NETCore.App.Ref" -mindepth 1 -maxdepth 1 -type d -name '8.*' | sort -V | tail -1)"
test -f "$sdk/Roslyn/bincore/csc.dll" || { echo "Install the .NET 8 SDK or set DOTNET_BIN" >&2; exit 1; }
scratch="$(mktemp -d)"
trap 'rm -rf "$scratch"' EXIT
cd "$scratch"
python3 "$here/assets.py" "$repo" "${1:-}"
cp "$here/Probe.runtimeconfig.json" .
src="$repo/Assets/_Game/Scripts"
args=()
for f in "$refs"/ref/net8.0/*.dll; do args+=("-r:$f"); done
"$dotnet" "$sdk/Roslyn/bincore/csc.dll" -nologo -nostdlib -t:exe -nowarn:0649 -out:Probe.dll "${args[@]}" \
    "$here/Program.cs" "$here/Stubs.cs" "$src"/Floors/Generation/*.cs "$src"/Floors/EnemyEncounter*.cs \
    "$src"/Difficulty/DifficultyDefinition.cs "$src"/Enemies/EnemyVariantRules.cs
"$dotnet" Probe.dll
