namespace HN_GenerateProductDescriptionByName.Server.Services
{
    public enum AppMode
    {
        /// <summary>Синтетические данные, внешние сервисы и БД не нужны.</summary>
        Stub,
        /// <summary>Настоящие внешние сервисы и PostgreSQL.</summary>
        Live
    }

    public sealed record ServiceSettings(AppMode Mode, Uri? SearchUrl, Uri? MlUrl, string? ConnectionString)
    {
        public const string SearchUrlKey = "Services:SearchUrl";
        public const string MlUrlKey = "Services:MlUrl";
        public const string ConnectionStringName = "CustomDbContext";

        /// <summary>
        /// Не задано ничего - демо-режим, задано всё - боевой режим.
        /// Частичная настройка считается ошибкой, чтобы не подменить молча настоящие данные синтетическими.
        /// </summary>
        public static ServiceSettings FromConfiguration(IConfiguration configuration)
        {
            var search = configuration[SearchUrlKey]?.Trim();
            var ml = configuration[MlUrlKey]?.Trim();
            var db = configuration.GetConnectionString(ConnectionStringName)?.Trim();

            var missing = new List<string>();
            if (string.IsNullOrEmpty(search)) missing.Add("Services__SearchUrl");
            if (string.IsNullOrEmpty(ml)) missing.Add("Services__MlUrl");
            if (string.IsNullOrEmpty(db)) missing.Add($"ConnectionStrings__{ConnectionStringName}");

            if (missing.Count == 3)
                return new ServiceSettings(AppMode.Stub, null, null, null);

            if (missing.Count > 0)
                throw new InvalidOperationException(
                    "Настройка неполная, не заданы переменные окружения: " + string.Join(", ", missing) +
                    ". Задайте все три или не задавайте ни одной (демо-режим).");

            return new ServiceSettings(AppMode.Live, ParseUrl(search!, "Services__SearchUrl"), ParseUrl(ml!, "Services__MlUrl"), db);
        }

        private static Uri ParseUrl(string value, string name)
        {
            if (!Uri.TryCreate(value.TrimEnd('/') + "/", UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException($"{name}: ожидается абсолютный http(s)-адрес.");
            return uri;
        }
    }
}
