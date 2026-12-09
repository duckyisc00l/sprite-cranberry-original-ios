#!/usr/bin/env python3
"""HDRP -> URP materials, done properly (replaces the material part of convert.py).

convert.py only understood the old list form of saved material properties ("- _Name:"),
but this project's materials (serializedVersion 8) use the map form ("_Name:"), so in
build 11 no texture was moved to URP's slots and every surface came out flat white.

This writes each URP material fresh from the ORIGINAL HDRP material (branch project-sprite):
base map and colour, normal map, mask map (metal, occlusion, smoothness), emission,
see-through and additive surfaces, alpha clipping, double-sided, and URP's own
keywords, queue, tags and version stamp, so Unity needs no upgrade pass to fix it up.

Usage: fixmats.py <original project root> <URP project root>
"""
import glob
import os
import re
import sys

ORIG, PROJ = sys.argv[1], sys.argv[2]

HDRP = {
    "8aca891109537b24690d33056b09a99c": "lit",              # HDRP/Lit
    "1bd3b71e716a9e64c903132fd72c290d": "unlit",            # HDRP/Unlit
    "613a07343ad96ba4084644a2a4f4c7c0": "particles",        # Shader Graphs/ParticleUnlit
    "b9619ee0cfaa337468001583ec331ab6": "terrain",          # HDRP/TerrainLit
    "72c51c8f75462fb4f86f0bac5ec3929d": "lit",              # ProBuilder/Standard Vertex Color
    "598c66f390155f341b2a330f910e694c": "unlit",            # ProBuilder/UnlitVertexColor
}
URP = {
    "lit": "933532a4fcc9baf4fa0491de14d08ed7",
    "unlit": "650dd9526735d5b46b79224bc6e94025",
    "particles": "0406db5a14f94604a8c57ccfbc9f3b46",
    "terrain": "69c1f799e772cb6438f56c23efccb782",
}
ASSET_VERSION_SCRIPT = "d0353a89b1f911e48b9e16bdc9f2e058"   # URP's material version stamp
EMISSION_MAX = 4.0     # HDRP glow values (up to ~50 nits, no exposure) -> URP HDR colour, capped


def parse(s):
    """map-form saved properties -> textures, floats, colours"""
    tex, flt, col = {}, {}, {}
    sec = None
    lines = s.split("\n")
    for i, l in enumerate(lines):
        if l.startswith("    m_TexEnvs:"):
            sec = "t"
            continue
        if l.startswith("    m_Floats:"):
            sec = "f"
            continue
        if l.startswith("    m_Colors:"):
            sec = "c"
            continue
        if l.startswith("    m_Ints:") or not l.startswith("      "):
            sec = None if not l.startswith("      ") else sec
            if l.startswith("    m_Ints:"):
                sec = None
            continue
        if sec == "t":
            m = re.match(r"      (\w+):$", l)
            if m:
                t = re.search(r"m_Texture: (\{[^}]*\})", lines[i + 1]).group(1)
                sc = re.search(r"m_Scale: (\{[^}]*\})", lines[i + 2])
                of = re.search(r"m_Offset: (\{[^}]*\})", lines[i + 3])
                tex[m.group(1)] = (t, sc.group(1) if sc else "{x: 1, y: 1}", of.group(1) if of else "{x: 0, y: 0}")
        elif sec == "f":
            m = re.match(r"      (\w+): (\S+)$", l)
            if m:
                try:
                    flt[m.group(1)] = float(m.group(2))
                except ValueError:
                    pass
        elif sec == "c":
            m = re.match(r"      (\w+): \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)\}", l)
            if m:
                col[m.group(1)] = [float(x) for x in m.groups()[1:]]
    return tex, flt, col


def has(tex, k):
    return k in tex and not tex[k][0].startswith("{fileID: 0}")


def fmt(v):
    v = float(v)
    return str(int(v)) if v == int(v) and abs(v) < 1e9 else repr(round(v, 6))


def colour(c):
    return "{r: %s, g: %s, b: %s, a: %s}" % tuple(fmt(x) for x in c)


