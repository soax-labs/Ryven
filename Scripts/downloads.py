"""Record daily GitHub release counters. No client events or user identifiers."""
import json
import re
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path


def installers(releases):
    rows = {}
    for release in releases:
        tag = release["tag_name"]
        if release["draft"] or not re.fullmatch(r"v[0-9][A-Za-z0-9._-]*", tag):
            continue
        for asset in release["assets"]:
            if asset["state"] == "uploaded" and asset["name"].lower().endswith(".exe"):
                rows[str(asset["id"])] = {
                    "version": tag, "uploaded": asset["created_at"][:10],
                    "downloads": asset["download_count"],
                }
    return rows


def change(current, prior, day):
    if prior is None:
        return "—"
    total = 0
    for key, row in current.items():
        if key not in prior and row["uploaded"] <= day:
            return "—"
        before = prior.get(key, {}).get("downloads", 0)
        if row["downloads"] < before:
            return "—"
        total += row["downloads"] - before
    return f"+{total:,}"


def report(folder, rows, latest, today):
    path = folder / "history.json"
    history = json.loads(path.read_text(encoding="utf8")) if path.exists() else {}
    history[today.isoformat()] = rows
    groups = {}
    for key, row in rows.items():
        groups.setdefault(row["version"], {})[key] = row
    if latest not in groups:
        raise ValueError("Latest installer missing")
    lines = ["# Ryven · Windows downloads", "",
             f"Snapshot for **{today} UTC** · [Latest release](https://github.com/soax-labs/Ryven/releases/latest) · [Daily data](history.json)", "",
             "| Release | Downloads | Last 7 days | Last 30 days |", "| :-- | --: | --: | --: |"]
    ordered = sorted(groups, key=lambda tag: max(a["uploaded"] for a in groups[tag].values()), reverse=True)
    for tag in [None, latest] + [t for t in ordered if t != latest]:
        assets = groups[tag] if tag else rows
        label = f"[{tag}](https://github.com/soax-labs/Ryven/releases/tag/{tag})" if tag else "**All releases**"
        if tag == latest:
            label += " · Latest"
        count = sum(a["downloads"] for a in assets.values())
        days = [(today - timedelta(days=n)).isoformat() for n in (7, 30)]
        changes = " | ".join(change(assets, history.get(day), day) for day in days)
        lines.append(f"| {label} | {count:,} | {changes} |")
    lines += ["", "Counts cover public GitHub .exe assets, including repeat downloads and updates. "
              "They do not measure unique users or completed installs. Removed assets drop out of the current totals.",
              "", "A dash means the comparison snapshot is missing or a counter reset. "
              "Changes use the same asset IDs on both dates, plus newly uploaded installers.", ""]
    path.write_text(json.dumps(history, sort_keys=True, indent=2) + "\n", encoding="utf8")
    (folder / "README.md").write_text("\n".join(lines), encoding="utf8")


if __name__ == "__main__":
    pages = json.load(sys.stdin)
    rows = installers(r for page in pages for r in page)
    report(Path(sys.argv[1]), rows, sys.argv[2], datetime.now(timezone.utc).date())
