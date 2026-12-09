#!/bin/bash
# Make xcodebuild compile C/C++/Objective-C through ccache, so a rebuild only compiles files whose CONTENT changed.
# Unity's IL2CPP writes thousands of generated .cpp files on every export (new timestamps, mostly the same
# content), so Xcode recompiles all of them each run; ccache keys on content and hands back the cached objects.
#
# Usage in a Mac job (before xcodebuild):   ci/ccache/setup.sh            (then restore/save ~/.ccache with actions/cache)
# Then add   $XC_CCACHE   (unquoted) to the xcodebuild command line, and run  ci/ccache/setup.sh stats  afterwards.
# Writes to $GITHUB_ENV: CCACHE_* settings and XC_CCACHE (the build settings that point Xcode at the wrappers).
set -u
if [ "${1:-}" = stats ]; then
  "$HOME/ccache-wrap/ccache" --show-stats 2>/dev/null | grep -iE "cacheable|hits|misses|cache size" | sed 's/^/ccache: /'
  exit 0
fi
W="$HOME/ccache-wrap"; mkdir -p "$W"
if ! command -v ccache > /dev/null; then
  # ccache's own macOS release first (seconds); Homebrew as the fallback (minutes)
  ( cd /tmp && gh release download -R ccache/ccache -p '*darwin*.tar.gz' --clobber > /dev/null 2>&1 \
      && tar xzf ccache-*darwin*.tar.gz && cp ccache-*darwin*/ccache "$W/ccache" ) || true
  [ -x "$W/ccache" ] || { brew install ccache > /dev/null 2>&1 && ln -sf "$(command -v ccache)" "$W/ccache"; }
else
  ln -sf "$(command -v ccache)" "$W/ccache"
fi
"$W/ccache" --version | head -1 || { echo "ccache unavailable: building without it"; echo "XC_CCACHE=" >> "$GITHUB_ENV"; exit 0; }
CC_REAL=$(xcrun -f clang); CXX_REAL=$(xcrun -f clang++)
printf '#!/bin/sh\nexec "%s" "%s" "$@"\n' "$W/ccache" "$CC_REAL" > "$W/clang"
printf '#!/bin/sh\nexec "%s" "%s" "$@"\n' "$W/ccache" "$CXX_REAL" > "$W/clang++"
chmod +x "$W/clang" "$W/clang++"
{
  echo "CCACHE_DIR=$HOME/.ccache"
  echo "CCACHE_BASEDIR=${GITHUB_WORKSPACE:-$PWD}"     # project paths relative, so hits survive a different checkout path
  echo "CCACHE_MAXSIZE=${CCACHE_MAXSIZE:-3G}"
  echo "CCACHE_COMPILERCHECK=content"
  # Xcode passes module, PCH and dependency-file options; these make them cacheable without wrong hits for generated code
  echo "CCACHE_SLOPPINESS=modules,pch_defines,time_macros,include_file_mtime,include_file_ctime,clang_index_store,ivfsoverlay,system_headers"
  echo "CCACHE_DEPEND=1"
  # CC/CXX send compiles through ccache; linking stays on the real clang. Explicit modules (Xcode 16+) bypass CC: off.
  echo "XC_CCACHE=CC=$W/clang CXX=$W/clang++ LD=$CC_REAL LDPLUSPLUS=$CXX_REAL CLANG_ENABLE_EXPLICIT_MODULES=NO COMPILER_INDEX_STORE_ENABLE=NO"
} >> "$GITHUB_ENV"
mkdir -p "$HOME/.ccache"; CCACHE_DIR="$HOME/.ccache" "$W/ccache" --zero-stats > /dev/null 2>&1
echo "ccache ready: $W/clang -> $CC_REAL"
