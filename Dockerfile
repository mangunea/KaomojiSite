FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file and restore first
COPY KaomojiSite/KaomojiSite.csproj KaomojiSite/
RUN dotnet restore KaomojiSite/KaomojiSite.csproj

# Now copy the source and publish an optimized Release build.
COPY KaomojiSite/ KaomojiSite/
RUN dotnet publish KaomojiSite/KaomojiSite.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

RUN mkdir /data && chown app:app /data
ENV ConnectionStrings__Default="Data Source=/data/kaomoji.db"

# Run as the non-root user that ships with the image (safer by default).
USER app

# .NET containers listen on port 8080 by default.
EXPOSE 8080
ENTRYPOINT ["dotnet", "KaomojiSite.dll"]