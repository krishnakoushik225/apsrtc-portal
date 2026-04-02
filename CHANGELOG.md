# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html) for **release tags** where practical. The HTTP API is not yet versioned in the URL; breaking API changes should be called out explicitly under **Changed** or **Removed** and coordinated with the React client.

## [Unreleased]

### Added

- GitHub Actions **CI** workflow (`.NET` tests + `npm test`).  
- **Dependabot** configuration for npm, NuGet, and GitHub Actions.  
- Community docs: `SECURITY.md`, `CODE_OF_CONDUCT.md`, `MAINTAINERS.md`, this `CHANGELOG.md`.

### Changed

- Documentation and governance aligned for open-source (MIT) maintenance.

---

## [0.1.0] - 2026-04-01

### Added

- ASP.NET Core API (`apsrtc-dotnet`) with JWT auth, Redis (OTP + token blacklist), PostgreSQL via EF Core, admin/user/duty/leave flows.  
- React client (`apsrtc-react`) with duty portal UX, admin console, and documented quick start.  
- Docker Compose for local PostgreSQL and Redis.  
- README with architecture diagrams, API overview, security notes, and UI screenshots under `docs/ui/`.

