#!/usr/bin/env python3
"""Set TestFlight "What to Test" on the latest build of the iOS app.

Uses the same App Store Connect API key as the TestFlight lane:
ASC_KEY_ID, ASC_ISSUER_ID, and ASC_KEY_P8_BASE64. Notes are read from
what-to-test.txt beside this script, or from WHAT_TO_TEST when that is set.
"""

from __future__ import annotations

import base64
import json
import os
import sys
import time
import urllib.error
import urllib.request

import jwt

# Bundle id of the TestFlight app. The latest non-expired build receives the notes.
BUNDLE_ID = "com.deadmanshand.app"
API = "https://api.appstoreconnect.apple.com"
NOTES_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "what-to-test.txt")


def load_pem(raw: str) -> str:
    raw = raw.strip().strip('"')
    if "BEGIN PRIVATE KEY" in raw:
        return raw.replace("\\n", "\n")
    decoded = base64.b64decode(raw.replace("\n", "").replace(" ", ""))
    pem = decoded.decode()
    if "BEGIN PRIVATE KEY" not in pem:
        raise SystemExit("ASC_KEY_P8_BASE64 is not an App Store Connect API key")
    return pem


def token() -> str:
    now = int(time.time())
    pem = load_pem(os.environ["ASC_KEY_P8_BASE64"])
    encoded = jwt.encode(
        {
            "iss": os.environ["ASC_ISSUER_ID"],
            "iat": now,
            "exp": now + 15 * 60,
            "aud": "appstoreconnect-v1",
        },
        pem,
        algorithm="ES256",
        headers={"kid": os.environ["ASC_KEY_ID"], "typ": "JWT"},
    )
    return encoded if isinstance(encoded, str) else encoded.decode()


def api(method: str, path: str, body: dict | None = None, bearer: str | None = None):
    data = None if body is None else json.dumps(body).encode()
    req = urllib.request.Request(
        API + path,
        data=data,
        method=method,
        headers={
            "Authorization": f"Bearer {bearer or token()}",
            "Content-Type": "application/json",
        },
    )
    try:
        with urllib.request.urlopen(req) as resp:
            raw = resp.read().decode()
            return resp.status, json.loads(raw) if raw else {}
    except urllib.error.HTTPError as exc:
        detail = exc.read().decode()
        return exc.code, detail


def notes_text() -> str:
    text = os.environ.get("WHAT_TO_TEST", "").strip()
    if not text:
        with open(NOTES_PATH, encoding="utf-8") as handle:
            text = handle.read().strip()
    if not text:
        raise SystemExit(f"No notes in WHAT_TO_TEST or {NOTES_PATH}")
    if len(text) > 4000:
        raise SystemExit(f"What to Test is {len(text)} characters; the limit is 4000")
    return text


def app_id(bearer: str) -> str:
    status, apps = api(
        "GET",
        f"/v1/apps?filter[bundleId]={BUNDLE_ID}&limit=1",
        bearer=bearer,
    )
    if status != 200 or not apps.get("data"):
        raise SystemExit(f"Could not find {BUNDLE_ID}: HTTP {status} {apps}")
    return apps["data"][0]["id"]


def latest_build(bearer: str) -> dict:
    status, builds = api(
        "GET",
        f"/v1/builds?filter[app]={app_id(bearer)}&sort=-uploadedDate&limit=10"
        "&fields[builds]=version,uploadedDate,processingState,expired",
        bearer=bearer,
    )
    if status != 200 or not builds.get("data"):
        raise SystemExit(f"Could not list builds: HTTP {status} {builds}")
    usable = [
        build
        for build in builds["data"]
        if not build["attributes"].get("expired")
        and build["attributes"].get("processingState") != "INVALID"
    ]
    if not usable:
        raise SystemExit("No usable TestFlight build")
    return usable[0]


def build_beta_detail(build_id: str, bearer: str) -> dict | None:
    status, payload = api("GET", f"/v1/builds/{build_id}/buildBetaDetail", bearer=bearer)
    if status != 200 or not payload.get("data"):
        print(f"Could not read buildBetaDetail: HTTP {status} {payload}")
        return None
    return payload["data"]


