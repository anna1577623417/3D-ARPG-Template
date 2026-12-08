"""Compare successful Unity NUnit and VSTest TRX reports with an accepted run."""
import argparse
from collections import Counter
from pathlib import Path
import sys
import xml.etree.ElementTree as ET

TRX = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def counts_match(element, expected):
    for key, value in expected.items():
        require(element.get(key) == str(value), f"expected {key}={value}, got {element.get(key)}")


def unity_cases(path, mode):
    root = ET.parse(path).getroot()
    require(root.tag == "test-run" and root.get("result") == "Passed", "unsuccessful NUnit run")
    platforms = root.findall("test-suite/properties/property[@name='platform']")
    require({p.get("value") for p in platforms} == {mode}, f"expected {mode} platform")
    cases = root.findall(".//test-case")
    require(cases, "empty NUnit run")
    counts_match(root, dict(total=len(cases), testcasecount=len(cases), passed=len(cases),
                            failed=0, skipped=0, inconclusive=0))
    names = Counter()
    for case in cases:
        name = case.get("fullname")
        require(name and case.get("result") == "Passed", f"unsuccessful or unnamed case: {name}")
        names[name] += 1
    return names


def dotnet_cases(path):
    root = ET.parse(path).getroot()
    summary = root.find(TRX + "ResultSummary")
    require(root.tag == TRX + "TestRun" and summary is not None
            and summary.get("outcome") in ("Completed", "Passed"), "unsuccessful TRX run")
    results = root.findall(f"{TRX}Results/{TRX}UnitTestResult")
    counts = summary.find(TRX + "Counters")
    require(results and counts is not None, "empty TRX results or missing counters")
    expected = dict(total=len(results), executed=len(results), passed=len(results), failed=0)
    for key in counts.attrib.keys() - expected.keys():
        expected[key] = 0
    counts_match(counts, expected)
    definitions = {}
    for unit in root.findall(f"{TRX}TestDefinitions/{TRX}UnitTest"):
        method = unit.find(TRX + "TestMethod")
        require(method is not None and method.get("className") and method.get("name"),
                "missing TRX method definition")
        identifier = unit.get("id")
        require(identifier and identifier not in definitions, "missing or duplicate TRX test ID")
        definitions[identifier] = (method.get("className"), method.get("name"))
    names = Counter()
    for result in results:
        name = result.get("testName")
        method = definitions.get(result.get("testId"))
        require(name and method and result.get("outcome") == "Passed", f"invalid TRX result: {name}")
        names[(*method, name)] += 1
    return names


def read_suite(directory, suite):
    if suite == "Dotnet":
        files = list(directory.glob("*.trx"))
        require(len(files) == 1, f"expected one TRX in {directory}, found {len(files)}")
        return dotnet_cases(files[0])
    return unity_cases(directory / f"{suite}.xml", suite)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("baseline", type=Path)
    parser.add_argument("candidate", type=Path)
    args = parser.parse_args()
    failed = False
    for suite in ("EditMode", "PlayMode", "Dotnet"):
        try:
            before = read_suite(args.baseline, suite)
            after = read_suite(args.candidate, suite)
            missing = before - after
            require(not missing, f"missing baseline cases: {list(missing.elements())}")
            print(f"PASS {suite}: {sum(after.values())} cases, {sum((after - before).values())} added")
        except (OSError, ValueError, ET.ParseError) as error:
            print(f"FAIL {suite}: {error}", file=sys.stderr)
            failed = True
    return int(failed)


if __name__ == "__main__":
    sys.exit(main())
