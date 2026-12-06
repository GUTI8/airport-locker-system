# Phase 0 – Setup & tooling

**Status:** ✅ Done (6 Dec 2026)
**Goal:** go from an empty Mac to a .NET 10 solution on GitHub, with CI checking every change.

---

## What I built

- Installed the **.NET 10 SDK** (Arm64, for my M1 Pro Mac) and checked Git
- Set up **Rider** (free non-commercial licence) and connected it to GitHub
- Created the public repo **GUTI8/airport-locker-system**
- Created a solution with **5 projects** in a Clean Architecture layout
- Added `.gitignore`, `README.md` and `CLAUDE.md`
- Made the first commit and pushed it to GitHub
- Added a **GitHub Actions CI** pipeline and merged it through my first **pull request** (#1)
- Added a live **CI badge** to the README

## Solution structure

```
airport-locker-system/
├── .github/workflows/ci.yml     ← CI pipeline
├── src/
│   ├── LockerSystem.Domain           ← business rules (no dependencies)
│   ├── LockerSystem.Application      ← use cases → Domain
│   ├── LockerSystem.Infrastructure   ← database, payments, hardware → Application
│   └── LockerSystem.Api              ← web API → Application + Infrastructure
├── tests/
│   └── LockerSystem.Domain.Tests     ← unit tests → Domain
├── .gitignore
├── CLAUDE.md
├── LockerSystem.slnx
└── README.md
```

**Rule:** inner layers never depend on outer layers. Domain knows nothing about
databases or screens, so the business rules can be tested on their own and the
database could be swapped without touching them.

---

## Concepts I learned

| Concept | In one sentence |
|---|---|
| **SDK vs runtime** | The runtime only *runs* .NET apps; the SDK also *builds* them (compiler + `dotnet` command). |
| **LTS vs STS** | LTS releases get 3 years of support, STS releases 2 years. I use .NET 10 (LTS, supported until Nov 2028). |
| **Git vs GitHub** | Git saves snapshots of my code on my Mac; GitHub keeps an online copy to back up and share. |
| **Repository** | A project folder that Git tracks: files plus their full history. Local repo = my Mac, remote repo (`origin`) = GitHub. |
| **Solution vs project** | A project builds into one output (library, website); a solution groups projects together. |
| **Clean Architecture** | Split the app into layers (Domain, Application, Infrastructure, Api) so each has one job. |
| **.gitignore** | A list of files Git must never save, like build output (`bin/`, `obj/`) and Mac junk (`.DS_Store`). |
| **Staging and commits** | `git add` chooses changes, `git commit` saves them as a snapshot with a message. |
| **Push / pull** | `push` uploads my commits to GitHub; `pull` downloads new commits from GitHub. |
| **Branch** | A separate line of work, so `main` always stays working. |
| **Pull request (PR)** | A request on GitHub to merge a branch into `main`; where code gets reviewed. |
| **CI (Continuous Integration)** | GitHub builds and tests my code on a fresh cloud computer on every push and PR. |
| **YAML** | The format of the CI file; indentation matters (spaces, not tabs). |

---

## Commands I used

### Checking tools
```bash
dotnet --version          # which .NET SDK is installed
dotnet --list-sdks        # all installed SDKs
git --version             # which Git is installed
git config --global --list
```

### Git identity (one time only)
```bash
git config --global user.name "GUTI8"
git config --global user.email "my-github-email"
git config --global init.defaultBranch main
```

### Creating the solution
```bash
mkdir -p ~/Projects/airport-locker-system
cd ~/Projects/airport-locker-system

dotnet new sln -n LockerSystem
dotnet new classlib -n LockerSystem.Domain -o src/LockerSystem.Domain
dotnet new classlib -n LockerSystem.Application -o src/LockerSystem.Application
dotnet new classlib -n LockerSystem.Infrastructure -o src/LockerSystem.Infrastructure
dotnet new webapi -n LockerSystem.Api -o src/LockerSystem.Api --use-controllers
dotnet new xunit -n LockerSystem.Domain.Tests -o tests/LockerSystem.Domain.Tests

dotnet sln add src/*/*.csproj tests/*/*.csproj

dotnet add src/LockerSystem.Application reference src/LockerSystem.Domain
dotnet add src/LockerSystem.Infrastructure reference src/LockerSystem.Application
dotnet add src/LockerSystem.Api reference src/LockerSystem.Application src/LockerSystem.Infrastructure
dotnet add tests/LockerSystem.Domain.Tests reference src/LockerSystem.Domain

dotnet build
dotnet test
```

### .gitignore
```bash
dotnet new gitignore
echo ".DS_Store" >> .gitignore
echo ".idea/" >> .gitignore
```

### First commit and push
```bash
git init
git status
git add .
git status | grep -E "/bin/|/obj/"   # no output = no build files staged
git commit -m "Create solution structure with clean architecture layers"
git remote add origin https://github.com/GUTI8/airport-locker-system.git
git remote -v
# then push from Rider: Git → Push… (Cmd + Shift + K)
```

### Branch → PR → merge workflow
```bash
git switch -c feature/ci-pipeline    # create and move to a new branch
# ...make changes...
git add .
git commit -m "Add GitHub Actions CI workflow and badge"
# push from Rider, open the PR on GitHub, wait for the green check, merge, delete branch
git switch main                      # back to main
git pull                             # download the merge from GitHub
```

---

## The CI pipeline (`.github/workflows/ci.yml`)

Runs on every push to `main` and every pull request into `main`:

1. Get the code (`actions/checkout`)
2. Install .NET 10 (`actions/setup-dotnet`)
3. `dotnet restore` – download packages
4. `dotnet build` – compile in Release mode
5. `dotnet test` – run all tests

Green ✅ = safe to merge. Red ❌ = click **Details** to read the error.

---

## Problems and tips

- **Mac screenshots:** `Cmd + Shift + 4` (area), add `Control` to copy instead of saving.
- **Hidden files:** files starting with a dot (`.gitignore`) are hidden in Finder, but Rider shows them.
- **Don't tick "Initialize with README" on GitHub** when the project already exists locally,
  or the two histories won't match.
- **Pushing:** Rider is already logged in to GitHub, so pushing from Rider avoids needing a
  personal access token in Terminal.
- **GitHub folder display:** a folder with only one subfolder shows as one row
  (`tests/LockerSystem.Domain.Tests`). That's normal.
- **Merging to `main` runs CI again**, so a commit shows an orange dot for a minute before it turns green.

---

## Main concept

> "Setting up a .NET 10 solution using Clean Architecture, with a GitHub Actions CI
> pipeline that builds and tests every pull request before it can be merged."

