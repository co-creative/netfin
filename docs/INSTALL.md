# Install

The library is a single NuGet package, [Net.Code.BankStatements](https://www.nuget.org/packages/Net.Code.BankStatements). It targets .NET 10 and later.

Pick the way your project manages packages:

```bash tab=".NET CLI"
dotnet add package Net.Code.BankStatements
```

```xml tab="PackageReference"
<ItemGroup>
  <PackageReference Include="Net.Code.BankStatements" Version="{{version}}" />
</ItemGroup>
```

```xml tab="Central package management"
<!-- Directory.Packages.props -->
<ItemGroup>
  <PackageVersion Include="Net.Code.BankStatements" Version="{{version}}" />
</ItemGroup>

<!-- In the project file -->
<ItemGroup>
  <PackageReference Include="Net.Code.BankStatements" />
</ItemGroup>
```
