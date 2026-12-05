"""Offline validation: python3 audit_book.py VAULT ORIGINAL_ZIP [BOOK_ZIP].
Requires PyYAML for parsing Obsidian Properties. No network or editor is used.
"""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from pathlib import Path
import re
import stat
from urllib.parse import unquote, urlsplit
from zipfile import ZipFile

import yaml

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("vault", type=Path)
parser.add_argument("original_zip", type=Path)
parser.add_argument("book_zip", type=Path, nargs="?")
parser.add_argument("--additional-original", type=Path, action="append", default=[])
args = parser.parse_args()
vault = args.vault.resolve()
meta = vault / "99_编排元数据"
report = meta / "ValidationReport.json"
manifest = json.loads((meta / "SourceManifest.json").read_text())
errors = []
warnings = []
counts = Counter()


def check(condition, message):
    if not condition:
        errors.append(message)


def sha(content):
    return hashlib.sha256(content).hexdigest()


def csv_rows(name):
    with (meta / name).open(encoding="utf-8", newline="") as file:
        return list(csv.DictReader(file))


def validate_members(archive):
    seen = set()
    for info in archive.infolist():
        raw_name = info.filename
        name = raw_name.rstrip("/")
        parts = name.split("/")
        safe = bool(name) and all(part not in {"", ".", ".."} and ":" not in part for part in parts)
        check(safe and chr(92) not in raw_name and stat.S_IFMT(info.external_attr >> 16) != stat.S_IFLNK
              and not info.flag_bits & 1 and name.casefold() not in seen, f"Unsafe or duplicate ZIP path: {raw_name}")
        seen.add(name.casefold())
    check(archive.testzip() is None, "ZIP CRC check failed")


def grouped_headings(text):
    sections = defaultdict(list)
    fragments = re.split(r"(?m)^(#{1,6} .+)$", text)
    for title, section in zip(fragments[1::2], fragments[2::2]):
        sections[title].append(section)
    return sections


orig = {row["id"]: row for row in manifest["original_files"]}
check(len(orig) == len(manifest["original_files"]), "Duplicate source ID")
batches = [{"archive_sha256": manifest["archive_sha256"], "archive_bytes": manifest["archive_bytes"], "path_prefix": "", "source_ids": [r["id"] for r in orig.values() if not r.get("batch")]}] + manifest.get("additional_batches", [])
zip_paths = [args.original_zip] + args.additional_original
check(len(zip_paths) == len(batches), "Provide every original batch ZIP in manifest order")
all_files = set()
covered = []
for batch, zip_path in zip(batches, zip_paths):
    check(sha(zip_path.read_bytes()) == batch["archive_sha256"], "Original ZIP digest mismatch")
    check(zip_path.stat().st_size == batch["archive_bytes"], "Original ZIP byte count mismatch")
    rows = [orig[i] for i in batch["source_ids"]]
    covered.extend(batch["source_ids"])
    with ZipFile(zip_path) as source:
        validate_members(source)
        files = {batch["path_prefix"] + p.split("/", 1)[-1]: p for p in source.namelist() if not p.endswith("/")}
        check(set(files) == {r["path"] for r in rows}, "Raw manifest coverage differs from batch ZIP")
        check(len(files) == len([p for p in source.namelist() if not p.endswith("/")]), "Ambiguous raw file paths")
        check(not all_files.intersection(files), "Duplicate path across batches")
        all_files.update(files)
        for row in rows:
            path = row["path"]
            raw = vault / "90_原始档案" / path
            if path not in files or not raw.is_file():
                errors.append(f"Missing original: {path}")
                continue
            blob = raw.read_bytes()
            check(blob == source.read(files[path]), f"Edited original: {path}")
            check(sha(blob) == row["sha256"] and len(blob) == row["bytes"], f"Digest mismatch: {path}")
            counts["original_files"] += 1
check(Counter(covered) == Counter(orig.keys()), "Batch source ID coverage mismatch")
raw_tree = {p.relative_to(vault / "90_原始档案").as_posix() for p in (vault / "90_原始档案").rglob("*") if p.is_file()}
check(raw_tree == all_files, "Vault archive has extra or missing files")

