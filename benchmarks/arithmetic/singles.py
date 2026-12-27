#!/usr/bin/env python3
"""Writes Singles/ from Kernels/: the same kernels in float, so the two never drift apart.

    python3 benchmarks/arithmetic/singles.py

`double` becomes `float`, a literal gains its `f`, `Math` becomes `MathF` where MathF has the member, and each type
gains an F, since a module is named by its type.
"""
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
KERNELS = sorted((HERE / "Kernels").glob("*.cs"))
TYPES = [path.stem for path in KERNELS]
# What MathF has not, and Math answers in float when it is asked in float.
SHARED = ("Clamp",)


def single(text: str) -> str:
    text = re.sub(r"\bdouble\b", "float", text)
    text = re.sub(r"(?<![\w.])(\d+\.\d+)(?![\w.])", r"\1f", text)
    text = re.sub(r"\bMath\.(\w+)", lambda m: m.group(0) if m.group(1) in SHARED else f"MathF.{m.group(1)}", text)
    text = re.sub(rf"\b({'|'.join(TYPES)})\b", r"\1F", text)
    return text.replace("namespace GameArithmetic.Kernels;", "namespace GameArithmetic.Singles;")


def main():
    out = HERE / "Singles"
    out.mkdir(exist_ok=True)
    for path in KERNELS:
        written = "// Written by singles.py from Kernels/" + path.name + ". Change that file, then run it.\n" + single(path.read_text(encoding="utf-8"))
        (out / f"{path.stem}F.cs").write_text(written, encoding="utf-8")


if __name__ == "__main__":
    main()
