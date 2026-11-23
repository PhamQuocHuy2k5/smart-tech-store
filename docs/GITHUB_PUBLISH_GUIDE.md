# GitHub publishing checklist — SMART TECH STORE

This package is intended for publishing **source code** only, not hosting the full application on GitHub Pages.

## Local preflight (recommended)

1. Unzip the package to a NEW directory separate from your existing project workspace. Do not put it inside another Git repository.
2. Review the prepared `.gitignore`, `README.md`, and source files for credentials, personal information, licensed images, or other content you do not want public.
3. Install Git for Windows and GitHub CLI (`gh`), then `gh auth login` in PowerShell and verify `gh auth status`.
4. Open PowerShell at the root with `PUBLISH_GITHUB_STS.ps1` and run:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\PUBLISH_GITHUB_STS.ps1
```

The script refuses to push an existing repository, refuses Git history or remote (to protect against previously committed secrets), checks likely secrets, creates a fresh `main` commit, and publishes **only if** the authenticated GitHub user matches the owner.

> Basic regex scanning cannot catch every secret, copyright issue, privacy issue, or sensitive information. Review files before making them public. If secrets have ever appeared in Git history, `.gitignore` alone does not remove them.

## After publishing

Expected repository URL: `https://github.com/PhamQuocHuy2k5/smart-tech-store` **only once it really exists**.

For future changes (inside the cloned local project):

```powershell
git status
git add -A
git diff --cached --stat
git commit -m "Describe the verified change"
git push origin main
```

Do not force push. Check the file list before each commit. Use private repositories for sensitive business material.

## Pages and demos

A GitHub Pages site can only host the static React output after you configure build paths and public API URLs. The SQL Server database, .NET API and FastAPI are separate processes that require external hosting. Do not enable Pages as if it were a complete commerce demo; doing so yields a nonfunctional app without its services.
