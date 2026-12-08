# Build Stage
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /source

# Copy projects
COPY src/SynapseAdmin/SynapseAdmin.csproj src/SynapseAdmin/
COPY src/SynapseAdmin.Gateways/SynapseAdmin.Gateways.csproj src/SynapseAdmin.Gateways/
COPY LibMatrix/ LibMatrix/

# Restore dependencies
RUN dotnet restore src/SynapseAdmin/SynapseAdmin.csproj -a $TARGETARCH

# Copy everything else and build
COPY . .
WORKDIR /source/src/SynapseAdmin
RUN dotnet publish -c Release -o /app -a $TARGETARCH

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Ship the license and third-party notices with the binaries (AGPL-3.0, MIT, Apache-2.0)
COPY LICENSE THIRD-PARTY-NOTICES.md ./

# Pre-create logs and keys directories and set ownership to non-root app user
RUN mkdir -p /app/logs /app/keys && chown -R app:app /app/logs /app/keys

USER app
ENTRYPOINT ["dotnet", "SynapseAdmin.dll"]
