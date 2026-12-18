#!/usr/bin/env python3
"""Kiểm tra khả năng giải được của màn MazeOut (file JSON như Assets/Levels/*.json).

Dùng:
    python Tools/check_level.py Assets/Levels/Level01.json
    python Tools/check_level.py Assets/Levels            # cả thư mục
    python Tools/check_level.py Assets/Levels -v         # in thêm thứ tự gỡ
Mã thoát: 0 nếu mọi màn giải được, 1 nếu có màn lỗi/không giải được.

Cơ sở: tap mũi tên bị chặn chỉ mất mạng, không đổi trạng thái; gỡ 1 mũi tên chỉ làm
trống thêm ô nên không bao giờ làm mũi tên khác khó đi hơn. Vì vậy màn giải được
<=> gỡ tham lam (gỡ bất kỳ mũi tên nào đang đi được, lặp lại) gỡ hết mũi tên.
Nếu kẹt, các mũi tên còn lại là tập deadlock; công cụ chỉ ra ai chặn ai.
Luật va chạm khớp ArrowGame.IsPathClear (kể cả mũi tên cong đâm vào thân chính nó).
"""
import argparse
import glob
import json
import os
import sys

DIRS = {"up": (0, 1), "down": (0, -1), "left": (-1, 0), "right": (1, 0)}


def sign(v):
    return (v > 0) - (v < 0)


def parse_level(text):
    """Trả (width, height, arrows) hoặc ném ValueError. arrow = dict(id, cells, dir)."""
    try:
        raw = json.loads(text)
    except json.JSONDecodeError as e:
        raise ValueError(f"JSON sai cú pháp: {e}")
    if not isinstance(raw, dict):
        raise ValueError("gốc JSON phải là object")
    w, h = raw.get("width", 0), raw.get("height", 0)
    if not (isinstance(w, int) and isinstance(h, int)) or w <= 0 or h <= 0:
        raise ValueError(f"width/height phải là số nguyên > 0 (đang là {w}x{h})")

    arrows = []
    for i, a in enumerate(raw.get("arrows") or []):
        aid = i + 1
        p = a.get("path") if isinstance(a, dict) else None
        if not p:
            raise ValueError(f"arrow {aid}: thiếu path")
        if len(p) % 2 or not all(isinstance(v, int) for v in p):
            raise ValueError(f"arrow {aid}: path phải là các cặp số nguyên x,y")
        pts = [(p[k], p[k + 1]) for k in range(0, len(p), 2)]

        direction = None
        if a.get("dir"):
            direction = DIRS.get(str(a["dir"]).strip().lower())
            if direction is None:
                raise ValueError(f"arrow {aid}: dir không hợp lệ \"{a['dir']}\"")
        if len(pts) == 1:
            if direction is None:
                raise ValueError(f"arrow {aid}: mũi tên 1 ô cần có dir")
        else:
            direction = (sign(pts[-1][0] - pts[-2][0]), sign(pts[-1][1] - pts[-2][1]))

        cells = [pts[0]]
        for k in range(1, len(pts)):
            (ax, ay), (bx, by) = pts[k - 1], pts[k]
            if (ax, ay) == (bx, by):
                raise ValueError(f"arrow {aid}: điểm {k} trùng điểm trước")
            if ax != bx and ay != by:
                raise ValueError(f"arrow {aid}: đoạn {(ax, ay)}->{(bx, by)} đi chéo")
            step = (sign(bx - ax), sign(by - ay))
            c = (ax, ay)
            while c != (bx, by):
                c = (c[0] + step[0], c[1] + step[1])
                cells.append(c)
        arrows.append({"id": aid, "cells": cells, "dir": direction})
    return w, h, arrows


def validate_layout(w, h, arrows):
    """Ô nằm trong bảng, không đè nhau, không tự cắt. Trả danh sách lỗi."""
    errors, owner = [], {}
    for a in arrows:
        for c in a["cells"]:
            if not (0 <= c[0] < w and 0 <= c[1] < h):
                errors.append(f"arrow {a['id']}: ô {c} nằm ngoài bảng {w}x{h}")
            if c in owner:
                o = owner[c]
                errors.append(f"arrow {a['id']} tự cắt tại {c}" if o == a["id"]
                              else f"arrow {a['id']} đè lên arrow {o} tại {c}")
            else:
                owner[c] = a["id"]
    return errors


