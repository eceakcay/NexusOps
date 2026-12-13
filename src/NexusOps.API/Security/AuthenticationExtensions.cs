using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using NexusOps.Application.Interfaces.Security;
using NexusOps.Infrastructure.Security;
using NexusOps.Application.Security;
using Microsoft.Extensions.Options;

namespace NexusOps.API.Security;

public static class AuthenticationExtensions
{
    public static WebApplicationBuilder
        AddNexusOpsAuthentication(
            this WebApplicationBuilder builder)
    {
        var jwtSection =
            builder.Configuration.GetSection(
                JwtOptions.SectionName);

        builder.Services
            .AddOptions<JwtOptions>()
            .Bind(jwtSection)
            .Validate(options =>
                !string.IsNullOrWhiteSpace(
                    options.Issuer) &&
                !string.IsNullOrWhiteSpace(
                    options.Audience) &&
                JwtOptions.HasValidSigningKey(
                    options.SigningKey) &&
                options.AccessTokenExpirationMinutes
                    is >= 1 and <= 60 &&
                options.RefreshTokenExpirationDays
                    is >= 1 and <= 30 &&
                options.ClockSkewSeconds
                    is >= 0 and <= 60,
                "Invalid JWT configuration.")
            .ValidateOnStart();


        var jwtOptions =
            jwtSection.Get<JwtOptions>()
            ?? throw new InvalidOperationException(
                "JWT configuration is missing.");

        if (!JwtOptions.HasValidSigningKey(
            jwtOptions.SigningKey))
        {
            throw new InvalidOperationException(
                "JWT signing key is missing or invalid.");
        }

        builder.Services.AddScoped<
            IAccessTokenService,
            JwtAccessTokenService>();

        builder.Services.AddScoped<AuthenticationOptions>(
             serviceProvider =>
             {
                 var options = serviceProvider
                   .GetRequiredService<IOptions<JwtOptions>>()
                   .Value;

                 return new AuthenticationOptions
                 {
                     RefreshTokenExpirationDays =
                    options.RefreshTokenExpirationDays
                 };
             });

        builder.Services
            .AddAuthentication(
                JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;

                options.IncludeErrorDetails =
                    builder.Environment.IsDevelopment();

                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,

                        ValidIssuer =
                            jwtOptions.Issuer,

                        ValidateAudience = true,

                        ValidAudience =
                            jwtOptions.Audience,

                        ValidateLifetime = true,

                        RequireExpirationTime = true,

                        RequireSignedTokens = true,

                        ValidateIssuerSigningKey = true,

                        IssuerSigningKey =
                            new SymmetricSecurityKey(
                                Convert.FromBase64String(
                                    jwtOptions.SigningKey)),

                        ValidAlgorithms = new[]
                        {
                            SecurityAlgorithms.HmacSha256
                        },

                        ClockSkew =
                            TimeSpan.FromSeconds(
                                jwtOptions.ClockSkewSeconds),

                        NameClaimType = "name",

                        RoleClaimType = "role"
                    };
            });

        builder.Services.AddAuthorization();

        return builder;
    }
}