def clear_export_compliance_if_needed(build_id: str, detail: dict, bearer: str) -> dict | None:
    """Answer the encryption question when ASC still blocks Internal availability."""
    state = (detail.get("attributes") or {}).get("internalBuildState")
    if state != "MISSING_EXPORT_COMPLIANCE":
        return detail
    print(f"Build {build_id}: clearing MISSING_EXPORT_COMPLIANCE (usesNonExemptEncryption=false)")
    code, result = api(
        "PATCH",
        f"/v1/builds/{build_id}",
        {
            "data": {
                "type": "builds",
                "id": build_id,
                "attributes": {"usesNonExemptEncryption": False},
            }
        },
        bearer,
    )
    if code not in (200, 201):
        raise SystemExit(f"Could not set usesNonExemptEncryption: HTTP {code} {result}")
    # Re-fetch until ASC leaves the compliance gate (or we time out).
    deadline = time.time() + 5 * 60
    while time.time() < deadline:
        time.sleep(15)
        detail = build_beta_detail(build_id, token())
        if not detail:
            continue
        state = (detail.get("attributes") or {}).get("internalBuildState")
        print(f"Build {build_id}: internalBuildState={state}")
        if state != "MISSING_EXPORT_COMPLIANCE":
            return detail
    raise SystemExit(f"Build {build_id} still MISSING_EXPORT_COMPLIANCE after patch")


def assign_build_to_group(build_id: str, group: dict, number, bearer: str) -> None:
    """Attach build ↔ group. Prefer build→groups; fall back to group→builds."""
    name = group["attributes"].get("name") or group["id"]
    group_id = group["id"]
    attempts = (
        (
            "POST",
            f"/v1/builds/{build_id}/relationships/betaGroups",
            {"data": [{"type": "betaGroups", "id": group_id}]},
        ),
        (
            "POST",
            f"/v1/betaGroups/{group_id}/relationships/builds",
            {"data": [{"type": "builds", "id": build_id}]},
        ),
    )
    last = None
    for method, path, body in attempts:
        code, result = api(method, path, body, bearer)
        last = (code, result)
        if code in (200, 201, 204, 409):
            print(f"Internal group '{name}': build {number} assigned via {path} (HTTP {code})")
            return
        print(f"Internal group '{name}': {path} -> HTTP {code}")
    # Internal groups often auto-expose VALID builds; do not fail the job on 404.
    print(
        f"Internal group '{name}': could not link build {number} "
        f"(last HTTP {last[0]}). If internalBuildState is READY_FOR_BETA_TESTING "
        f"or IN_BETA_TESTING, TestFlight should still offer Update."
    )


def distribute_to_internal_groups(build: dict, bearer: str) -> None:
    """Make a VALID build show up for Internal TestFlight testers.

    1) Clear export-compliance gate when ASC still asks.
    2) Link the build into every isInternalGroup beta group (best effort).
    """
    build_id = build["id"]
    number = build["attributes"].get("version")
    detail = build_beta_detail(build_id, bearer)
    if detail:
        attrs = detail.get("attributes") or {}
        print(
            f"Build {number}: internalBuildState={attrs.get('internalBuildState')} "
            f"externalBuildState={attrs.get('externalBuildState')}"
        )
        detail = clear_export_compliance_if_needed(build_id, detail, bearer) or detail
        attrs = detail.get("attributes") or {}
        print(
            f"Build {number}: internalBuildState={attrs.get('internalBuildState')} "
            f"externalBuildState={attrs.get('externalBuildState')}"
        )

    # ASC rejects filter[isInternalGroup] on this collection — list then filter.
    status, groups = api(
        "GET",
        f"/v1/apps/{app_id(bearer)}/betaGroups"
        "?limit=200&fields[betaGroups]=name,isInternalGroup",
        bearer=bearer,
    )
    if status != 200:
        raise SystemExit(f"Could not list beta groups: HTTP {status} {groups}")
    internal = [
        group
        for group in (groups.get("data") or [])
        if group.get("attributes", {}).get("isInternalGroup")
    ]
    if not internal:
        print(
            "No Internal Testing beta groups found — add testers under "
            "TestFlight → Internal Testing in App Store Connect."
        )
        return
    for group in internal:
        assign_build_to_group(build_id, group, number, bearer)


