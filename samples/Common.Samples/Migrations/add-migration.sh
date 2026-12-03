#!/bin/bash

# usage:
# ./add-migration.sh "MigrationName"

dotnet ef migrations add "MigrationName" --project "./samples/Common.Samples/Common.Samples.csproj" --startup-project "./Common.WebApi/Common.WebApi.csproj"
dotnet ef database update --project "./samples/Common.Samples/Common.Samples.csproj" --startup-project "./Common.WebApi/Common.WebApi.csproj"

echo "NOTE: Seed data is inserted in DB the first time WebApi is running"