original_attachment_list = next((vault / "90_原始档案").glob("07_*.md"))
checks = re.findall(r"\| `([^`]+)` \| (\d+) \| `([a-f0-9]{64})` \|", original_attachment_list.read_text())
for path, length, digest in checks:
    blob = (vault / "90_原始档案" / path).read_bytes()
    check(sha(blob) == digest and len(blob) == int(length), f"Historic attachment check failed: {path}")
    counts["historic_attachments_verified"] += 1
check(counts["historic_attachments_verified"] == 27, "Unexpected historical attachment verification count")

locations = csv_rows("ClassificationMap.csv")
check(Counter(row["source_id"] for row in locations) == Counter(orig.keys()), "Classification coverage mismatch")
for row in locations:
    known = orig[row["source_id"]]
    check((vault / row["primary_path"]).is_file(), f"Missing classification target: {row['primary_path']}")
    check(row["source_path"] == "90_原始档案/" + known["path"] and row["sha256"] == known["sha256"],
          f"Classification mismatch: {row['source_id']}")
counts["classified_sources"] = len(locations)

markdown = list(vault.rglob("*.md"))
stems = Counter(p.stem for p in markdown)
note_ids = {}
chapter_markers = {}
text_hashes = set()
math_spans = set()
chapter_by_number = {}
wikilink = re.compile(r"\[\[([^\]|#]+)(?:[|#][^\]]*)?\]\]")
link = re.compile(r"!?\[[^\]\n]+\]\(<?([^)>\s]+)(?:>|(?=\)))\)")
for path in markdown:
    raw_path = path.relative_to(vault).parts[0] == "90_原始档案"
    text = path.read_text()
    if not raw_path and text.startswith("---\n"):
        _, properties, body = text.split("---\n", 2)
        props = yaml.safe_load(properties)
        page_id = props["uid"]
        check(page_id not in note_ids, f"Duplicate UID: {page_id}")
        note_ids[page_id] = (path, props)
        check(props["status"] == "Proposed" and props["body_mode"] == "edited"
              and props["editorial_status"] == "needs_review" and props["not_verified_in_unity"],
              f"Wrong editorial status: {path}")
        check(len(body.split("## 来源与导航", 1)[0].strip()) >= 600, f"Missing chapter prose: {path}")
        check("![[" not in body and "body_mode: scaffold" not in body, f"Scaffold found: {path}")
        check((vault / props["evidence_map"]).is_file(), f"Missing evidence map: {page_id}")
        check(all((vault/p).is_file() for p in props["source_paths"]), f"Dangling source property: {page_id}")
        digest = sha(body.split("## 来源与导航", 1)[0].encode())
        check(digest not in text_hashes, f"Duplicate edited body: {path}")
        text_hashes.add(digest)
        counts[props["kind"]] += 1
        if props["kind"] == "chapter":
            chapter_by_number[int(props["chapter_no"])] = (path, props)
        chapter_markers[page_id] = set(re.findall(r"〔(E\d\d)〕", body))
        math_spans.update(re.findall(r"\$\$([\s\S]+?)\$\$", body))
        text = body
    fences = list(re.finditer(r"(?m)^"+chr(96)*3+r"(.*)$", text))
    if not raw_path:
        check(len(fences) % 2 == 0 and all(m.group(1).strip() for m in fences[::2]), f"Bad fenced block: {path}")
        body_no_code = re.sub(r"(?ms)^"+chr(96)*3+r"[^\n]*\n.*?^"+chr(96)*3, "", text)
        headings = re.findall(r"(?m)^(#{1,6}) .+", body_no_code)
        check(headings.count("#") == 1, f"Expected one H1: {path}")
        check(all(len(second) <= len(first)+1 for first, second in zip(headings, headings[1:])),
              f"Skipped heading level: {path}")
    for value in wikilink.findall(text):
        check(stems[value] == 1, f"Ambiguous or missing wiki target: {path.name}: {value}")
        counts["wiki_links"] += 1
    for value in link.findall(text):
        url = urlsplit(value)
        if url.scheme or url.netloc or not url.path:
            continue
        target = (path.parent / unquote(url.path)).resolve()
        valid = target.is_relative_to(vault) and (target.is_file() or target == report)
        if raw_path and not valid:
            warnings.append(f"Historical broken link preserved: {path.name}: {value}")
        else:
            check(valid, f"Broken relative link: {path.name}: {value}")
        counts["relative_links"] += 1

