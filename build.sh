#!/bin/sh
set -e
cd "$(dirname "$0")"
export PATH="$HOME/.dotnet:$PATH"
dotnet build ICE/ICE.csproj -c Release "-p:DalamudLibPath=$HOME/Library/Application Support/XIV on Mac/dalamud/Hooks/dev/" -p:EnableWindowsTargeting=true "$@"
pkill -f VBCSCompiler 2>/dev/null || true