def build(name, kind, tex, flt, col):
    T, F, C = {}, {}, {}
    none = ("{fileID: 0}", "{x: 1, y: 1}", "{x: 0, y: 0}")
    kw = []
    surface = flt.get("_SurfaceType", 0) >= 0.5
    blend_hd = int(flt.get("_BlendMode", 0))          # HDRP: 0 alpha, 1 additive, 4 premultiply
    clip = flt.get("_AlphaCutoffEnable", 0) >= 0.5
    cutoff = flt.get("_AlphaCutoff", flt.get("_Cutoff", 0.5))
    double = flt.get("_DoubleSidedEnable", 0) >= 0.5

    if kind == "particles":
        base = tex.get("Texture2D_23DD87FD") or tex.get("_MainTex") or none
        bc = col.get("_BaseColor", [1, 1, 1, 1])
    elif kind == "unlit":
        base = tex["_UnlitColorMap"] if has(tex, "_UnlitColorMap") else (tex["_MainTex"] if has(tex, "_MainTex") else none)
        bc = col.get("_UnlitColor", col.get("_Color", [1, 1, 1, 1]))
    else:
        base = tex["_BaseColorMap"] if has(tex, "_BaseColorMap") else (tex["_MainTex"] if has(tex, "_MainTex") else none)
        bc = col.get("_BaseColor", col.get("_Color", [1, 1, 1, 1]))
    T["_BaseMap"] = base
    T["_MainTex"] = base
    C["_BaseColor"] = bc
    C["_Color"] = bc

    if kind == "lit":
        st = (base[1], base[2])
        if has(tex, "_NormalMap") and flt.get("_NormalMapSpace", 0) < 0.5:
            T["_BumpMap"] = (tex["_NormalMap"][0],) + st
            F["_BumpScale"] = flt.get("_NormalScale", 1)
            kw.append("_NORMALMAP")
        else:
            T["_BumpMap"] = none
            F["_BumpScale"] = 1
        if has(tex, "_MaskMap"):
            # HDRP mask: R metal, G occlusion, B detail, A smoothness. URP's metallic map reads R and A,
            # its occlusion map reads G: the same texture serves both.
            T["_MetallicGlossMap"] = (tex["_MaskMap"][0],) + st
            T["_OcclusionMap"] = (tex["_MaskMap"][0],) + st
            F["_Smoothness"] = flt.get("_SmoothnessRemapMax", 1)
            F["_OcclusionStrength"] = 1
            kw += ["_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP"]
        else:
            T["_MetallicGlossMap"] = none
            T["_OcclusionMap"] = none
            F["_Smoothness"] = flt.get("_Smoothness", 0.5)
            F["_OcclusionStrength"] = 1
        F["_Glossiness"] = F["_Smoothness"]
        F["_GlossMapScale"] = 1
        F["_Metallic"] = flt.get("_Metallic", 0)
        F["_SmoothnessTextureChannel"] = 0
        F["_WorkflowMode"] = 1
        F["_SpecularHighlights"] = 1
        F["_EnvironmentReflections"] = 1
        F["_ReceiveShadows"] = 1
        F["_Parallax"] = 0.005
        for k in ("_ParallaxMap", "_SpecGlossMap", "_DetailAlbedoMap", "_DetailMask", "_DetailNormalMap"):
            T[k] = none
        F["_DetailAlbedoMapScale"] = 1
        F["_DetailNormalMapScale"] = 1
        F["_ClearCoatMask"] = 0
        F["_ClearCoatSmoothness"] = 0
        C["_SpecColor"] = [0.2, 0.2, 0.2, 1]

    emiss = col.get("_EmissiveColor", [0, 0, 0, 1])
    emap = has(tex, "_EmissiveColorMap")
    if kind in ("lit", "unlit") and (max(emiss[:3]) > 0.001 or emap):
        e = list(emiss[:3])
        if emap and max(e) <= 0.001:
            e = [1, 1, 1]
        m = max(e)
        if m > EMISSION_MAX:
            e = [x * EMISSION_MAX / m for x in e]
        C["_EmissionColor"] = e + [1]
        T["_EmissionMap"] = (tex["_EmissiveColorMap"][0], base[1], base[2]) if emap else none
        if kind == "lit":
            kw.append("_EMISSION")
        emissive = True
    else:
        C["_EmissionColor"] = [0, 0, 0, 1]
        T["_EmissionMap"] = none
        emissive = False

    # surface
    if kind == "particles":
        transparent = True
        urp_blend = 2 if blend_hd == 1 else (1 if blend_hd == 4 else 0)
    else:
        transparent = surface
        urp_blend = {0: 0, 1: 2, 4: 1}.get(blend_hd, 0)
    F["_Surface"] = 1 if transparent else 0
    F["_Blend"] = urp_blend
    F["_BlendOp"] = 0
    if transparent:
        kw.append("_SURFACE_TYPE_TRANSPARENT")
        if urp_blend == 2:        # additive
            F["_SrcBlend"], F["_DstBlend"] = 5, 1
        elif urp_blend == 1:      # premultiplied
            F["_SrcBlend"], F["_DstBlend"] = 1, 10
            kw.append("_ALPHAPREMULTIPLY_ON")
        else:                     # alpha
            F["_SrcBlend"], F["_DstBlend"] = 5, 10
        F["_SrcBlendAlpha"], F["_DstBlendAlpha"] = 1, 10
        F["_ZWrite"] = 0
        queue, rtype = 3000, "Transparent"
    else:
        F["_SrcBlend"], F["_DstBlend"] = 1, 0
        F["_SrcBlendAlpha"], F["_DstBlendAlpha"] = 1, 0
        F["_ZWrite"] = 1
        queue, rtype = (2450, "TransparentCutout") if clip else (2000, "Opaque")
    F["_AlphaClip"] = 1 if clip else 0
    F["_AlphaToMask"] = 0
    F["_Cutoff"] = cutoff
    if clip:
        kw.append("_ALPHATEST_ON")
    F["_Cull"] = 0 if double else 2
    F["_QueueOffset"] = 0
    F["_CastShadows"] = 0 if transparent else 1
    if kind == "particles":
        F["_ColorMode"] = 0
        F["_SoftParticlesEnabled"] = 0
        F["_CameraFadingEnabled"] = 0
        F["_DistortionEnabled"] = 0
        F["_FlipbookBlending"] = 0
        C["_SoftParticleFadeParams"] = [0, 0, 0, 0]
        C["_CameraFadeParams"] = [0, 0, 0, 0]
        C["_BaseColorAddSubDiff"] = [0, 0, 0, 0]

    passes = ["DepthOnly", "SHADOWCASTER"] if transparent else []
    out = []
    out.append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n")
    out.append("--- !u!114 &-1000000000000000001\nMonoBehaviour:\n  m_ObjectHideFlags: 11\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"
               "  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
               f"  m_Script: {{fileID: 11500000, guid: {ASSET_VERSION_SCRIPT}, type: 3}}\n"
               "  m_Name: \n  m_EditorClassIdentifier: \n  version: 5\n")
    out.append("--- !u!21 &2100000\nMaterial:\n  serializedVersion: 8\n  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n"
               f"  m_Name: {name}\n  m_Shader: {{fileID: 4800000, guid: {URP[kind]}, type: 3}}\n")
    out.append("  m_ValidKeywords:" + (" []\n" if not kw else "\n" + "".join(f"  - {k}\n" for k in sorted(set(kw)))))
    out.append("  m_InvalidKeywords: []\n")
    out.append(f"  m_LightmapFlags: {2 if emissive else 4}\n  m_EnableInstancingVariants: 0\n  m_DoubleSidedGI: {1 if double else 0}\n")
    out.append(f"  m_CustomRenderQueue: {queue}\n  stringTagMap:\n    RenderType: {rtype}\n")
    out.append("  disabledShaderPasses:" + (" []\n" if not passes else "\n" + "".join(f"  - {p}\n" for p in passes)))
    out.append("  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs:\n")
    for k in sorted(T):
        t, sc, of = T[k]
        out.append(f"      {k}:\n        m_Texture: {t}\n        m_Scale: {sc}\n        m_Offset: {of}\n")
    out.append("    m_Ints: {}\n    m_Floats:\n")
    for k in sorted(F):
        out.append(f"      {k}: {fmt(F[k])}\n")
    out.append("    m_Colors:\n")
    for k in sorted(C):
        out.append(f"      {k}: {colour(C[k])}\n")
    out.append("  m_BuildTextureStacks: []\n")
    return "".join(out), kw, transparent, clip, emissive


