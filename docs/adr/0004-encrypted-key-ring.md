# ADR 0004: Encrypted Data Protection key ring without a database

- **Status:** Accepted
- **Date:** 2026

## Context

ASP.NET Core Data Protection keys protect the authentication cookies and `ProtectedLocalStorage`. The app has no database, so the key ring lives on disk (`./keys`).

## Decision

Encrypt the Data Protection keys on disk using PBKDF2-SHA256 + AES-256-GCM (`AesXmlEncryptor` / `AesXmlDecryptor`), keyed by `DP_PASSPHRASE`, with no external database.

## Consequences

Data Protection writes `AesXmlDecryptor`'s type name into every key file, so renaming or moving it makes the existing keys unreadable ([AGENTS.md](../../AGENTS.md), "Dynamically Wired Code"). Without `DP_PASSPHRASE`, the keys are stored unencrypted with a startup warning ([ARCHITECTURE.md](../../ARCHITECTURE.md) §10).
