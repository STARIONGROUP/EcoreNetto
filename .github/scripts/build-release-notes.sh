#!/usr/bin/env bash
#
# Writes the notes of a release to the standard output, taken from the section of that release in
# CHANGELOG.md. Fails when the section, or the part of a released package, is missing or empty.
#
# Usage: build-release-notes.sh <release version> <packages file> [<changelog file>]
#
# The packages file has a line for each released package, with the path of its csproj, its id and its
# version, separated by tabs. In CHANGELOG.md a release looks like this, with all text under the
# heading of a package:
#
#   ## [1.2.3] - 2026-01-31
#
#   ### ECoreNetto [1.2.3]
#
#   - [Fix] a description; fixes #1

set -euo pipefail

release="$1"
packages="$2"
changelog="${3:-CHANGELOG.md}"
fail=0

# The lines between the heading of a release and the next heading of a release, or the links at the end
section() {
  awk -v heading="## [$1]" '
    { sub(/\r$/, "") }
    /^## / || /^\[[^]]+\]: / { inside = (index($0, heading) == 1); next }
    inside { print }
  ' "$changelog"
}

# The lines below the heading of a package, without the empty ones
package_notes() {
  awk -v heading="### $1" '
    /^### / { inside = ($0 == heading); next }
    inside && NF { print }
  '
}

release_section="$(section "$release")"

if [[ -z "$release_section" ]]; then
  echo "::error file=${changelog}::${changelog} has no section \"## [${release}]\". Give the changes under \"## [Unreleased]\" the version and date of the release." >&2
  exit 1
fi

echo "The following items have been fixed in this release:"
echo ""

while IFS=$'\t' read -r csproj id version; do
  notes="$(package_notes "${id} [${version}]" <<< "$release_section")"

  if [[ -z "$notes" ]]; then
    echo "::error file=${changelog}::Release ${release} has no notes under \"### ${id} [${version}]\", but ${id} ${version} is released." >&2
    fail=1
    continue
  fi

  echo "**${id} [${version}]**"
  sed 's/^/  /' <<< "$notes"
  echo ""
done < "$packages"

# Notes that would be left out of the release: text above the first heading of a package
if [[ -n "$(awk '/^### / { exit } NF { print }' <<< "$release_section")" ]]; then
  echo "::error file=${changelog}::Release ${release} has text above the heading of its first package. Put it under the heading of a package." >&2
  fail=1
fi

# Notes that would be left out of the release: a package that is not released, or a wrong version
while IFS= read -r heading; do
  if ! awk -F'\t' '{ print $2 " [" $3 "]" }' "$packages" | grep -qxF -- "$heading"; then
    echo "::error file=${changelog}::Release ${release} has notes under \"### ${heading}\", but that version is not released." >&2
    fail=1
  fi
done < <(sed -n 's/^### //p' <<< "$release_section")

if [[ -n "$(section Unreleased | sed '/^[[:space:]]*$/d')" ]]; then
  echo "::warning file=${changelog}::${changelog} still has changes under \"## [Unreleased]\". They are not in the notes of release ${release}." >&2
fi

exit "$fail"
