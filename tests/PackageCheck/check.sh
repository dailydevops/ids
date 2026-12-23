#!/usr/bin/env bash
# Installs the packed NetEvolve.Ids package into a net8.0 project built with the .NET 8 SDK and a net9.0 project built
# with the .NET 9 SDK, builds both without warnings and runs them.
# Usage: check.sh <folder with the .nupkg>. Needs the .NET 8 and .NET 9 SDKs.
set -euo pipefail

feed=$(cd "$1" && pwd)
package=("$feed"/NetEvolve.Ids.*.nupkg)
version=$(basename "${package[0]}" .nupkg)
version=${version#NetEvolve.Ids.}

# Outside the repository, so that none of its build files apply. The private folders keep the checked package
# out of the global cache and the first-run state of the SDKs out of the home folder.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export NUGET_PACKAGES="$work/packages"
export DOTNET_CLI_HOME="$work/home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true

for major in 8 9; do
  mkdir "$work/net$major"
  cd "$work/net$major"

  cat > global.json <<EOF
{ "sdk": { "version": "$major.0.100", "rollForward": "latestFeature" } }
EOF
  cat > nuget.config <<EOF
<configuration>
  <packageSources>
    <clear />
    <add key="local" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
EOF
  cat > Consumer.csproj <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net$major.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="NetEvolve.Ids" Version="$version" />
  </ItemGroup>
</Project>
EOF
  cat > Program.cs <<'EOF'
using System.Globalization;
using NetEvolve.Ids;

var number = OrderId.Parse("42", CultureInfo.InvariantCulture);
var guid = CustomerId.New();
var text = new ProductCode("A-1");

if (number != new OrderId(42) || guid == CustomerId.Empty || text.ToString() != "A-1")
{
    return 1;
}

Console.WriteLine($"{number} {guid} {text}");
return 0;

[Id<int>]
public partial struct OrderId;

[Id<Guid>]
public partial struct CustomerId;

[Id<string>]
public partial struct ProductCode;
EOF

  echo "== net$major.0 with .NET SDK $(dotnet --version)"
  dotnet build Consumer.csproj --configuration Release
  dotnet bin/Release/net$major.0/Consumer.dll
done