check(sorted(chapter_by_number) == list(range(1,9)), "Reading spine incomplete")
for i,(p,props) in chapter_by_number.items():
    for field,j in (("previous",i-1),("next",i+1)):
        if j in chapter_by_number:
            found = wikilink.search(props[field] or "")
            check(found and found.group(1) == chapter_by_number[j][0].stem, f"Bad {field}: {p.name}")
        else:
            check(props.get(field) is None, f"Bad final navigation: {p.name}")

per_chapter = defaultdict(set)
evidence_rows = csv_rows("EvidenceMap.csv")
source_sections = {}
for row in evidence_rows:
    src = orig[row["source_id"]]
    check(row["source_path"] == "90_原始档案/" + src["path"] and row["source_sha256"] == src["sha256"],
          f"Evidence hash/path mismatch: {row}")
    if src["id"] not in source_sections:
        source_sections[src["id"]] = grouped_headings((vault / row["source_path"]).read_text())
    check(any(row["excerpt"] in content for content in source_sections[src["id"]].get(row["original_heading"], [])),
          f"Evidence excerpt not found: {row}")
    per_chapter[row["chapter_uid"]].add(row["claim"])
check(dict(per_chapter) == chapter_markers, "Chapter evidence markers mismatch")
counts["claim_groups"] = sum(map(len, per_chapter.values()))
counts["evidence_rows"] = len(evidence_rows)
counts["display_formula_blocks"] = len(math_spans)
raw_images = {Path(row["path"]).stem: row for row in orig.values() if row["kind"] == "image"}
for alias in (vault / "80_附件" / "浏览副本").glob("*.webp"):
    alias_bytes = alias.read_bytes()
    check(alias.stem in raw_images and sha(alias_bytes) == raw_images[alias.stem]["sha256"]
          and alias_bytes[:4] == b"RIFF" and alias_bytes[8:12] == b"WEBP", f"Invalid image alias: {alias}")
    counts["webp_reading_aliases"] += 1
check(counts["webp_reading_aliases"] == 7, "WebP reading alias count mismatch")
counts["images"] = sum(r["kind"] == "image" for r in orig.values())
check(counts["images"] == 13, "Image count mismatch")

if args.book_zip:
    with ZipFile(args.book_zip) as package:
        validate_members(package)
        files = {p.relative_to(vault).as_posix(): p for p in vault.rglob("*") if p.is_file()}
        expect = {vault.name + "/" + p for p in files}
        check(set(package.namelist()) == expect, "Final ZIP member list differs from vault")
        for path,file in files.items():
            check(package.read(vault.name + "/" + path) == file.read_bytes(), f"ZIP byte mismatch: {path}")
    print(json.dumps({"zip_sha256":sha(args.book_zip.read_bytes()),"zip_bytes":args.book_zip.stat().st_size,
                      "zip_files":len(files),"result":"FAIL" if errors else "PASS","errors":errors},ensure_ascii=False,indent=2))
else:
    report.write_text(json.dumps({"static_result":"FAIL" if errors else "PASS","counts":dict(counts),
                     "errors":errors,"warnings":warnings,
                     "editorial_audit":"See EditorialAudit.md",
                     "obsidian_rendered_ui":"NOT RUN","unity_compilation_and_runtime":"NOT RUN",
                     "external_links":"Preserved from historical sources; no network checks"},ensure_ascii=False,indent=2)+"\n")
    print(report.read_text())
raise SystemExit(bool(errors))
