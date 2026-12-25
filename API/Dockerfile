# .NET major sürümü sabit (10.0). ":latest" etiketi yeni major sürüm çıkınca
# (ör. .NET 11) kendiliğinden değişir ve net10.0 uygulama açılamaz; bu yüzden
# sürüm etiketli resmi imajlar kullanılır. Pipeline'daki "build --pull" ile her
# deploy'da 10.0.x'in en güncel güvenlik yamaları yine çekilir.
# Uygulama .NET 11'e taşındığında buradaki iki etiket birlikte güncellenmelidir.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /source

COPY API/DataAnalysis.API.csproj ./API/
COPY Application/DataAnalysis.Application.csproj ./Application/
COPY Domain/DataAnalysis.Domain.csproj ./Domain/
COPY Persistence/DataAnalysis.Persistence.csproj ./Persistence/
COPY Infrastructure/DataAnalysis.Infrastructure.csproj ./Infrastructure/

RUN dotnet restore "./API/DataAnalysis.API.csproj"

COPY . .

RUN dotnet publish "./API/DataAnalysis.API.csproj" \
    --no-restore \
    --self-contained false \
    -c Release \
    -o /source/publish

# Tam ASP.NET runtime imajı (ICU ve tzdata dahil; Türkçe kültür ve saat dilimi için gerekli).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app
COPY --from=build /source/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# root olmayan kullanıcı (imajdaki hazır "app" kullanıcısı)
USER $APP_UID

ENTRYPOINT ["dotnet", "DataAnalysis.API.dll"]
