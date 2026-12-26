FROM mcr.microsoft.com/dotnet/sdk:8.0 AS compilar
WORKDIR /codigo
COPY src/GymYanten/GymYanten.csproj .
RUN dotnet restore
COPY src/GymYanten .
RUN dotnet publish -c Release -o /listo

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=compilar /listo .
# Las llaves de las sesiones se guardan aquí, para que nadie tenga que volver a entrar tras un reinicio
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R app /home/app/.aspnet
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "GymYanten.dll"]
