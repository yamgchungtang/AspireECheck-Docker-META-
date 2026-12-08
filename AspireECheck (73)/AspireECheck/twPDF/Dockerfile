# syntax=docker/dockerfile:1.7

# twPDFV20241029 is currently a class library project (not an executable app).
# This Dockerfile builds/publishes the library artifacts and packages fonts
# so downstream services can consume them in a container-friendly way.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore first (better layer caching)
COPY twPDFV20241029.csproj ./
RUN dotnet restore ./twPDFV20241029.csproj

# Copy full source and publish
COPY . ./
RUN dotnet publish ./twPDFV20241029.csproj -c Release -o /app/publish /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app

# Published library artifacts
COPY --from=build /app/publish/ ./

# Optional: copy custom fonts from repo ./fonts into container
# (safe even if folder is empty/not present during some build contexts)
COPY fonts/ /app/Fonts/

# Font discovery paths used by twService FontExtra
# Add more paths with ':' as separator if needed.
ENV TWPDF_FONT_DIRS=/app/Fonts:/usr/share/fonts:/usr/local/share/fonts

# Optional: install common Linux font packages (uncomment if needed)
# RUN apt-get update && apt-get install -y --no-install-recommends \
#     fontconfig fonts-dejavu-core \
#     && rm -rf /var/lib/apt/lists/*

# Since this project is a library, there is no direct ENTRYPOINT to run it.
# This default command is informational; replace in downstream app image.
CMD ["sh", "-c", "echo 'twPDF library artifacts ready in /app'; ls -la /app"]
