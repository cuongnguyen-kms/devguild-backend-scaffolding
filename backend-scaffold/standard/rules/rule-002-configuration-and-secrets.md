# RULE-002: Configuration and Secrets

Checklist items: CB-04, CB-05, SEC-04
Conditions: Always

## Purpose

Bind settings to typed, validated structures and keep every secret out of the source code, locally and in deployed environments.

## Rules

1. RULE-002#1 Settings are bound to typed structures. (CB-04)
2. RULE-002#2 The application validates every required setting at startup and fails fast with a clear message when a value is missing or invalid. (CB-04)
3. RULE-002#3 No secret appears in source files, configuration files or container build files. (CB-05)
4. RULE-002#4 Local secrets come from the mechanism chosen in DEV02. (CB-05)
5. RULE-002#5 A placeholder example file documents every secret key, using placeholder values only. (CB-05)
6. RULE-002#6 The file that holds real local secrets is listed in the ignore file of the version control system. (CB-05)
7. RULE-002#7 Deployed environments read secrets from the secret store chosen in SEC03. (SEC-04)
8. RULE-002#8 Configuration files for Staging and Production contain no secret value. (SEC-04)

## How to verify

- CB-04 (MUST): remove one required setting. Startup stops with a clear message.
- CB-05 (MUST): the ignore file lists the local secrets file, and a secret scan finds nothing.
- SEC-04 (MUST): a scan of the repository and of the built image finds no secrets.

## Baseline profile

- DEV02 = "User secrets + git-ignored .env". Alternatives: Git-ignored .env only; Local secret manager.
- SEC03 = "AWS Secrets Manager". Alternatives: Azure Key Vault; HashiCorp Vault; Platform environment variables; Not decided (ask before scaffolding deployed configuration).
