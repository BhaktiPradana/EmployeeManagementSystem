# Security Policy

## Supported Versions

| Version | Supported |
| :--- | :--- |
| `main` (latest) | Yes |

## Security Controls

This project implements the following baseline protections:

- **Authentication & Password Storage**: BCrypt adaptive password hashing and HttpOnly, SameSite authentication cookies.
- **Authorization**: Policy-based RBAC and resource-level team-manager validation.
- **Input & Output Safety**: Parameterized EF Core queries, anti-forgery tokens (`[ValidateAntiForgeryToken]`), and Razor HTML encoding.
- **HTTP Hardening**: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, HSTS, and strict TLS certificate validation.
- **Configuration Hygiene**: Never commit real database passwords, SMTP credentials, private keys, or internal network addresses. Use environment variables or `dotnet user-secrets` in all environments.

## Reporting a Vulnerability

If you discover a security vulnerability in this repository:

1. **Do not** open a public GitHub issue with exploit details.
2. Contact the repository maintainer directly via GitHub (`@BhaktiPradana`) with:
   - A description of the vulnerability and affected files/endpoints.
   - Steps to reproduce or proof-of-concept details.
   - Suggested remediation, if available.

We will acknowledge receipt and work to resolve verified issues promptly.
