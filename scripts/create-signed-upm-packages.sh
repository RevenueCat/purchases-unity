#!/usr/bin/env bash
# Packs and signs the UPM packages with Unity's Package Manager CLI, for OpenUPM to serve.
# Unity 6.3+ warns about (and Unity 6.7+ blocks by default) UPM tarballs without a signature.
#
# Requires UPM_ORG_ID, UPM_SERVICE_ACCOUNT_KEY_ID and UPM_SERVICE_ACCOUNT_KEY_SECRET in the
# environment. The service account needs the "Package Manager Package Signer" role.

set -euo pipefail

usage() {
    echo "Usage: $0 -u <upm_cli_binary> -o <output_dir>" >&2
    exit 1
}

UPM_BIN=""
OUTPUT_DIR=""
while getopts "u:o:" opt; do
    case "$opt" in
        u) UPM_BIN="$OPTARG" ;;
        o) OUTPUT_DIR="$OPTARG" ;;
        *) usage ;;
    esac
done
if [ -z "$UPM_BIN" ] || [ -z "$OUTPUT_DIR" ]; then
    usage
fi

for var in UPM_ORG_ID UPM_SERVICE_ACCOUNT_KEY_ID UPM_SERVICE_ACCOUNT_KEY_SECRET; do
    if [ -z "${!var:-}" ]; then
        echo "$var is not set." >&2
        exit 1
    fi
done

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="$(tr -d '[:space:]' < "$REPO_ROOT/.version")"
CORE_PACKAGE_NAME="com.revenuecat.purchases-unity"
UI_PACKAGE_NAME="com.revenuecat.purchases-ui-unity"
ADMOB_PACKAGE_NAME="com.revenuecat.purchases-admob-unity"

mkdir -p "$OUTPUT_DIR"
OUTPUT_DIR="$(cd "$OUTPUT_DIR" && pwd)"
WORK_DIR="$(mktemp -d)"
trap 'rm -rf "$WORK_DIR"' EXIT

# The service account key, as it is and in the encodings an HTTP client could log it in. CI masks
# the plain values in its output, but not the encoded ones.
CREDENTIAL_FORMS="$(
    printf '%s\n' "$UPM_SERVICE_ACCOUNT_KEY_ID" "$UPM_SERVICE_ACCOUNT_KEY_SECRET"
    printf '%s' "$UPM_SERVICE_ACCOUNT_KEY_SECRET" | base64 | tr -d '\n'
    echo
    printf '%s:%s' "$UPM_SERVICE_ACCOUNT_KEY_ID" "$UPM_SERVICE_ACCOUNT_KEY_SECRET" | base64 | tr -d '\n'
)"

redact_credentials() {
    CREDENTIAL_FORMS="$CREDENTIAL_FORMS" awk '
        BEGIN { count = split(ENVIRON["CREDENTIAL_FORMS"], forms, "\n") }
        {
            for (i = 1; i <= count; i++) {
                if (forms[i] != "" && index($0, forms[i])) {
                    print "[line removed: it contained a signing credential]"
                    next
                }
            }
            print
        }'
}

# The signed packages are published, so one that contains the key must never leave this script.
assert_no_credentials() {
    local archive="$1"
    local form matches
    while IFS= read -r form; do
        # Counting reads the whole stream. `grep -q` would stop at the first match and break the
        # pipe, which pipefail reports as a failure, the same as no match.
        matches="$(gzip -dc "$archive" | grep -caF -e "$form" || true)"
        if [ "$matches" != "0" ]; then
            echo "The package from $UPM_BIN contains a signing credential, refusing to keep it." >&2
            exit 1
        fi
    done <<< "$CREDENTIAL_FORMS"
}

# Signing freezes package.json, so the packages are packed from a copy: the repository keeps the
# relative path that local development needs, while the published UI and AdMob packages have to
# depend on a version of the core package.
stage_package() {
    local folder="$1"
    local expected_name="$2"
    local staged="$WORK_DIR/$folder"

    # Only committed files, so local build output never ends up in a signed package.
    git -C "$REPO_ROOT" archive HEAD "$folder" | tar -x -C "$WORK_DIR"

    local name version
    name="$(jq -r '.name' "$staged/package.json")"
    version="$(jq -r '.version' "$staged/package.json")"
    if [ "$name" != "$expected_name" ] || [ "$version" != "$VERSION" ]; then
        echo "$folder/package.json is $name@$version, expected $expected_name@$VERSION." >&2
        exit 1
    fi

    jq --indent 2 --arg core "$CORE_PACKAGE_NAME" --arg version "$VERSION" \
        'if .dependencies[$core]? then .dependencies[$core] = $version else . end' \
        "$staged/package.json" > "$staged/package.json.tmp"
    mv "$staged/package.json.tmp" "$staged/package.json"
}

sign_package() {
    local folder="$1"
    local name="$2"
    local pack_dir="$WORK_DIR/out-$folder"
    local asset="$OUTPUT_DIR/$name.tgz"

    mkdir -p "$pack_dir"
    "$UPM_BIN" pack "$WORK_DIR/$folder" --organization-id "$UPM_ORG_ID" --destination "$pack_dir" 2>&1 \
        | redact_credentials

    local archives=("$pack_dir"/*.tgz)
    if [ "${#archives[@]}" -ne 1 ] || [ ! -f "${archives[0]}" ]; then
        echo "Expected exactly one .tgz for $name in $pack_dir." >&2
        exit 1
    fi
    assert_no_credentials "${archives[0]}"

    # The name has no version so OpenUPM's githubReleaseAssetName stays the same on every release.
    mv "${archives[0]}" "$asset"
    verify_package "$asset" "$name"
    echo "Signed $name@$VERSION: $asset"
}

verify_package() {
    local asset="$1"
    local name="$2"
    local entries
    entries="$(tar -tzf "$asset")"

    for entry in package/package.json package/.attestation.p7m; do
        if ! grep -qx "$entry" <<< "$entries"; then
            echo "$asset has no $entry, so it is not a signed package." >&2
            exit 1
        fi
    done

    local packed_json
    packed_json="$(tar -xOzf "$asset" package/package.json)"
    if [ "$(jq -r '"\(.name)@\(.version)"' <<< "$packed_json")" != "$name@$VERSION" ]; then
        echo "$asset does not contain $name@$VERSION." >&2
        exit 1
    fi
    if jq -e '(.dependencies // {}) | any(.[]; startswith("file:"))' <<< "$packed_json" > /dev/null; then
        echo "$asset depends on a local path, which only resolves inside this repository." >&2
        exit 1
    fi
}

stage_package RevenueCat "$CORE_PACKAGE_NAME"
stage_package RevenueCatUI "$UI_PACKAGE_NAME"
stage_package RevenueCatAdMob "$ADMOB_PACKAGE_NAME"

sign_package RevenueCat "$CORE_PACKAGE_NAME"
sign_package RevenueCatUI "$UI_PACKAGE_NAME"
sign_package RevenueCatAdMob "$ADMOB_PACKAGE_NAME"
