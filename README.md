## Local validation

Run these steps before opening a PR.

### 1. Install the .NET 10 SDK

`global.json` requires SDK **10.0.100 or a later 10.0 SDK**. Preview SDKs are not allowed.

```bash
dotnet --version   # run from the repository root; should print 10.0.x
```

### 2. Set up GitHub Packages access

The `github` NuGet source is already declared in `nuget.config`. You only need to supply credentials.

Create a GitHub **personal access token (classic)** with the `read:packages` scope. If the organization uses SAML SSO, authorize the token for `Worklligent`.

Set the credentials in your current terminal session.

Bash:

```bash
export NuGetPackageSourceCredentials_github="Username=YOUR_GITHUB_USERNAME;Password=YOUR_TOKEN"
```

PowerShell:

```powershell
$env:NuGetPackageSourceCredentials_github = "Username=YOUR_GITHUB_USERNAME;Password=YOUR_TOKEN"
```

**Never add your token to `nuget.config` or commit it.**

### 3. Restore, build and test

From the repository root:

```bash
dotnet restore Worklligent.Gateway.slnx --configfile nuget.config
dotnet build Worklligent.Gateway.slnx --no-restore -c Release
dotnet test Worklligent.Gateway.slnx --no-build -c Release
```

All three commands must succeed before you open a PR.

### Troubleshooting

A `401` or `403` during restore usually means the token has expired, lacks `read:packages`, is not authorized for SSO, or your account cannot access the package.
