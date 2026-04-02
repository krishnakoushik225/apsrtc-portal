# Security policy

## Supported versions

We address security updates for the **default branch** (`main` / `master`) of this repository. Deployments from forks or old tags are your responsibility to patch.

| Component        | Supported |
| ---------------- | --------- |
| `apsrtc-dotnet`  | Yes       |
| `apsrtc-react`   | Yes       |
| Archived tags    | Best effort only |

## Reporting a vulnerability

**Please do not** open a public GitHub issue for undisclosed security vulnerabilities.

1. Use **[GitHub Security Advisories](https://github.com/krishnakoushik225/APSRTC-Duty-Management-Portal/security/advisories/new)** for this repository (preferred), **or**
2. Open a **private** vulnerability report if your GitHub role allows it, **or**
3. Contact maintainers via the routing in [`MAINTAINERS.md`](MAINTAINERS.md).

Include:

- A short description of the issue and its impact  
- Steps to reproduce (or a proof-of-concept)  
- Affected versions or commit SHA, if known  

We aim to acknowledge reports within **a few business days** and coordinate disclosure once a fix is ready. timelines depend on severity and maintainer availability.

## Secure configuration reminders

- Run the API and database **only over TLS** in production.  
- Use a **strong** `JWT_SECRET` (≥ 32 UTF-8 bytes) and **rotate** it if compromised.  
- Never commit `.env` files or production credentials.  

Further detail: [README — Security and data handling](README.md#security-and-data-handling).
