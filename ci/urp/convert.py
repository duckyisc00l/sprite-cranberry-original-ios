"""Move a recovered HDRP Unity project to URP, on the project's YAML, before Unity opens it.

HDRP does not run on iPhone; URP does. This converts what can be converted by data:
- Packages: HDRP out, URP in; render-pipeline packages at the version the editor ships.
- Materials: HDRP Lit / Unlit / TerrainLit and the particle Shader Graph move to the
  matching URP shader (by its fixed GUID), with HDRP property names renamed to URP's
  and URP's material keywords set.
- Shaders: AssetRipper's dummy copies of HDRP's own shaders are deleted; the TextMesh Pro
  dummies get the real TMP shader source (keeping their GUIDs, so materials still find them).
- Volume overrides that URP also has (Bloom, Vignette, Tonemapping, ...) point at URP's class.
- Lights: HDRP keeps physical units (candela, lux, with camera exposure on top); URP uses
  plain multipliers. Each scene's lights are scaled so its typical point/spot light is about
  1.5, and its directional light about 1 (checked and tuned by screenshots).
- Fog and background: HDRP's fog and gradient sky become the scene's RenderSettings fog and
  ambient colours (applied in the editor step, from fog.json).

Usage: python3 convert.py <project> <package dir with hdrp/ urp/ tmp/ unpacked tarballs>
Prints a report (markdown).
"""
import glob
import io
import json
import os
import re
import statistics
import sys
import tarfile

PROJ, PK = sys.argv[1], sys.argv[2]
report = []


def say(*a):
    report.append(" ".join(str(x) for x in a))


def read(p):
    return open(p, encoding="utf-8", errors="surrogateescape").read()


def write(p, s):
    open(p, "w", encoding="utf-8", errors="surrogateescape").write(s)


def guid_of(meta):
    return re.search(r"guid: (\w+)", read(meta)).group(1)


# ------------------------------------------------------------------ packages
# Unity 2021.3 ships its render pipelines (12.1.x) inside the editor; these resolve
# without the registry. The other versions are the ones 2021.3 LTS projects use.
man_p = os.path.join(PROJ, "Packages/manifest.json")
man = json.load(open(man_p))
deps = man["dependencies"]
for k in list(deps):
    if k in ("com.unity.render-pipelines.high-definition", "com.unity.render-pipelines.high-definition-config"):
        del deps[k]
fix = {
    "com.unity.render-pipelines.universal": "12.1.7",
    "com.unity.render-pipelines.core": "12.1.7",
    "com.unity.shadergraph": "12.1.7",
    "com.unity.textmeshpro": "3.0.6",
    "com.unity.ugui": "1.0.0",
    "com.unity.timeline": "1.6.4",
}
for k, v in fix.items():
    deps[k] = v
# The visual effect graph's recovered assets are shells; keep the package (scripts may
# reference it) at the editor's version.
if "com.unity.visualeffectgraph" in deps:
    deps["com.unity.visualeffectgraph"] = "12.1.7"
json.dump(man, open(man_p, "w"), indent=2)
say("## Packages\n- HDRP removed, URP 12.1.7 added; fixed:", ", ".join(f"{k}@{v}" for k, v in fix.items()))

# ------------------------------------------------------------------ shaders
URP = {
    "lit": "933532a4fcc9baf4fa0491de14d08ed7",
    "unlit": "650dd9526735d5b46b79224bc6e94025",
    "particles_unlit": "0406db5a14f94604a8c57ccfbc9f3b46",
    "terrain_lit": "69c1f799e772cb6438f56c23efccb782",
}
shader_name, shader_path = {}, {}
for meta in glob.glob(os.path.join(PROJ, "Assets/**/*.shader.meta"), recursive=True):
    g = guid_of(meta)
    m = re.search(r'Shader "([^"]+)"', read(meta[:-5]))
    shader_name[g] = m.group(1) if m else ""
    shader_path[g] = meta[:-5]

TARGET = {   # dummy shader name -> URP shader
    "HDRP/Lit": "lit", "HDRP/LitTessellation": "lit", "HDRP/LayeredLit": "lit",
    "HDRP/Unlit": "unlit", "HDRP/TerrainLit": "terrain_lit",
    "Shader Graphs/ParticleUnlit": "particles_unlit", "Shader Graphs/SolidColor": "unlit",
    "ProBuilder/Standard Vertex Color": "lit", "ProBuilder/UnlitVertexColor": "unlit",
}
RENAME = {   # HDRP property -> URP property
    "_BaseColorMap": "_BaseMap", "_UnlitColorMap": "_BaseMap", "_MainTex": "_BaseMap",
    "_UnlitColor": "_BaseColor", "_Color": "_BaseColor",
    "_NormalMap": "_BumpMap", "_NormalScale": "_BumpScale",
    "_MaskMap": "_MetallicGlossMap",
    "_EmissiveColorMap": "_EmissionMap",
    "_AlphaCutoff": "_Cutoff",
}


