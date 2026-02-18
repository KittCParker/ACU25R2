using IdentityServer4;
using IdentityServer4.Models;
using System.Collections.Generic;

namespace PX.Commerce.Amazon
{
    internal static class AmazonAppConnectedApplication
    {
        //Here until platform allows storing in DB
        internal const string AmazonAppClientId = "ED850204-2666-27D9-1380-30D24D81075E";
        private static readonly string AmazonAppClientSecret = "ELAn8kGGLDkXqAsQc8P6Dg";

        private static readonly List<string> AmazonAppRedirectUris = new List<string>
        {
            "https://amazonconnect.acumatica.com/auth/callback",
            "https://commerceconnect.acumatica.com/amz/auth/callback",
            "https://getpostman.com/oauth2/callback",
            "https://oauth.pstmn.io/v1/callback"
        };

        internal static Client AmazonAppClientForRegistration()
        {
            var amazonAppClient = new Client
            {
                ClientName = "Amazon Public App",
                Enabled = true,
                AllowedGrantTypes = GrantTypes.Code,
                RedirectUris = AmazonAppRedirectUris,
                ClientSecrets = new List<Secret> { new Secret(AmazonAppClientSecret.Sha256()) },
                AccessTokenType = AccessTokenType.Reference,
                RequireConsent = false,
                AllowedScopes = new List<string>
                {
                    "api"
                }
            };
            return amazonAppClient;
        }
    }
}