def terrain(name, s):
    """terrain: the shader swap is enough (layers live in the TerrainData)"""
    s = re.sub(r"m_Shader: \{[^}]*\}", "m_Shader: {fileID: 4800000, guid: %s, type: 3}" % URP["terrain"], s, count=1)
    s = re.sub(r"(  m_ValidKeywords:)[^\n]*(\n(  - [^\n]*\n)*)", "  m_ValidKeywords: []\n", s, count=1)
    s = re.sub(r"(  m_InvalidKeywords:)[^\n]*(\n(  - [^\n]*\n)*)", "  m_InvalidKeywords: []\n", s, count=1)
    s = re.sub(r"(  disabledShaderPasses:)[^\n]*(\n(  - [^\n]*\n)*)", "  disabledShaderPasses: []\n", s, count=1)
    s = re.sub(r"m_CustomRenderQueue: -?\d+", "m_CustomRenderQueue: -1", s)
    return s


report = {}
for p in sorted(glob.glob(os.path.join(ORIG, "Assets/**/*.mat"), recursive=True)):
    rel = os.path.relpath(p, ORIG)
    dst = os.path.join(PROJ, rel)
    if not os.path.exists(dst):
        continue
    s = open(p, encoding="utf-8").read()
    m = re.search(r"m_Shader: \{fileID: -?\d+, guid: (\w+)", s)
    kind = HDRP.get(m.group(1)) if m else None
    if not kind:
        continue
    name = re.search(r"m_Name: (.*)", s).group(1)
    if kind == "terrain":
        open(dst, "w", encoding="utf-8").write(terrain(name, s))
        report.setdefault("terrain", []).append(name)
        continue
    tex, flt, col = parse(s)
    text, kw, tr, clip, em = build(name, kind, tex, flt, col)
    open(dst, "w", encoding="utf-8").write(text)
    tag = kind + (" see-through" if tr else "") + (" cut-out" if clip else "") + (" glow" if em else "")
    report.setdefault(tag, []).append(name)

textured = 0
for p in glob.glob(os.path.join(PROJ, "Assets/**/*.mat"), recursive=True):
    s = open(p, encoding="utf-8").read()
    if "_BaseMap:\n        m_Texture: {fileID: 2800000" in s:
        textured += 1
for k in sorted(report):
    print(f"{k}: {len(report[k])}")
print("materials with a base texture now:", textured)
