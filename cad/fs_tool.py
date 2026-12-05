"""FeatureScript 辅助工具。

  python -I cad/fs_tool.py keys [前缀]          列出可用参数键（值、单位），可按前缀过滤
  python -I cad/fs_tool.py sync cad/FS_x.fs      按文件里 // <<PARAMS 行列出的键，重写 P_ 常量（m → mm）
  python -I cad/fs_tool.py upgrade cad/FS_x.fs   用 _template.fs 的"配色 / 辅助函数 / 标准件"替换文件里的同名几节
  python -I cad/fs_tool.py check report.txt [--save-base cad/FS_x.base.txt] [--base cad/FS_x.base.txt]
      检查 Onshape 控制台的检查报告（不给文件名就从终端粘贴，Ctrl+Z 回车结束）。
      --save-base：骨架通过后，把这份报告存成基准。
      --base：细节遍对比基准，零件包络变大、连接器位置或方向变了都算 FAIL。

  python -I cad/fs_tool.py list                  列出 cad/ 里的代码文件（中文说明、特征数、有没有基准）
  python -I cad/fs_tool.py pairs [基准文件...]   跨文件检查同一运动副两端的连接器是否重合（默认读 cad/*.base.txt）

参数来源：design/params.py（facts.md 内联键 + B2_骨架.md 参数表 + 派生量）。
"""
import re
import shutil
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "design"))
import params  # noqa: E402

START, END = "// <<PARAMS", "// PARAMS>>"
TPL = Path(__file__).resolve().parent / "_template.fs"
UP_FROM, UP_TO = "// ---------------------------------------------------------------- 配色", "// ================================================================ 零件函数"
TOL = 1.0      # 包络容差 mm（报告坐标四舍五入到 1 mm）
TOL_MC = 0.6   # 连接器位置容差 mm


def units():
    t = (ROOT / "design" / "B2_骨架.md").read_text(encoding="utf-8").split("<!-- CHECK:START -->")[0]
    return {k: u.strip() for k, _, u in re.findall(r"^\|\s*`(\w+)`\s*\|\s*([-+0-9.eE]+)\s*\|\s*([^|]*)\|", t, re.M)}


def num(x):
    s = f"{x:.3f}".rstrip("0").rstrip(".")
    return "0" if s in ("-0", "") else s


def cmd_keys(prefix=""):
    p, u = params.load(), units()
    for k in sorted(p):
        if k.startswith(prefix):
            print(f"{k:12s} {p[k]:g} {u.get(k, 'm?（facts 或派生量，长度按 m）')}")


def cmd_sync(path):
    f = Path(path)
    lines = f.read_text(encoding="utf-8").splitlines()
    try:
        i0 = next(i for i, l in enumerate(lines) if l.strip().startswith(START))
        i1 = next(i for i, l in enumerate(lines) if l.strip().startswith(END))
    except StopIteration:
        sys.exit(f"{f.name}：找不到 {START} … {END} 标记")
    keys = lines[i0].strip()[len(START):].split()
    j = i0 + 1
    while j < i1 and lines[j].strip().startswith("//+"):
        keys += lines[j].strip()[3:].split()
        j += 1
    p, u = params.load(), units()
    missing = [k for k in keys if k not in p]
    if missing:
        sys.exit("参数表里没有这些键：" + " ".join(missing) + "（先加进 design/B2_骨架.md 参数表）")
    out = []
    for k in dict.fromkeys(keys):
        unit = u.get(k, "m")
        if unit == "m":
            out.append(f"const P_{k} = {num(p[k] * 1000)};   // {k} = {p[k]:g} m")
        else:
            out.append(f"const P_{k} = {p[k]:g};   // {k}，单位 {unit}（未换算）")
    lines[j:i1] = out
    f.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"{f.name}：写入 {len(out)} 个常量")