def marketing_version(build_id: str, bearer: str) -> str:
    status, payload = api("GET", f"/v1/builds/{build_id}/preReleaseVersion", bearer=bearer)
    if status != 200:
        return ""
    return payload.get("data", {}).get("attributes", {}).get("version", "")


def upsert_notes(build_id: str, text: str, bearer: str) -> None:
    status, locs = api("GET", f"/v1/builds/{build_id}/betaBuildLocalizations", bearer=bearer)
    if status != 200:
        raise SystemExit(f"Could not read build localizations: HTTP {status} {locs}")
    existing = locs.get("data") or []
    targets = [loc for loc in existing if str(loc["attributes"].get("locale", "")).startswith("en")]
    if not targets and existing:
        targets = existing[:1]
    if targets:
        for loc in targets:
            code, result = api(
                "PATCH",
                f"/v1/betaBuildLocalizations/{loc['id']}",
                {
                    "data": {
                        "type": "betaBuildLocalizations",
                        "id": loc["id"],
                        "attributes": {"whatsNew": text},
                    }
                },
                bearer,
            )
            if code not in (200, 201):
                raise SystemExit(
                    f"Could not update {loc['attributes'].get('locale')} notes: HTTP {code} {result}"
                )
            print(f"Updated {loc['attributes'].get('locale')} What to Test")
        return
    code, result = api(
        "POST",
        "/v1/betaBuildLocalizations",
        {
            "data": {
                "type": "betaBuildLocalizations",
                "attributes": {"locale": "en-US", "whatsNew": text},
                "relationships": {
                    "build": {"data": {"type": "builds", "id": build_id}}
                },
            }
        },
        bearer,
    )
    if code not in (200, 201):
        raise SystemExit(f"Could not create What to Test: HTTP {code} {result}")
    print("Created en-US What to Test")


def wait_for_ready(bearer: str, minimum_build: int, deadline: float) -> tuple[dict, str]:
    # minimum_build 0: wait for the newest upload to reach VALID.
    # minimum_build N: wait until build N or newer is VALID (CI run_number after upload).
    while True:
        bearer = token()
        build = latest_build(bearer)
        attrs = build["attributes"]
        state = attrs.get("processingState")
        number = int(attrs.get("version") or 0)
        print(
            f"Latest build {attrs.get('version')} uploaded {attrs.get('uploadedDate')} "
            f"is {state}"
        )
        ready = state == "VALID" and (
            minimum_build == 0 or number >= minimum_build
        )
        if ready:
            return build, bearer
        if state == "FAILED" and (minimum_build == 0 or number >= minimum_build):
            raise SystemExit(f"Build {number} failed processing")
        if time.time() >= deadline:
            target = (
                "the newest upload"
                if minimum_build == 0
                else f"build {minimum_build} or newer"
            )
            raise SystemExit(f"{target} was not finished processing before the deadline")
        if minimum_build == 0:
            print("Waiting until the newest upload has finished processing.")
        else:
            print(f"Waiting until build {minimum_build} or newer has finished processing.")
        time.sleep(30)


def publish_notes_and_distribute(text: str, minimum_build: int, deadline: float) -> None:
    build, bearer = wait_for_ready(token(), minimum_build, deadline)
    upsert_notes(build["id"], text, bearer)
    distribute_to_internal_groups(build, bearer)
    attrs = build["attributes"]
    version = marketing_version(build["id"], bearer)
    label = f"{version} ({attrs.get('version')})" if version else str(attrs.get("version"))
    print(f"What to Test is posted on {label}")


def main() -> None:
    text = notes_text()
    minimum_build = int(os.environ.get("MIN_BUILD", "0"))
    deadline = time.time() + 20 * 60
    publish_notes_and_distribute(text, minimum_build, deadline)
    # An earlier run can still be writing the previous notes. Post again
    # after it has had time to finish so this text is the one that remains.
    time.sleep(90)
    publish_notes_and_distribute(text, minimum_build, deadline)


if __name__ == "__main__":
    main()
