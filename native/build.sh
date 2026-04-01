#!/usr/bin/env bash
# native/build.sh — Build the zvec native shared library.
# Usage: ./native/build.sh [--debug] [--install-prefix <dir>]
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
ZVEC_SOURCE="$REPO_ROOT/../zvec"

BUILD_TYPE="Release"
INSTALL_PREFIX="$SCRIPT_DIR/output"

while [[ $# -gt 0 ]]; do
  case "$1" in
    --debug)          BUILD_TYPE="Debug"; shift ;;
    --install-prefix) INSTALL_PREFIX="$2"; shift 2 ;;
    *)                echo "Unknown option: $1" >&2; exit 1 ;;
  esac
done

if [[ ! -d "$ZVEC_SOURCE" ]]; then
  echo "ERROR: cannot find zvec source at $ZVEC_SOURCE" >&2
  echo "Clone the zvec repository alongside zvec.dotnet, or set ZVEC_SOURCE env var." >&2
  exit 1
fi

ZVEC_SOURCE="${ZVEC_SOURCE_OVERRIDE:-$ZVEC_SOURCE}"
BUILD_DIR="$SCRIPT_DIR/build-$(uname -m)-$BUILD_TYPE"

echo "==> Configuring zvec ($BUILD_TYPE) ..."
cmake -S "$ZVEC_SOURCE" \
      -B "$BUILD_DIR" \
      -DCMAKE_BUILD_TYPE="$BUILD_TYPE" \
      -DCMAKE_INSTALL_PREFIX="$INSTALL_PREFIX" \
      -DZVEC_BUILD_SHARED=ON \
      -DZVEC_BUILD_TESTS=OFF \
      -DZVEC_BUILD_EXAMPLES=OFF

echo "==> Building ..."
cmake --build "$BUILD_DIR" --parallel "$(nproc 2>/dev/null || sysctl -n hw.logicalcpu)"

echo "==> Installing to $INSTALL_PREFIX ..."
cmake --install "$BUILD_DIR"

# Copy the shared library to the runtimes folder expected by NuGet native packaging
RID=""
case "$(uname -s)-$(uname -m)" in
  Darwin-arm64)  RID="osx-arm64"   ;;
  Darwin-x86_64) RID="osx-x64"     ;;
  Linux-aarch64) RID="linux-arm64" ;;
  Linux-x86_64)  RID="linux-x64"   ;;
  *)             echo "WARNING: unrecognised platform, skipping runtimes copy."; exit 0 ;;
esac

RUNTIMES_DIR="$REPO_ROOT/src/ZVec.Native/runtimes/$RID/native"
mkdir -p "$RUNTIMES_DIR"

LIB_EXT=""
case "$(uname -s)" in
  Darwin) LIB_EXT="dylib" ;;
  *)      LIB_EXT="so"    ;;
esac

find "$INSTALL_PREFIX/lib" -name "libzvec*.$LIB_EXT*" -exec cp -v {} "$RUNTIMES_DIR/" \;

echo ""
echo "==> Done.  Library installed to: $RUNTIMES_DIR"