def cmd_upgrade(path):
    f = Path(path)
    t, src = f.read_text(encoding="utf-8"), TPL.read_text(encoding="utf-8")
    for s, name in ((t, f.name), (src, TPL.name)):
        if UP_FROM not in s or UP_TO not in s:
            sys.exit(f"{name}：找不到「配色」或「零件函数」分节标记")
    a, b = t.index(UP_FROM), t.index(UP_TO)
    sa, sb = src.index(UP_FROM), src.index(UP_TO)
    if t[a:b] == src[sa:sb]:
        print(f"{f.name}：已经是最新模板")
        return
    shutil.copy(f, f.with_suffix(".fs.bak"))
    f.write_text(t[:a] + src[sa:sb] + t[b:], encoding="utf-8")
    print(f"{f.name}：已换成最新模板（旧文件备份为 {f.name}.bak）")


PART_RE = re.compile(r"PART\s+(.+?)\s*\|\s*min\s*\(([^)]*)\)\s*max\s*\(([^)]*)\)")
MC_RE = re.compile(r"^\s*MC\s+(\S+)(?:\s*\|\s*at\s*\(([^)]*)\)\s*z\s*\(([^)]*)\))?")
HEAD_RE = re.compile(r"===\s*(.+?)\s*\|\s*parts\s+(\d+)\s*\|\s*connectors\s+(\d+)\s*===")


def vec(s):
    return [float(t) for t in s.replace(" ", "").split(",")] if s else None


def parse(text):
    heads, parts, mcs, cnt = [], {}, {}, {}
    names, mcnames = [], []
    for line in text.splitlines():
        if h := HEAD_RE.search(line):
            heads.append((h.group(1), int(h.group(2)), int(h.group(3))))
        elif m := PART_RE.search(line):
            nm = m.group(1).strip()
            mn, mx = vec(m.group(2)), vec(m.group(3))
            names.append(nm)
            cnt[nm] = cnt.get(nm, 0) + 1
            if nm in parts:                     # 同名重复零件（滚轮、导轮等）：包络取并集
                mn = [min(a, b) for a, b in zip(parts[nm][0], mn)]
                mx = [max(a, b) for a, b in zip(parts[nm][1], mx)]
            parts[nm] = (mn, mx)
        elif m := MC_RE.match(line):
            mcnames.append(m.group(1))
            mcs[m.group(1)] = (vec(m.group(2)), vec(m.group(3)))
    return heads, parts, mcs, names, mcnames, cnt