def blocker(a, occupied, w, h):
    """None nếu mũi tên thoát được; ngược lại id mũi tên chặn đầu tiên (có thể chính nó)."""
    cells, (dx, dy) = a["cells"], a["dir"]
    cx, cy = cells[-1]
    steps = 0
    while True:
        cx, cy, steps = cx + dx, cy + dy, steps + 1
        if not (0 <= cx < w and 0 <= cy < h):
            return None
        other = occupied.get((cx, cy))
        if other is None:
            continue
        if other != a["id"]:
            return other
        if cells.index((cx, cy)) >= steps:  # thân mình chưa kịp rời ô này
            return a["id"]


def solve(w, h, arrows):
    """Trả (đã_gỡ_theo_đợt, kẹt{id: id_chặn}). Mỗi đợt = các mũi tên gỡ được cùng lúc."""
    occupied = {c: a["id"] for a in arrows for c in a["cells"]}
    left = {a["id"]: a for a in arrows}
    waves = []
    while left:
        free = [a for a in left.values() if blocker(a, occupied, w, h) is None]
        if not free:
            return waves, {i: blocker(a, occupied, w, h) for i, a in left.items()}
        waves.append([a["id"] for a in free])
        for a in free:
            for c in a["cells"]:
                del occupied[c]
            del left[a["id"]]
    return waves, {}


def find_cycle(stuck):
    """Một vòng chặn nhau trong tập kẹt (mỗi mũi tên chỉ trỏ tới 1 kẻ chặn)."""
    for start in stuck:
        seen, cur = [], start
        while cur not in seen:
            seen.append(cur)
            cur = stuck[cur]
        return seen[seen.index(cur):] + [cur]
    return []


def check_file(path, verbose=False):
    name = os.path.basename(path)
    try:
        with open(path, encoding="utf-8-sig") as f:
            w, h, arrows = parse_level(f.read())
    except (OSError, ValueError) as e:
        print(f"[LỖI]  {name}: {e}")
        return False

    errors = validate_layout(w, h, arrows)
    if errors:
        print(f"[LỖI]  {name}: dữ liệu sai")
        for e in errors:
            print(f"         - {e}")
        return False
    if not arrows:
        print(f"[LỖI]  {name}: không có mũi tên nào")
        return False

    waves, stuck = solve(w, h, arrows)
    if stuck:
        print(f"[KẸT]  {name}: KHÔNG giải được ({len(stuck)}/{len(arrows)} mũi tên bị kẹt)")
        for i, b in sorted(stuck.items()):
            print(f"         - arrow {i} bị chặn bởi " + ("chính thân nó" if b == i else f"arrow {b}"))
        print("         vòng chặn nhau: " + " -> ".join(map(str, find_cycle(stuck))))
        return False

    print(f"[OK]   {name}: giải được  ({w}x{h}, {len(arrows)} mũi tên, "
          f"{len(waves[0])} đi được ngay, {len(waves)} đợt)")
    if verbose:
        for n, wave in enumerate(waves, 1):
            print(f"         đợt {n}: " + ", ".join(map(str, wave)))
    return True


def main():
    ap = argparse.ArgumentParser(description="Kiểm tra màn MazeOut có giải được không.")
    ap.add_argument("paths", nargs="+", help="file .json hoặc thư mục chứa các màn")
    ap.add_argument("-v", "--verbose", action="store_true", help="in thứ tự gỡ theo đợt")
    args = ap.parse_args()

    files = []
    for p in args.paths:
        files += sorted(glob.glob(os.path.join(p, "*.json"))) if os.path.isdir(p) else [p]
    if not files:
        print("Không tìm thấy file JSON nào")
        return 1
    results = [check_file(f, args.verbose) for f in files]
    return 0 if all(results) else 1


if __name__ == "__main__":
    sys.exit(main())
