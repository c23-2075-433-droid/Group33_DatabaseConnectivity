#!/bin/sh
# Runs Tools/minigametests/MiniGameRuleTests.cs against Mini Games Mode's own
# rules - stars, accuracy, unlocking, word picking, the card grid and the
# save-record merge - without opening Unity.
#
#   Tools/test_minigame_rules.sh
#
# It compiles the real Assets/Scripts/MiniGames/MiniGameRules.cs and
# MiniGameRecords.cs with the test, using the .NET SDK inside the Unity
# install. Exit status 0 means every test passed.

set -u
ROOT=$(cd "$(dirname "$0")/.." && pwd)
UNITY=${UNITY_PATH:-/Applications/Unity/Hub/Editor/6000.6.2f1}
DOTNET="$UNITY/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"

if [ ! -x "$DOTNET" ]; then
  echo "test_minigame_rules: no dotnet at $DOTNET"
  echo "Set UNITY_PATH to the Unity version installed here, e.g."
  echo "  UNITY_PATH=/Applications/Unity/Hub/Editor/6000.6.2f1 $0"
  exit 2
fi

OUT=$(mktemp -d)
trap 'rm -rf "$OUT"' EXIT

cat > "$OUT/tests.csproj" <<'PROJ'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>disable</Nullable>
    <AssemblyName>MiniGameRuleTests</AssemblyName>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <StartupObject>MiniGameRuleTests</StartupObject>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$(GameRoot)/Assets/Scripts/MiniGames/MiniGameRules.cs" />
    <Compile Include="$(GameRoot)/Assets/Scripts/MiniGames/MiniGameRecords.cs" />
    <Compile Include="$(GameRoot)/Tools/minigametests/MiniGameRuleTests.cs" />
  </ItemGroup>
</Project>
PROJ

DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 \
  "$DOTNET" run --project "$OUT/tests.csproj" -p:GameRoot="$ROOT" -v quiet 2>&1
exit $?