def tex_set(block):
    """names of texture slots in m_TexEnvs that hold a texture"""
    out = set()
    for m in re.finditer(r"- (\w+):\n\s+m_Texture: \{fileID: (-?\d+)(?:, guid: (\w+))?", block):
        if m.group(2) != "0":
            out.add(m.group(1))
    return out


def float_of(s, name, default=None):
    m = re.search(r"- " + re.escape(name) + r": (-?[\d.eE+-]+)\n", s)
    return float(m.group(1)) if m else default


def color_of(s, name):
    m = re.search(r"- " + re.escape(name) + r": \{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)\}", s)
    return [float(x) for x in m.groups()] if m else None


def set_float(s, name, v):
    if re.search(r"- " + re.escape(name) + r": ", s):
        return re.sub(r"(- " + re.escape(name) + r": )(-?[\d.eE+-]+)", lambda m: m.group(1) + repr(float(v)), s, count=1)
    return re.sub(r"(    m_Floats:\n)", lambda m: m.group(1) + f"    - {name}: {float(v)!r}\n", s, count=1)


def set_color(s, name, c):
    val = "{r: %r, g: %r, b: %r, a: %r}" % tuple(float(x) for x in c)
    if re.search(r"- " + re.escape(name) + r": \{", s):
        return re.sub(r"(- " + re.escape(name) + r": )\{[^}]*\}", lambda m: m.group(1) + val, s, count=1)
    return re.sub(r"(    m_Colors:\n)", lambda m: m.group(1) + f"    - {name}: {val}\n", s, count=1)


def rename_props(s):
    for old, new in RENAME.items():
        # do not clobber an existing URP-named slot that already holds something
        if re.search(r"- " + new + r":", s) and old in ("_MainTex", "_Color"):
            continue
        s = re.sub(r"(\n\s+)- " + old + r":", lambda m: m.group(1) + f"- {new}:", s)
    return s


mats = glob.glob(os.path.join(PROJ, "Assets/**/*.mat"), recursive=True)
conv = {}
for p in mats:
    s = read(p)
    m = re.search(r"m_Shader: \{fileID: (-?\d+)(?:, guid: (\w+))?(?:, type: \d+)?\}", s)
    if not m or not m.group(2):
        continue
    name = shader_name.get(m.group(2), "")
    tgt = TARGET.get(name)
    if not tgt:
        continue
    texs_before = tex_set(s)
    emiss = color_of(s, "_EmissiveColorLDR") or color_of(s, "_EmissiveColor")
    smooth_hi = float_of(s, "_SmoothnessRemapMax")
    alpha_clip = float_of(s, "_AlphaCutoffEnable", 0) >= 0.5
    transparent = float_of(s, "_SurfaceType", 0) >= 0.5
    double_sided = float_of(s, "_DoubleSidedEnable", 0) >= 0.5
    s = rename_props(s)
    s = s.replace(m.group(0), "m_Shader: {fileID: 4800000, guid: %s, type: 3}" % URP[tgt], 1)
    texs = tex_set(s)
    kw = []
    if tgt == "lit":
        if "_BumpMap" in texs:
            kw.append("_NORMALMAP")
        if "_MetallicGlossMap" in texs:
            kw.append("_METALLICSPECGLOSSMAP")
            if smooth_hi is not None:
                s = set_float(s, "_Smoothness", smooth_hi)
        if emiss and max(emiss[:3]) > 0.001:
            kw.append("_EMISSION")
            mx = max(emiss[:3])
            s = set_color(s, "_EmissionColor", [x / mx if mx > 1 else x for x in emiss[:3]] + [1])
            s = s.replace("m_LightmapFlags: 4", "m_LightmapFlags: 2")
    if alpha_clip:
        kw.append("_ALPHATEST_ON")
        s = set_float(s, "_AlphaClip", 1)
    if transparent:
        kw.append("_SURFACE_TYPE_TRANSPARENT")
        s = set_float(s, "_Surface", 1)
        s = set_float(s, "_Blend", 0)
        s = set_float(s, "_SrcBlend", 5)
        s = set_float(s, "_DstBlend", 10)
        s = set_float(s, "_ZWrite", 0)
        s = re.sub(r"m_CustomRenderQueue: -?\d+", "m_CustomRenderQueue: 3000", s)
    else:
        s = set_float(s, "_SrcBlend", 1)
        s = set_float(s, "_DstBlend", 0)
        s = set_float(s, "_ZWrite", 1)
        s = re.sub(r"m_CustomRenderQueue: -?\d+", "m_CustomRenderQueue: -1", s)
    s = set_float(s, "_Cull", 0 if double_sided else 2)
    # keywords: 2021 keeps them as one string
    s = re.sub(r"m_ShaderKeywords: [^\n]*", "m_ShaderKeywords: " + " ".join(kw), s, count=1)
    s = re.sub(r"(  m_ValidKeywords:)[^\n]*(\n(  - [^\n]*\n)*)", lambda mm: mm.group(1) + (" []\n" if not kw else "\n" + "".join(f"  - {k}\n" for k in kw)), s, count=1)
    write(p, s)
    conv[name] = conv.get(name, 0) + 1
