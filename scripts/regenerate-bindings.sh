#!/usr/bin/env bash
# scripts/regenerate-bindings.sh
# Re-generate the P/Invoke bindings in src/ZVec.Native/Generated/ZVecNative.cs
# using ClangSharp (https://github.com/dotnet/ClangSharp).
#
# Prerequisites:
#   dotnet tool install --global ClangSharpPInvokeGenerator
#   LLVM development headers installed (e.g. brew install llvm on macOS)
#
# Usage: ./scripts/regenerate-bindings.sh
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
ZVEC_SOURCE="${ZVEC_SOURCE_OVERRIDE:-$REPO_ROOT/../zvec}"
HEADER="$ZVEC_SOURCE/src/include/zvec/c_api.h"
OUTPUT_DIR="$REPO_ROOT/src/ZVec.Native/Generated"

if [[ ! -f "$HEADER" ]]; then
  echo "ERROR: c_api.h not found at $HEADER" >&2
  exit 1
fi

# Ensure tool is available
if ! command -v ClangSharpPInvokeGenerator &>/dev/null; then
  echo "ERROR: ClangSharpPInvokeGenerator not found." >&2
  echo "Install it with: dotnet tool install --global ClangSharpPInvokeGenerator" >&2
  exit 1
fi

echo "==> Generating P/Invoke bindings from $HEADER ..."

ClangSharpPInvokeGenerator \
  --file "$HEADER" \
  --include-directory "$ZVEC_SOURCE/src/include" \
  --namespace ZVec.Native \
  --output "$OUTPUT_DIR" \
  --config generate-library-import \
  --config generate-macro-bindings \
  --config exclude-empty-records \
  --libraryPath zvec \
  --methodClassName ZVecNative \
  --language csharp \
  -- \
  -x c \
  -I "$ZVEC_SOURCE/src/include"

echo "==> Done. Review changes in $OUTPUT_DIR before committing."
