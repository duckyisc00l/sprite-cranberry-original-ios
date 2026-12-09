#!/usr/bin/env python3
"""Score a download's file name: higher = better PC build to convert. None = skip.
Prefers Windows 64-bit zip, then Linux 64-bit, then installers. Never picks source, mac, android, web, arm, signatures."""
import re

def score(name):
    n = name.lower()
    if re.search(r'\.(sig|asc|sha\d*|md5|txt|md|json|yml|yaml|blockmap|pdb|dsym|apk|aab|ipa|dmg|pkg|msix|appx|nupkg|rpm|snap|flatpak)$', n): return None
    if re.search(r'(source|src|\bsrc\b|symbols|debug|server|dedicated|android|ios|iphone|macos|mac_|osx|darwin|web|html5|wasm|webgl|arm64|aarch64|armv7|armhf|arm32|soundtrack|ost|manual|wallpaper|artbook|checksum)', n): return None
    s = 0
    win = re.search(r'(win|windows|\.exe$|\.msi$)', n)
    lin = re.search(r'(linux|\.appimage$|x86_64|amd64)', n)
    if win: s += 60
    elif lin: s += 40
    elif re.search(r'\.(zip|7z|rar|tar\.gz|tgz|tar\.xz)$', n): s += 20  # no platform word: could be anything
    else: return None
    if re.search(r'(64|x64|amd64|x86_64)', n): s += 15
    if re.search(r'(32|x86|i386|ia32)(?!_64)', n) and not re.search(r'(64)', n): s -= 10
    if re.search(r'\.(zip|7z)$', n): s += 15
    elif re.search(r'\.(tar\.gz|tgz|tar\.xz|rar)$', n): s += 10
    elif re.search(r'\.appimage$', n): s += 8
    elif re.search(r'(setup|install)', n): s += 2   # installers: 7z can open NSIS/Inno-less ones, innoextract the rest
    elif n.endswith(('.exe', '.msi')): s += 5
    return s

def best(names):
    ranked = [(score(x), x) for x in names]
    ranked = [r for r in ranked if r[0] is not None]
    return sorted(ranked, key=lambda r: -r[0])

if __name__ == '__main__':
    import sys
    for s, x in best(sys.argv[1:]): print(s, x)
