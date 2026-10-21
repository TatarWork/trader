using System.ComponentModel.DataAnnotations;

namespace TraderBot.Domain.Configuration
{
    public sealed record TinkoffOptions
    {
        public const string SectionName = "Tinkoff";

        [Required(ErrorMessage = "Tinkoff:Token is required (set TINKOFF_TOKEN env var or User Secrets)")]
        public string Token { get; init; } = "";

        public bool Sandbox { get; init; } = true;

        [Required]
        public string AppName { get; init; } = "TraderBot";

        /// <summary>
        /// Только для health-check TCP. SDK всегда ходит на invest-public-api.tinkoff.ru:443.
        /// </summary>
        public string Endpoint { get; init; } = "invest-public-api.tinkoff.ru:443";
    }
}
