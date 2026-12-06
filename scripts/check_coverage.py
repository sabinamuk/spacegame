"""Check the team's 99% line-coverage threshold using a Coverlet Cobertura report."""

import argparse
from pathlib import Path
import xml.etree.ElementTree as ET


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path, help="XML file or a single run's results directory")
    args = parser.parse_args()
    path = args.report
    if path.is_dir():
        reports = list(path.rglob("coverage.cobertura.xml"))
        if len(reports) != 1:
            parser.error("Provide one Cobertura XML or a directory containing exactly one report.")
        path = reports[0]

    root = ET.parse(path).getroot()
    covered = int(root.attrib["lines-covered"])
    total = int(root.attrib["lines-valid"])
    if not 0 <= covered <= total or total == 0:
        parser.error("Invalid line counters in the coverage report.")
    print(f"{100 * covered / total:.2f}%")
    return 0 if covered * 100 >= total * 99 else 1


if __name__ == "__main__":
    raise SystemExit(main())