say("## Materials\n" + "\n".join(f"- {k} -> URP: {v}" for k, v in sorted(conv.items())))

# TextMesh Pro: the real shaders, from the package's essential resources, under the dummies' GUIDs
ess = glob.glob(os.path.join(PK, "tmp/package/Package Resources/TMP Essential Resources.unitypackage"))
tmp_files = {}
if ess:
    with tarfile.open(ess[0], "r:gz") as t:
        names = t.getnames()
        for n in names:
            if n.endswith("/pathname"):
                path = t.extractfile(n).read().decode().strip().splitlines()[0]
                if "/Shaders/" in path and (path.endswith(".shader") or path.endswith(".cginc")):
                    tmp_files[os.path.basename(path)] = t.extractfile(n[: -len("pathname")] + "asset").read()
tmp_dir = os.path.join(PROJ, "Assets/TextMesh Pro/Shaders")
os.makedirs(tmp_dir, exist_ok=True)
for fn, data in tmp_files.items():
    if fn.endswith(".cginc"):
        open(os.path.join(tmp_dir, fn), "wb").write(data)
TMP_BY_NAME = {}
for fn, data in tmp_files.items():
    if fn.endswith(".shader"):
        m = re.search(rb'Shader "([^"]+)"', data)
        if m:
            TMP_BY_NAME[m.group(1).decode()] = (fn, data)
tmp_done = []
for g, name in shader_name.items():
    if name in TMP_BY_NAME:
        fn, data = TMP_BY_NAME[name]
        src = shader_path[g]
        dst = os.path.join(tmp_dir, fn)
        open(dst, "wb").write(data)
        os.replace(src + ".meta", dst + ".meta")
        os.remove(src)
        tmp_done.append(name)
say("## TextMesh Pro shaders restored:", ", ".join(tmp_done) or "none", f"({len(tmp_files)} files from the package)")

# remove AssetRipper's dummies of HDRP's (and other packages') own shaders
removed = 0
for g, name in shader_name.items():
    p = shader_path[g]
    if not os.path.exists(p):
        continue
    if "DummyShaderTextExporter" in read(p):
        os.remove(p)
        os.remove(p + ".meta")
        removed += 1
say(f"- dummy shaders removed: {removed}")

# ------------------------------------------------------------------ volume overrides
def script_map(root):
    out = {}
    for meta in glob.glob(root + "/**/*.cs.meta", recursive=True):
        out[os.path.basename(meta)[:-8]] = guid_of(meta)
    return out


hd = {v: k for k, v in script_map(os.path.join(PK, "hdrp/package/Runtime")).items()}
ur = script_map(os.path.join(PK, "urp/package/Runtime/Overrides"))
moved, fogs, skies, exposures = {}, {}, {}, {}


def vparams(s):
    """VolumeComponent fields: name -> (override, value text)"""
    out = {}
    for m in re.finditer(r"\n  (\w+):\n    m_OverrideState: (\d)\n    m_Value: ([^\n]*(?:\n      [^\n]*)*)", s):
        out[m.group(1)] = (m.group(2) == "1", m.group(3).strip())
    return out


