#!/usr/bin/env bash
#
# End-to-end demo: build a multi-targeted NuGet package, "release" it to a local
# feed, install it into two console apps on different target frameworks, and show
# which code each one actually executes.
#
# Everything happens on this machine. No nuget.org push, no CI, no cloud.

set -euo pipefail

cd "$(dirname "$0")"
export PATH="$HOME/.dotnet:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

PACKAGE_ID="MultiTargetDemo.Library"
PACKAGE_VERSION="1.0.0"
# NuGet stores cache folders lowercased. macOS ships bash 3.2, which has no ${x,,}
# expansion, so lowercase via tr for portability.
PACKAGE_ID_LOWER=$(printf '%s' "$PACKAGE_ID" | tr '[:upper:]' '[:lower:]')

# ── presentation helpers ─────────────────────────────────────────────────────
bold=$(tput bold 2>/dev/null || true)
dim=$(tput dim 2>/dev/null || true)
reset=$(tput sgr0 2>/dev/null || true)

step() {
  printf '\n%s╭─────────────────────────────────────────────────────────────────╮%s\n' "$bold" "$reset"
  printf '%s│ %-63s │%s\n' "$bold" "$1" "$reset"
  printf '%s╰─────────────────────────────────────────────────────────────────╯%s\n' "$bold" "$reset"
}

note() { printf '%s   %s%s\n' "$dim" "$1" "$reset"; }

# ── 1. clean ─────────────────────────────────────────────────────────────────
step "1/7  Clean previous artifacts"

rm -rf local-feed/*.nupkg local-feed/*.snupkg

# NuGet caches extracted packages by id+version. Re-packing 1.0.0 after editing
# the source would otherwise install the STALE dll with no warning at all. This
# is the single most common way this exercise wastes an hour.
rm -rf ".nuget-packages/${PACKAGE_ID_LOWER}"
note "removed old .nupkg and the cached copy of ${PACKAGE_ID} ${PACKAGE_VERSION}"

# ── 2. test ──────────────────────────────────────────────────────────────────
step "2/7  Test the library on BOTH target frameworks"

note "one 'dotnet test' invocation runs the suite twice, once per TFM"
dotnet test tests/MultiTargetDemo.Library.Tests/MultiTargetDemo.Library.Tests.csproj \
  --nologo --verbosity quiet 2>&1 | grep -E "Passed!|Failed!|error" || true

note "note the differing test counts: the net10.0 run has extra FastProcessor tests"

# ── 3. pack ──────────────────────────────────────────────────────────────────
step "3/7  Pack: release the package to the local feed"

dotnet pack src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj \
  -c Release --nologo --verbosity quiet
note "output: ./local-feed/${PACKAGE_ID}.${PACKAGE_VERSION}.nupkg"
note "./nuget.config registers ./local-feed as a package source, so 'dotnet add"
note "package' finds it exactly as it would find a package on nuget.org"

# ── 4. inspect ───────────────────────────────────────────────────────────────
step "4/7  Look inside the .nupkg: this is the whole mechanism"

unzip -l "local-feed/${PACKAGE_ID}.${PACKAGE_VERSION}.nupkg" \
  | grep -vE "_rels|\[Content_Types\]|package/services" \
  | sed 's/^/   /'

note "TWO lib/ folders, one per TFM. NuGet compares the folder names against the"
note "consuming project's <TargetFramework> and references the best match."

step "4b   The .nuspec dependency groups"

unzip -p "local-feed/${PACKAGE_ID}.${PACKAGE_VERSION}.nupkg" "${PACKAGE_ID}.nuspec" \
  | sed -n '/<dependencies>/,/<\/dependencies>/p' | sed 's/^/   /'

note "each TFM gets its own dependency group — they can differ entirely"

# ── 5 & 6. run both consumers ────────────────────────────────────────────────
step "5/7  Consumer A: the .NET 8 app"

dotnet run --project samples/ConsoleApp.Net8 --nologo --verbosity quiet

step "6/7  Consumer B: the .NET 10 app"

dotnet run --project samples/ConsoleApp.Net10 --nologo --verbosity quiet

# ── 7. prove the compile-time boundary ───────────────────────────────────────
step "7/7  Prove the boundary: net8 app calling the net10-only API"

note "temporarily uncommenting the FastProcessor lines in ConsoleApp.Net8..."

BACKUP=$(mktemp)
cp samples/ConsoleApp.Net8/Program.cs "$BACKUP"
# shellcheck disable=SC2016
trap 'cp "$BACKUP" samples/ConsoleApp.Net8/Program.cs; rm -f "$BACKUP"' EXIT

sed -i.tmp \
  -e 's|^// var processor = new FastProcessor();|var processor = new FastProcessor();|' \
  -e 's|^// Console.WriteLine(processor.Process(\["alpha", "beta"\]));|Console.WriteLine(processor.Process(["alpha", "beta"]));|' \
  samples/ConsoleApp.Net8/Program.cs
rm -f samples/ConsoleApp.Net8/Program.cs.tmp

printf '\n'
if dotnet build samples/ConsoleApp.Net8 --nologo --verbosity quiet >/dev/null 2>&1; then
  printf '   UNEXPECTED: the net8.0 build succeeded. The demo is broken.\n'
else
  # `|| true` is required: this build is EXPECTED to fail, and under
  # `set -o pipefail` its non-zero status would otherwise abort the script via
  # `set -e` before the summary below ever prints.
  dotnet build samples/ConsoleApp.Net8 --nologo 2>&1 \
    | grep -E "error CS" | head -1 | sed 's/^/   /' || true
  printf '\n'
  note "exactly as intended — the type is absent from lib/net8.0/"
fi

# trap restores Program.cs

printf '\n%s╭─────────────────────────────────────────────────────────────────╮%s\n' "$bold" "$reset"
printf '%s│ Done. One package, one version, two different sets of code.      │%s\n' "$bold" "$reset"
printf '%s╰─────────────────────────────────────────────────────────────────╯%s\n\n' "$bold" "$reset"
