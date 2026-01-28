# Use .NET SDK image for development environment
FROM mcr.microsoft.com/dotnet/sdk:9.0

# Set working directory
WORKDIR /app

# Copy project file and restore dependencies
COPY *.csproj .
RUN dotnet restore

# Copy all source files
COPY . .

# Default to bash shell for development
CMD ["/bin/bash"]