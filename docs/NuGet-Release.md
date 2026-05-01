# NuGet Release Checklist

1. Update `<Version>` in `src/UBHeap/UBHeap.csproj`.
2. Run restore:

   ```powershell
   dotnet restore UBHeap.sln --configfile NuGet.Config
   ```

3. Build release:

   ```powershell
   dotnet build UBHeap.sln -c Release --no-restore -m:1
   ```

4. Run tests:

   ```powershell
   dotnet test tests/UBHeap.Tests -c Release --no-build
   ```

5. Pack:

   ```powershell
   dotnet pack src/UBHeap -c Release --no-build -o artifacts/packages
   ```

6. Inspect package contents:

   ```powershell
   dotnet nuget verify artifacts/packages/UBHeap.*.nupkg
   ```

7. Publish manually if needed:

   ```powershell
   dotnet nuget push artifacts/packages/UBHeap.<version>.nupkg --api-key <key> --source https://api.nuget.org/v3/index.json
   ```

For the first public release, prefer a conservative version such as `0.1.0` or
`0.1.0-preview.1` until the theorem-grade leader/index-tree core is complete.

## GitHub Release Flow

The repository includes `.github/workflows/release.yml`. After adding a `NUGET_API_KEY` repository
secret, pushing a semantic version tag publishes the package:

```powershell
git tag v0.1.0
git push origin main --tags
```
