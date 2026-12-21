# Security Policy

## Supported Versions

This project is currently in pre-1.0 (`0.x`) development and consists of multiple NuGet packages. Security fixes are applied only to the latest minor/patch release of each package.

| Package / Line | Version      | Supported          |
| -------------- | ------------ | ------------------ |
| All packages   | Latest `0.x` | :white_check_mark: |
| All packages   | Older `0.x`  | :x:                |

Please ensure you can reproduce the issue on the latest published NuGet versions before submitting a report.

## Reporting a Vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull requests.**

Report all vulnerabilities privately using [GitHub Private Vulnerability Reporting](https://github.com/ppetukhov/filin/security/advisories/new):

1. Open the **Security** tab in this repository.
2. Select **Advisories** -> **Report a vulnerability**.
3. Fill out the advisory form with the details below.

### Information to Include

* **Affected NuGet package(s) and version(s)** (e.g., `0.2.0`, `0.1.1`)
* **Target framework and database provider** (e.g., `net8.0`, `net10.0`, PostgreSQL, SQL Server, SQLite)
* **Minimal reproduction** (code snippet or small sample project)
* **Impact assessment** (e.g., SQL injection, authorization bypass in pipeline behaviors, data leakage, DoS)

## Scope

**In scope:**
* Vulnerabilities in the official NuGet packages maintained in this repository (core mediator, pipeline behaviors, and database integrations).
* SQL injection or unsafe query/parameter handling introduced by our database abstractions.

**Out of scope:**
* Vulnerabilities in underlying database drivers, ORMs, or third-party dependencies (please report those upstream).
* SQL injection or unauthorized data access caused by raw SQL or unvalidated user input passed directly by the consuming application.

## Response & Disclosure Process

* **Initial acknowledgment:** Within **72 hours**.
* **Investigation & fix:** We will validate the issue, develop a patch, and prepare a coordinated release of the affected NuGet package(s).
* **Public disclosure:** Once the patched packages are available on NuGet, we will publish the GitHub Security Advisory and credit you (unless you prefer to remain anonymous).
