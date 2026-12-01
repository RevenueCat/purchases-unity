Automatic Releasing using CircleCI
=========
For an almost fully automated release process, use the trigger pipeline feature in CircleCI passing name `action` and value `bump`

![Screenshot!](https://user-images.githubusercontent.com/664544/191806930-07737e3d-8c44-4bfd-8cef-b471b72643a4.png "CircleCI screenshot")

You can achieve the same using CircleCI API:

```
curl --location --request POST 'https://circleci.com/api/v2/project/github/RevenueCat/purchases-unity/pipeline' \
            --header 'Content-Type: application/json' \
            -u "your_circleci_personal_token:" \
            -d '{
              "branch": "main",
              "parameters": {
                "action": "bump"
              }
            }'
```

To release a specific version, also pass the `next_version` parameter, for example `"next_version": "10.0.0"`. This is needed for major versions, which the automatic bump skips.

More info on triggering pipelines in [CircleCI docs](https://circleci.com/docs/triggers-overview).

Automatic Releasing using your machine
=========
1. Create a `fastlane/.env` file with your GitHub API token (see `fastlane/.env.SAMPLE`). This will be used to create the PR, so you should use your own token so the PR gets assigned to you.
2. Run `bundle exec fastlane bump`
 1. Confirm base branch is correct
 2. Input new version number
 3. Update CHANGELOG.latest.md to include the latest changes. Call out API changes (if any). You can use the existing CHANGELOG.md as a base for formatting. To compile the changelog, you can compare the changes between the base branch for the release (usually main) against the latest release, by checking https://github.com/revenuecat/purchases-unity/compare/<latest_release>...<base_branch>. For example, https://github.com/revenuecat/purchases-unity/compare/5.1.1...main.
 4. A new branch and PR will automatically be created
3. Wait until PR is approved (don't merge yet) and pull branch from origin (to make sure you've got all the changes locally)
4. When the PR is approved, the `wait-for-pr-approval` job in CircleCI is approved automatically, and CircleCI tags the version once the release branch tests pass. If that does not happen, approve the job in CircleCI by hand, or tag the last commit in the release branch and push the tag.
5. The rest will be performed automatically by CircleCI. If the automation fails, you can revert to manually calling `bundle exec fastlane deploy`.
6. The release PR is merged automatically once the release is published. Merge the bump to the next snapshot version PR right after.

Signed UPM packages
=========
Unity 6.3 and later check UPM packages for a signature, so the release also signs the UPM packages. The `sign-upm-packages` job runs `scripts/create-signed-upm-packages.sh`, which packs `RevenueCat`, `RevenueCatUI` and `RevenueCatAdMob` with Unity's Package Manager CLI and signs them for RevenueCat's Unity organization. The credentials are in the `unity-package-signing` CircleCI context: `UPM_ORG_ID`, plus the `UPM_SERVICE_ACCOUNT_KEY_ID` and `UPM_SERVICE_ACCOUNT_KEY_SECRET` of a Unity service account with the "Package Manager Package Signer" role.

The job runs on release branches, where the signed packages are stored as job artifacts, and again on the release tag, where `com.revenuecat.purchases-unity.tgz`, `com.revenuecat.purchases-ui-unity.tgz` and `com.revenuecat.purchases-admob-unity.tgz` are attached to the GitHub release. OpenUPM publishes those assets as they are, so they must not be renamed or repacked.

The UPM CLI version and its checksum are pinned in `scripts/install-upm-cli.sh`. Renovate opens a PR when Unity releases a new version, but it only updates the version, so the `check-upm-cli-install` job fails on that PR until `UPM_CLI_SHA256` is set to the checksum Unity publishes at `https://cdn.packages.unity.com/upm-cli/releases/<version>/upm-linux-x64.zip.sha256`.

Hotfix Releases
=========
To release a fix merged into `main` without releasing the rest of `main`, for example 3.9.1 when the latest is 4.0.0, or 4.0.1 while `main` is not ready to release:

1. Comment `@RCGitBot hotfix 3` on the merged fix PR. The bot cherry-picks the fix onto the latest 3.x tag, bumps the version, opens a `release/3.9.1` PR into a new `hotfix/3.9.0` branch and comments the release PR link on the fix PR.
1. Approve the release PR, but **don't merge it**. Once tests pass, CircleCI tags 3.9.1, deploys it and merges the PR into `hotfix/3.9.0`. If that does not happen, approve the `wait-for-pr-approval` job in CircleCI by hand, or tag the last commit of `release/3.9.1` with `3.9.1` and push the tag.
1. Delete the `hotfix/3.9.0` branch and add the release to CHANGELOG.md and VERSIONS.md on `main`.

If the cherry-pick conflicts, the bot comments a local command instead: run it from `main`, resolve the conflicts, run `git cherry-pick --continue`, then run it again to open the PR.

To patch an older minor (3.8.x while 3.9.0 exists), run `bundle exec fastlane hotfix pr:<number> version:3.8.2` locally (releases 3.8.3). Both local commands need `fastlane/.env`, like `bump`.
