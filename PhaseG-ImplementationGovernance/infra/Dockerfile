# Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .

# prefer PhaseG project; fall back to the first *.csproj if not found
ARG PROJECT_REL=PhaseG-ImplementationGovernance/src/ProductAssistant.csproj
RUN if [ ! -f "$PROJECT_REL" ]; then \
      echo "Preferred project not found: $PROJECT_REL"; \
      echo "Available projects:"; find . -name "*.csproj" -maxdepth 6 -print; \
      PROJECT_REL="$(find . -name "*.csproj" -print -quit)"; \
      echo "Falling back to: $PROJECT_REL"; \
    fi; \
    dotnet restore "$PROJECT_REL" && \
    dotnet publish "$PROJECT_REL" -c Release -o /app/publish

# Run on Functions isolated base
FROM mcr.microsoft.com/azure-functions/dotnet-isolated:4-dotnet-isolated8.0
WORKDIR /home/site/wwwroot
COPY --from=build /app/publish .
EXPOSE 80