for p in glob.glob(os.path.join(PROJ, "Assets/**/*.asset"), recursive=True):
    s = read(p)
    m = re.search(r"m_Script: \{fileID: 11500000, guid: (\w+), type: 3\}", s)
    if not m or m.group(1) not in hd:
        continue
    cls = hd[m.group(1)]
    g = guid_of(p + ".meta")
    if cls == "Fog":
        fogs[g] = vparams(s)
    elif cls in ("GradientSky",):
        skies[g] = vparams(s)
    elif cls == "Exposure":
        exposures[g] = vparams(s)
    if cls in ur:
        s = s.replace(m.group(0), "m_Script: {fileID: 11500000, guid: %s, type: 3}" % ur[cls], 1)
        if cls == "Bloom":   # HDRP bloom intensity is about a fifth of URP's for the same look
            s = re.sub(r"(\n  intensity:\n    m_OverrideState: \d\n    m_Value: )([\d.]+)", lambda mm: mm.group(1) + repr(min(float(mm.group(2)) * 3.0, 3.0)), s)
        write(p, s)
        moved[cls] = moved.get(cls, 0) + 1
say("## Volume overrides moved to URP\n" + "\n".join(f"- {k}: {v}" for k, v in sorted(moved.items())))

# ------------------------------------------------------------------ lights + fog per scene
def col(txt):
    m = re.search(r"\{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)\}", txt or "")
    return [float(x) for x in m.groups()] if m else None


profiles = {}
for p in glob.glob(os.path.join(PROJ, "Assets/**/*.asset"), recursive=True):
    s = read(p)
    if "\n  components:\n" in s:
        profiles[guid_of(p + ".meta")] = re.findall(r"guid: (\w+), type: 2\}", s.split("\n  components:\n", 1)[1])

scene_fog = {}
for sc in glob.glob(os.path.join(PROJ, "Assets/**/*.unity"), recursive=True):
    s = read(sc)
    docs = re.split(r"(?=\n--- !u!)", s)
    # lights
    pts = [float(re.search(r"m_Intensity: ([\d.eE+-]+)", d).group(1)) for d in docs
           if d.startswith("\n--- !u!108 ") and re.search(r"m_Type: [02]\n", d)]
    k_pt = 1.5 / statistics.median([x for x in pts if x > 0]) if any(x > 0 for x in pts) else 1.0
    n = 0
    for i, d in enumerate(docs):
        if not d.startswith("\n--- !u!108 "):
            continue
        t = int(re.search(r"m_Type: (\d)", d).group(1))
        v = float(re.search(r"m_Intensity: ([\d.eE+-]+)", d).group(1))
        nv = min(v * k_pt, 8.0) if t in (0, 2) else min(max(v / 10000.0, 0.05), 1.5)
        docs[i] = re.sub(r"m_Intensity: [\d.eE+-]+", "m_Intensity: %r" % nv, d, count=1)
        n += 1
    s = "".join(docs)
    write(sc, s)
    # fog / sky from the global volumes' profiles (highest priority last)
    best = []
    for d in docs:
        if d.startswith("\n--- !u!114 ") and "sharedProfile:" in d and "isGlobal: 1" in d:
            pr = re.search(r"sharedProfile: \{fileID: \d+, guid: (\w+)", d)
            prio = float(re.search(r"priority: ([\d.eE+-]+)", d).group(1)) if "priority:" in d else 0
            if pr:
                best.append((prio, pr.group(1)))
    fog, sky = None, None
    for _, pg in sorted(best):
        for cg in profiles.get(pg, []):
            if cg in fogs and fogs[cg].get("enabled", (0, "0"))[1] == "1":
                fog = fogs[cg]
            if cg in skies:
                sky = skies[cg]
    entry = {"light_scale": k_pt}
    if fog:
        mfp = float(fog.get("meanFreePath", (0, "400"))[1])
        entry["fog_density"] = min(1.0 / max(mfp, 0.5), 0.5)
        entry["fog_color"] = col(fog.get("albedo", (0, ""))[1]) or col(fog.get("color", (0, ""))[1])
    if sky:
        entry["sky_top"] = col(sky.get("top", (0, ""))[1])
        entry["sky_middle"] = col(sky.get("middle", (0, ""))[1])
        entry["sky_bottom"] = col(sky.get("bottom", (0, ""))[1])
    scene_fog[os.path.relpath(sc, PROJ)] = entry
    say(f"## {os.path.basename(sc)}\n- lights rescaled: {n} (point/spot x{k_pt:.3f}, directional lux/10000)\n- fog/sky: {json.dumps(entry)}")

os.makedirs(os.path.join(PROJ, "Assets/Editor/CI"), exist_ok=True)
json.dump(scene_fog, open(os.path.join(PROJ, "Assets/Editor/CI/fog.json"), "w"), indent=1)
print("\n".join(report))