def cmd_check(*args):
    a = list(args)
    base = save = None
    if "--base" in a:
        i = a.index("--base"); base = a[i + 1]; del a[i:i + 2]
    if "--save-base" in a:
        i = a.index("--save-base"); save = a[i + 1]; del a[i:i + 2]
    text = Path(a[0]).read_text(encoding="utf-8-sig", errors="replace") if a else sys.stdin.read()
    p = params.load()
    zmax, xmax = p["env_h"] * 1000, p["hold_t"] / 2 * 1000
    heads, parts, mcs, names, mcnames, cnt = parse(text)
    errs = [l.strip() for l in text.splitlines() if "REPORT ERROR" in l]
    for l in errs:
        print("FAIL  报告代码出错（把这一行发给强模型）：" + l)
    if not parts:
        sys.exit("没读到 PART 行：确认复制的是勾了 Print check report 之后的控制台输出")
    fails = len(errs)
    for t, n, c in heads:
        print(f"[特征] {t}：零件 {n}，连接器 {c}")
    for name in dict.fromkeys(names):
        mn, mx = parts[name]
        msg = []
        if name in ("undefined", "") or name.startswith("Part "):
            msg.append("没有名字，多半是布尔运算留下的碎块")
        if mn[2] < -1:
            msg.append(f"低于地板 z {mn[2]:.0f}")
        if mx[2] > zmax + 1:
            msg.append(f"超高 z {mx[2]:.0f} > {zmax:.0f}（env_h）")
        wide = max(abs(mn[0]), abs(mx[0]))
        warn = f"  提示：|x| {wide:.0f} 超出货舱全宽一半 {xmax:.0f}" if wide > xmax else ""
        dup = f" ×{cnt[name]}" if cnt[name] > 1 else ""
        print(("FAIL  " if msg else "OK    ") + f"{name}{dup}  {mn} → {mx}" + ("：" + "；".join(msg) if msg else "") + warn)
        fails += bool(msg)
    ndup = [n for n in cnt if cnt[n] > 1]
    if ndup:
        print("提示：重复件同名、包络按并集比较：" + "，".join(f"{n} ×{cnt[n]}" for n in ndup))
    print(f"\n连接器 {len(mcnames)} 个：" + ("，".join(mcnames) if mcnames else "无"))
    dup = sorted({m for m in mcnames if mcnames.count(m) > 1})
    if dup:
        print("FAIL  连接器重名：" + "，".join(dup)); fails += 1
    n_mc = sum(h[2] for h in heads)
    if len(mcnames) < n_mc:
        print(f"FAIL  报告头说有 {n_mc} 个连接器，只打印出 {len(mcnames)} 个"); fails += 1
    if "unnamed" in mcs:
        print("FAIL  有连接器没起上名字（unnamed）"); fails += 1
    if mcs and all(v[0] is None for v in mcs.values()):
        print("提示：报告里没有连接器坐标（evMateConnector 读取失败），--base 只能比名字")
    bad = [m for m in mcnames if not re.fullmatch(r"MC_J\d{2}[a-z]?_[a-z]+(_[RL])?|MC_X\w+", m)]
    if bad:
        print("提示：连接器名不符合 MC_<Jnn>_<刚体>[_R|_L]：" + "，".join(bad))

    if base:
        print(f"\n[对比基准] {base}")
        _, bparts, bmcs, _, _, bcnt = parse(Path(base).read_text(encoding="utf-8-sig", errors="replace"))
        allmn = [min(b[0][i] for b in bparts.values()) for i in range(3)]
        allmx = [max(b[1][i] for b in bparts.values()) for i in range(3)]
        for name, (bmn, bmx) in bparts.items():
            if name not in parts:
                print(f"FAIL  {name}：基准里有，现在没有"); fails += 1
                continue
            mn, mx = parts[name]
            if cnt.get(name, 0) != bcnt.get(name, 0):
                print(f"提示  {name}：数量 {bcnt.get(name, 0)} → {cnt.get(name, 0)}")
            grow = [f"{'xyz'[i]}{'min' if k == 0 else 'max'} {cur:.0f} vs {ref:.0f}"
                    for i in range(3) for k, cur, ref in ((0, mn[i], bmn[i]), (1, mx[i], bmx[i]))
                    if (k == 0 and cur < ref - TOL) or (k == 1 and cur > ref + TOL)]
            shrink = [f"{'xyz'[i]}{'min' if k == 0 else 'max'} 缩进 {abs(cur - ref):.0f}"
                      for i in range(3) for k, cur, ref in ((0, mn[i], bmn[i]), (1, mx[i], bmx[i]))
                      if abs(cur - ref) > TOL and not ((k == 0 and cur < ref) or (k == 1 and cur > ref))]
            if grow:
                print(f"FAIL  {name}：超出骨架包络（{'；'.join(grow)}）"); fails += 1
            elif shrink:
                print(f"提示  {name}：包络缩小（{'，'.join(shrink)}），确认接触面还在")
            else:
                print(f"OK    {name}：包络未变")
        for name in parts:
            if name not in bparts:
                mn, mx = parts[name]
                inside = all(mn[i] >= allmn[i] - TOL and mx[i] <= allmx[i] + TOL for i in range(3))
                if inside:
                    print(f"提示  {name}：新增零件，在骨架总包络之内")
                else:
                    print(f"FAIL  {name}：新增零件超出骨架总包络"); fails += 1
        for name, (bat, bz) in bmcs.items():
            if name not in mcs:
                print(f"FAIL  连接器 {name}：基准里有，现在没有"); fails += 1
                continue
            at, z = mcs[name]
            if bat and at and (max(abs(at[i] - bat[i]) for i in range(3)) > TOL_MC or max(abs(z[i] - bz[i]) for i in range(3)) > 0.02):
                print(f"FAIL  连接器 {name}：位置或方向变了 {at} z {z}（基准 {bat} z {bz}）"); fails += 1
        for name in mcs:
            if name not in bmcs:
                print(f"提示  连接器 {name}：新增")

    print(f"\n结果：{sum(cnt.values())} 个零件（{len(parts)} 个名字），{fails} 个错误")
    if save:
        if fails:
            print("有错误，没有存基准")
        else:
            Path(save).write_text(text, encoding="utf-8")
            print(f"已存基准：{save}")
    return 1 if fails else 0


