# SBOM and software composition analysis (SCA)

Trigger: AutoMapper 13.0.1 reported high-severity advisories (NU1903). This document records what GitHub covers for this repository, what it does not cover compared to JFrog Xray, and what is implemented.

## 1. What GitHub supports for this repo (public repository)

| Capability | Status | Notes / source |
|---|---|---|
| Dependency graph + SBOM export (SPDX JSON) | Works today (~38 packages) | Graph built from manifests/lockfiles (NuGet `*.csproj`). Export: Insights > Dependency graph > Export SBOM, or `gh api repos/{owner}/{repo}/dependency-graph/sbom`. [Exporting an SBOM](https://docs.github.com/en/code-security/supply-chain-security/understanding-your-software-supply-chain/exporting-a-software-bill-of-materials-for-your-repository) |
| Dependabot alerts | Disabled now; enabling is a repo setting (free on public repos) | Matches the graph against the GitHub Advisory Database. [About Dependabot alerts](https://docs.github.com/en/code-security/dependabot/dependabot-alerts/about-dependabot-alerts) |
| Dependabot security updates | Opt-in, free | Opens PRs that bump to the patched version. [Docs](https://docs.github.com/en/code-security/dependabot/dependabot-security-updates/about-dependabot-security-updates) |
| Dependabot version updates | Via `.github/dependabot.yml` (added) | Weekly, grouped, nuget + github-actions. [Docs](https://docs.github.com/en/code-security/dependabot/dependabot-version-updates/about-dependabot-version-updates) |
| Dependency review action | Added to the workflow (PRs) | Fails a PR that introduces vulnerable/disallowed dependencies; can also enforce licence allow/deny lists. [actions/dependency-review-action](https://github.com/actions/dependency-review-action) |
| Artifact attestations (`actions/attest-sbom`) | Added (master only) | Signed, verifiable link between an artifact and its SBOM (Sigstore, `gh attestation verify`). Free for public repos. [Docs](https://docs.github.com/en/actions/security-for-github-actions/using-artifact-attestations/using-artifact-attestations-to-establish-provenance-for-builds) |
| CodeQL / secret scanning | Out of scope here | Code/secret scanning, not SCA. |

The GitHub dependency graph SBOM is generated from manifests; it is not a build-time SBOM. The workflow therefore also builds a CycloneDX SBOM from the restored solution (resolves transitive packages, hashes, licences).

## 2. What GitHub does NOT cover compared with JFrog Xray

| Area | GitHub native | JFrog Xray |
|---|---|---|
| Policies and watches | Severity threshold in dependency-review; no central policy objects, no per-project watches | Policies, watches, blocking rules, waivers, ignore rules with expiry |
| Licence compliance depth | Allow/deny list in dependency-review (SPDX ids); no legal workflow | Licence policies, approval flows, per-component licence reports |
| Artifact / binary scanning | Scans declared dependencies only | Recursive scan of binaries, Docker layers, generic files, build-info; finds vendored/embedded libs |
| Private registry integration | None (GitHub Packages is basic) | Native in Artifactory: block download of violating packages, promotion gates, release bundles |
| Data | GitHub Advisory Database (public) | JFrog Security research DB plus public feeds, often earlier/contextual (CVE applicability, "contextual analysis") |
| Runtime / org-wide reporting | Org-level security overview (paid GHAS features for private repos) | Unified dashboards, SBOM management, REST API |
| Cost | Free for this public repo | Commercial |

## 3. Implemented

| Piece | File | Purpose |
|---|---|---|
| Dependabot | `.github/dependabot.yml` | Weekly version updates, grouped PRs (nuget, github-actions) |
| CI workflow | `.github/workflows/sbom.yml` | Build; fail on High/Critical from `dotnet list package --vulnerable --include-transitive`; CycloneDX SBOM uploaded as artifact; dependency-review on PRs; SBOM attestation on `master`. Actions pinned by commit SHA (Dependabot keeps them current). |
| Local scan | `scripts/sbom.sh` | CycloneDX SBOM (tool pinned in `.config/dotnet-tools.json`) scanned with OSV-Scanner. Output in `artifacts/sbom/` (gitignored) |

### Local provider choice
OSV-Scanner (Google, Apache-2.0, `brew install osv-scanner`; already present on this Mac, nothing installed globally by this change). Chosen over Grype/Trivy because it reads CycloneDX directly, uses the OSV database (includes GHSA), and supports `--offline-vulnerabilities` after `osv-scanner --download-offline-databases`. Run: `scripts/sbom.sh` (add `--offline` once DBs are cached). Exit code 1 when findings exist. Verified with a control SBOM containing AutoMapper 13.0.1: three high findings (GHSA-6vhm-j9h7-f9gh, GHSA-gpwp-5797-mjff, GHSA-rvv3-g6hj-g44x).

### One-time repo settings (not changed by code)
Settings > Advanced Security: enable Dependency graph, Dependabot alerts, Dependabot security updates.

## 4. Recommendation
Use the GitHub-native path now: it is free for this public repo and covers alerts, update PRs, PR gating, SBOM and provenance. Keep `scripts/sbom.sh` for offline/local checks. Adopt JFrog Xray only if a private registry or an artifact-promotion policy appears (blocking downloads in Artifactory, binary/container scanning, central licence and waiver governance).
