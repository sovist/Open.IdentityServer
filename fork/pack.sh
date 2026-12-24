#!/usr/bin/env bash
# Packs the fork's five packages as <version> into nuget/ and runs every test project against them, on .NET 10 and .NET 11.
# Usage: bash fork/pack.sh <version>
set -euo pipefail

version="${1:?usage: bash fork/pack.sh <version>}"
cd "$(dirname "$0")/.."

# NuGet.config restores from nuget/, so each package is packed before the ones that reference it
mkdir -p nuget
rm -f nuget/Fork.Open.IdentityServer*.nupkg

for project in Storage Open.IdentityServer EntityFramework.Storage EntityFramework AspNetIdentity; do
    dotnet pack "src/$project/src" --configuration Release -p:ForkVersion="$version" --output nuget
done

# One framework at a time: the EF tests of both use the same LocalDB databases
for tests in \
    src/Storage/tests/Open.IdentityServer.Storage.UnitTests \
    src/Open.IdentityServer/test/Open.IdentityServer.UnitTests \
    src/Open.IdentityServer/test/Open.IdentityServer.IntegrationTests \
    src/EntityFramework.Storage/test/UnitTests \
    src/EntityFramework.Storage/test/IntegrationTests \
    src/EntityFramework/test/Open.IdentityServer.EntityFramework.Tests; do
    dotnet test "$tests" --configuration Release -p:ForkVersion="$version" -p:TestTfmsInParallel=false
done