CAD = Path(__file__).resolve().parent


def cmd_list():
    """列出 cad/ 里的代码文件：中文说明、特征数、有没有基准。"""
    files = sorted(CAD.rglob("FS_*.fs"))
    if not files:
        print("cad/ 里还没有 FS_*.fs")
    for f in files:
        t = f.read_text(encoding="utf-8")
        m = re.search(r"^// (B2_\w+)：(.*)$", t, re.M)
        title = (m.group(2)[:40] if m else "（文件头没写说明）")
        n = len(re.findall(r"^export const ", t, re.M))
        base = f.with_suffix(".base.txt")
        print(f"{f.name:24s} 特征 {n}  基准 {'有' if base.exists() else '无'}  {title}")


def cmd_pairs(*files):
    """检查不同文件之间同一运动副的两只连接器是否重合、方向一致。默认读 cad/*.base.txt。"""
    paths = [Path(x) for x in files] if files else sorted(CAD.rglob("*.base.txt"))
    groups = {}
    for pth in paths:
        _, _, mcs, _, _, _ = parse(pth.read_text(encoding="utf-8-sig", errors="replace"))
        for name, (at, z) in mcs.items():
            m = re.fullmatch(r"MC_(J\d{2}[a-z]?)_([a-z]+)(?:_([RL]))?", name)
            if m:
                groups.setdefault((m.group(1), m.group(3) or ""), []).append((m.group(2), name, at, z, pth.name))
    fails = 0
    for (j, side), items in sorted(groups.items()):
        label = j + (f"_{side}" if side else "")
        if len(items) < 2:
            print(f"等待  {label}：只有 {items[0][1]}（{items[0][4]}），另一端还没建")
            continue
        ref = items[0]
        bad = []
        for it in items[1:]:
            if ref[2] and it[2] and max(abs(it[2][i] - ref[2][i]) for i in range(3)) > TOL_MC:
                bad.append(f"{it[1]} 位置 {it[2]} ≠ {ref[1]} {ref[2]}")
            if ref[3] and it[3] and min(max(abs(it[3][i] - ref[3][i]) for i in range(3)), max(abs(it[3][i] + ref[3][i]) for i in range(3))) > 0.02:
                bad.append(f"{it[1]} 方向 {it[3]} 与 {ref[1]} {ref[3]} 不平行")
        if bad:
            print(f"FAIL  {label}：" + "；".join(bad)); fails += 1
        else:
            print(f"OK    {label}：" + "、".join(f"{it[1]}（{it[4]}）" for it in items))
    print(f"\n{len(paths)} 个基准文件，{len(groups)} 个接口，{fails} 个对不上")
    return 1 if fails else 0


if __name__ == "__main__":
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    a = sys.argv[1:]
    cmds = {"keys": cmd_keys, "sync": cmd_sync, "upgrade": cmd_upgrade, "check": cmd_check, "list": cmd_list, "pairs": cmd_pairs}
    if not a or a[0] not in cmds:
        print(__doc__)
        sys.exit(2)
    sys.exit(cmds[a[0]](*a[1:]) or 0)
