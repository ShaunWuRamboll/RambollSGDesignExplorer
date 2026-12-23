"""Write a copy of a Colibri CSV with a threeD column linking each row to its GLB.

GLB names follow grasshopper/ColibriGlbExport.cs: the in: values in column
order with spaces removed, joined by "_" (e.g. 0_40_20_20_2000_Center.glb).

    python tools/link_glb.py <colibri-folder>/data.csv <glb-folder> [output.csv]

The output defaults to data_with_3d.csv beside the Colibri CSV. Relative img
paths are rewritten if the output is saved elsewhere, so images still resolve.
Rows without a matching GLB keep an empty threeD cell and are reported.
"""
import argparse
import csv
import os
import re
import sys
from urllib.parse import quote, unquote, urlparse

INVALID = re.compile(r'[<>:"/\\|?*\x00-\x1f]')


def glb_name(header, row):
    parts = [v.replace(" ", "") for h, v in zip(header, row) if h.lower().startswith("in:")]
    return INVALID.sub("", "_".join(parts)) + ".glb"


def url_path(path, out_dir):
    return quote(os.path.relpath(path, out_dir).replace(os.sep, "/"), safe="/.-_~")


def rebase(value, in_dir, out_dir):
    """Re-point a relative asset path from the input CSV's folder to the output's."""
    if not value or urlparse(value).scheme or value.startswith("/") or os.path.isabs(value):
        return value
    return url_path(os.path.join(in_dir, unquote(value)), out_dir)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("csv", help="Colibri CSV (left unchanged)")
    ap.add_argument("models", help="folder containing the exported .glb files")
    ap.add_argument("output", nargs="?", help="CSV copy to write (default: data_with_3d.csv beside the input)")
    args = ap.parse_args()

    in_dir = os.path.dirname(os.path.realpath(args.csv))
    output = args.output or os.path.join(in_dir, os.path.splitext(os.path.basename(args.csv))[0] + "_with_3d.csv")
    if os.path.realpath(args.csv) == os.path.realpath(output):
        sys.exit("Output must differ from the input CSV.")

    with open(args.csv, newline="", encoding="utf-8-sig") as f:
        rows = list(csv.reader(f))
    header, body = rows[0], rows[1:]
    if not any(h.lower().startswith("in:") for h in header):
        sys.exit("No in: columns found.")

    col = next((i for i, h in enumerate(header) if h.strip().lower() == "threed"), None)
    if col is None:
        header = header + ["threeD"]
        col = len(header) - 1
    img = next((i for i, h in enumerate(header) if h.strip().lower() == "img"), None)

    # Compare against one listing: per-file checks fail on Windows paths over 260 characters.
    available = {n.lower() for n in os.listdir(args.models) if n.lower().endswith(".glb")}
    models = os.path.realpath(args.models)
    out_dir = os.path.dirname(os.path.realpath(output))
    linked, missing = 0, []
    for row in body:
        row += [""] * (len(header) - len(row))
        if img is not None and out_dir != in_dir:
            row[img] = rebase(row[img], in_dir, out_dir)
        name = glb_name(header, row)
        if name.lower() in available:
            row[col] = url_path(os.path.join(models, name), out_dir)
            linked += 1
        else:
            missing.append(name)

    with open(output, "w", newline="", encoding="utf-8") as f:
        csv.writer(f).writerows([header] + body)

    print(f"Linked {linked} of {len(body)} rows -> {output}")
    if missing:
        print(f"{len(missing)} rows have no GLB, e.g. {missing[0]}")


if __name__ == "__main__":
    main()
