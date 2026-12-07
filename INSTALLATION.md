# MusicSync installation

MusicSync is a .NET 8 application with an embedded worker. It serves the API and lightweight
web UI from the same process.

## Requirements

All installations need a writable music directory, a persistent config directory, and a
MusicBrainz User-Agent with a contact URL or email. Use external audio sources only when you
have the necessary rights.

Standalone installations also need .NET 8, `ffmpeg`, `ffprobe`, `yt-dlp`, and preferably Deno.
The Docker image already contains this toolchain.

## Configuration

```bash
cp .env.example .env
chmod 600 .env
```

Important values include:

```env
ASPNETCORE_URLS=http://+:28080
Config__Dir=/config
Data__DatabasePath=/config/musicsync.db
Library__Root=/music
Library__StagingDirectory=/music/.musicsync-staging
MusicBrainz__UserAgent=MusicSync/0.1 (https://github.com/ismabellmann/musicsearcher)
```

`.env` contains plaintext environment variables and must not be committed. Secrets entered in
Settings are encrypted with ASP.NET Data Protection and stored in the database; environment
variables take precedence.

## First run

1. Start MusicSync.
2. Open `http://localhost:28080`.
3. Create the first account.
4. Configure optional secrets in Settings.
5. Scan the existing library from Library if files already exist.

Back up the config directory: it contains the SQLite database and data-protection keys.

## Standalone machine

Verify dependencies:

```bash
dotnet --version
ffmpeg -version
ffprobe -version
yt-dlp --version
deno --version
```

Development run:

```bash
mkdir -p config tracks
ASPNETCORE_ENVIRONMENT=Development \
ASPNETCORE_URLS=http://localhost:28080 \
Library__Root="$PWD/tracks" \
Library__StagingDirectory="$PWD/tracks/.musicsync-staging" \
dotnet run --project MusicSync.Api/MusicSync.Api.csproj
```

Production publish/run:

```bash
dotnet publish MusicSync.Api/MusicSync.Api.csproj --configuration Release --output ./publish /p:UseAppHost=false
mkdir -p /var/lib/musicsync/config /srv/music
ASPNETCORE_ENVIRONMENT=Production \
ASPNETCORE_URLS=http://+:28080 \
Config__Dir=/var/lib/musicsync/config \
Data__DatabasePath=/var/lib/musicsync/config/musicsync.db \
Library__Root=/srv/music \
Library__StagingDirectory=/srv/music/.musicsync-staging \
dotnet ./publish/MusicSync.Api.dll
```

For a long-running installation, run the published DLL under a dedicated systemd service
user with read/write access to the config and music directories. Set `Restart=on-failure` and
keep the config directory outside the published application directory.

## Docker or Podman

```bash
cp .env.example .env
chmod 600 .env
mkdir -p local-music local-config
chmod 777 local-music local-config
docker build --platform linux/amd64 -t musicsync:local .
```

Run the local image:

```bash
docker run -d --name musicsync --restart unless-stopped --user 568:568 \
  --env-file .env -p 28080:28080 \
  -v "$PWD/local-music:/music" \
  -v "$PWD/local-config:/config" \
  musicsync:local
```

Podman on SELinux hosts should use `:Z`:

```bash
podman build --platform linux/amd64 -t musicsync:local .
podman run -d --name musicsync --user 568:568 --env-file .env \
  -p 28080:28080 -v "$PWD/local-music:/music:Z" \
  -v "$PWD/local-config:/config:Z" musicsync:local
```

Check the service:

```bash
curl http://localhost:28080/api/health
docker logs -f musicsync
```

The repository `compose.yaml` uses the GHCR image:

```bash
docker compose up -d
docker compose down
```

`down` does not delete the mounted config or music directories.

## HTTPS and HSTS

Plain HTTP is supported for local/private testing. For direct HTTPS, provide a certificate to
Kestrel and use an HTTPS URL:

```bash
ASPNETCORE_URLS=https://+:8443
ASPNETCORE_Kestrel__Certificates__Default__Path=/config/certificate.pfx
ASPNETCORE_Kestrel__Certificates__Default__Password='certificate-password'
Auth__SecureCookies=true
```

In Production, MusicSync redirects HTTP to HTTPS when an `https://` URL is configured and emits
HSTS. HSTS is not emitted by Development mode. If TrueNAS or a reverse proxy terminates TLS,
keep the container on HTTP and configure HTTPS/cookies at the proxy boundary according to its
deployment model.

## TrueNAS custom app

Published image:

```text
ghcr.io/ismabellmann/musicsearcher:latest
```

The image targets `linux/amd64`, listens on port `28080`, and runs as UID/GID `568:568`.

Create the config directory on the NAS:

```bash
mkdir -p /mnt/tank/Servidores/musicsync
chown -R 568:568 /mnt/tank/Servidores/musicsync
```

Grant UID/GID 568 read/write access to the music dataset:

```text
/mnt/tank/ftp/musica
```

Custom-app mounts:

| Container | Host |
|---|---|
| `/music` | `/mnt/tank/ftp/musica` |
| `/config` | `/mnt/tank/Servidores/musicsync` |

Port mapping:

```text
28080 host → 28080 container
```

Environment variables:

```text
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:28080
Config__Dir=/config
Data__DatabasePath=/config/musicsync.db
Library__Root=/music
Library__StagingDirectory=/music/.musicsync-staging
Tools__Ffmpeg=/usr/bin/ffmpeg
Tools__Ffprobe=/usr/bin/ffprobe
Tools__YtDlp=/usr/local/bin/yt-dlp
MusicBrainz__UserAgent=MusicSync/0.1 (https://github.com/ismabellmann/musicsearcher)
Auth__SecureCookies=false
```

Make the GHCR package public for anonymous pulls or configure registry credentials in
TrueNAS. Use a reverse proxy for HTTPS and set `Auth__SecureCookies=true` when the browser
connection is HTTPS.

### Upgrades and backups

Back up before upgrades:

```text
/mnt/tank/Servidores/musicsync/musicsync.db
/mnt/tank/Servidores/musicsync/keys/
```

Recreate the container with the same mounts. Migrations run at startup. Never delete the
config mount during an image upgrade.

## Troubleshooting

### Setup does not appear

If `/config/musicsync.db` already contains an account, setup is complete. Use the existing
credentials or deliberately reset the database after making a backup.

### SQLite cannot be opened

Check that `/config` exists and is writable by the runtime user. On SELinux hosts, use `:Z`.

### Downloads fail

Verify the bundled tools:

```bash
podman exec musicsync yt-dlp --version
podman exec musicsync ffmpeg -version
podman exec musicsync deno --version
```

### Library files cannot be updated

Ensure UID/GID 568 can write `/music`. Staging is intentionally under `/music` so final file
moves remain on the same filesystem.
