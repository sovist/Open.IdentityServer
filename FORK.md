# sovist/Open.IdentityServer — fork notes

For whoever maintains this fork. `FORK-PACKAGE.md` is the readme of the published packages.

## What this fork is for

Upstream ([RockSolidKnowledge/Open.IdentityServer](https://github.com/RockSolidKnowledge/Open.IdentityServer)) lacks a few extension points that applications coming from a customized IdentityServer4 need. This fork adds them and publishes the result under its own package ids. By default everything behaves as upstream does, apart from one bug fix.

| Change | Why upstream's own extension points aren't enough |
|---|---|
| `AuthenticationOptions.CheckSessionCookieName` is virtual | the name can't depend on the request |
| Check session endpoint keeps the cookie name and its HTML together | a bug: with several names in use, a request could get the HTML of another request's name |
| `InteractionResponse.GetInteractionResult` | an interaction can lead only to upstream's own pages or a redirect |
| `IIdentityDistributedCache` | replacing `IDistributedCache` changes the keys of the whole application, not only IdentityServer's |
| `IAuthorizeDefaultScopeProvider` | an authorize request without a scope is refused before custom validation runs |

## Branches

1. **`main` mirrors upstream.** Sync only (GitHub "Sync fork"); never commit to it.
2. **`fork/release` is what gets published**: an upstream commit, then the fork's commits on top, one per change.
3. **Rebase `fork/release` onto each upstream release**, never merge upstream into it. The fork edits upstream's files, so its commits have to stay readable as a list of patches: each one can be checked against the new release, and dropped once upstream has an equivalent. The published packages point at commits that a rebase replaces; their `fork/<version>` tags keep those commits, so **never move or delete a published tag**.

These commits aren't upstream pull requests. Read upstream's `CONTRIBUTING.md` and `AI_POLICY.md` before offering any change there; an issue that describes the need comes first.

## What is published

`Fork.Open.IdentityServer`, `Fork.Open.IdentityServer.Storage`, `Fork.Open.IdentityServer.EntityFramework`, `Fork.Open.IdentityServer.EntityFramework.Storage` and `Fork.Open.IdentityServer.AspNetIdentity`. The `Open.IdentityServer*` ids belong to upstream. Assembly names, namespaces and the strong-name key stay upstream's, so consumers switch packages without touching code.

`fork/Fork.targets` does all of it when the build gets `-p:ForkVersion=<version>`: ids, metadata, readme, and references between the five packages at exactly that version. Without the property the ids and metadata are upstream's. Upstream's icon isn't packed.

**Frameworks**: each package holds a .NET 10 and a .NET 11 build of the same source, and NuGet gives an application the one that matches it. Upstream builds only for .NET 10. The projects list both in `TargetFrameworks`; `src/Directory.Build.targets` sets the versions of the Microsoft, Npgsql and SQLite packages for .NET 11 in its two `net11.0` blocks. Building needs the .NET 11 SDK (`global.json`), and running the tests needs the .NET 10 runtime as well.

When upstream raises a .NET 10 package version, raise its .NET 11 counterpart too. To add or drop a framework, change `TargetFrameworks`, those blocks, `global.json` and the SDKs in `publish-fork.yml`; dropping one breaks its consumers, so say so in the release.

**Version** = `ForkUpstreamVersion` in `fork/Fork.targets`: the upstream release the build is based on. A build on upstream commits that aren't released yet is a prerelease of the next version (`3.1.7-preview.1`); publish `3.1.7` only once `fork/release` sits on upstream's `3.1.7` tag. Publish a preview first when no consumer has run the build yet.

A fork-only fix after `3.1.7` has no version yet: MinVer refuses a fourth component (`3.1.7.1`). Decide it when it's first needed.

## Releasing

Run what the release runs, with a version that will never be published:

```bash
bash fork/pack.sh 3.1.7-local.1
```

Use a new number every time: NuGet keeps the first package it restored under a version and ignores a repacked one.

Then push the tag:

```bash
git tag fork/3.1.7-preview.1 fork/release
git push origin fork/3.1.7-preview.1
```

`publish-fork.yml` checks the version, packs the five packages, runs every test project against them on both frameworks and pushes them to nuget.org. `workflow_dispatch` reruns a release for an existing tag. If only some of the five were pushed, a rerun fails on the first one that exists: release the next version instead.

Authentication is nuget.org **Trusted Publishing**: a policy on the package owner's nuget.org account bound to repository `sovist/Open.IdentityServer` and workflow file `publish-fork.yml`. No secret is stored in the repository.

Upstream's `nuget-publish.yml` stays as it is, but disable it under Actions. It starts from plain version tags, so never push upstream's tags to this fork (`git push --tags` would).

## Taking an upstream release

1. Sync `main` on GitHub, then `git fetch origin` and `git fetch upstream --tags`.
2. Read what changed in the files the fork edits: `git diff <old>..<new> -- $(git diff --name-only --diff-filter=M <old>..fork/release)`, where `<old>` is the upstream commit the fork sits on.
3. `git rebase --onto <new-tag> <old> fork/release`. Drop a commit whose change upstream now has.
4. Set `ForkUpstreamVersion` to the new version, raise the .NET 11 package versions if upstream raised the .NET 10 ones, run `fork/pack.sh`, push with `--force-with-lease`, and release.

Every upstream file the fork changes carries the line `Modified by Oleksandr Semeniuk, 2026. See FORK.md.`, because the Apache license requires a notice in modified files. Add it to each upstream file you change for the first time.

## Exit

Once upstream has all the extension points: switch consumers back to the `Open.IdentityServer*` packages, deprecate the `Fork.` packages on nuget.org with upstream's as the alternative, and stop releasing.
