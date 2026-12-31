using Blazorise;
using Blazorise.Bootstrap;
using Blazorise.Icons.FontAwesome;
using BytexDigital.Blazor.Components.CookieConsent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RavenNest.Blazor.Services;
using RavenNest.BusinessLogic;
using RavenNest.BusinessLogic.Data;
using RavenNest.BusinessLogic.Data.Aggregators;
using RavenNest.BusinessLogic.Game;
using RavenNest.BusinessLogic.Game.Processors.Tasks;
using RavenNest.BusinessLogic.Github;
using RavenNest.BusinessLogic.Net;
using RavenNest.BusinessLogic.Net.DeltaTcpLib;
using RavenNest.BusinessLogic.Net.V2;
using RavenNest.BusinessLogic.Providers;
using RavenNest.BusinessLogic.Serializers;
using RavenNest.BusinessLogic.Tv;
using RavenNest.BusinessLogic.Twitch.Extension;
using RavenNest.Health;
using RavenNest.Sessions;
using Shinobytes.OpenAI;
using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace RavenNest.Blazor
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            var appSettingsSection = Configuration.GetSection("AppSettings");

            services.Configure<OpenAISettings>(Configuration.GetSection("OpenAI"));
            services.Configure<AppSettings>(appSettingsSection);
            // the Discord community bot's way in to the fact store (api/community/facts): a shared key and, for a bot
            // on another machine, the addresses allowed besides this one. No key, no API.
            services.Configure<RavenNest.Blazor.Services.Knowledge.CommunitySettings>(Configuration.GetSection("Community"));
            services.Configure<JsonOptions>(options =>
            {
                options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault | JsonIgnoreCondition.WhenWritingNull;
            });

            //services.AddEndpointsApiExplorer();
            services.AddSwaggerGen();

            var appSettings = appSettingsSection.Get<AppSettings>();
            services.AddLogging(loggingBuilder =>
            {
                var loggingDbContext = new RavenfallDbContextProvider(Options.Create(appSettings));
                loggingBuilder.AddProvider(new RavenfallDbLoggerProvider(loggingDbContext));
            });

            //services.Configure<CookiePolicyOptions>(options =>
            //{
            //    options.CheckConsentNeeded = context => true;
            //    options.MinimumSameSitePolicy = SameSiteMode.None;
            //});


            services.AddCookieConsent(o =>
            {
                o.Revision = 1;
                o.PolicyUrl = "/cookies";

                // Call optional
                o.UseDefaultConsentPrompt(prompt =>
                {
                    prompt.Position = ConsentModalPosition.BottomRight;
                    prompt.Layout = ConsentModalLayout.Bar;
                    prompt.SecondaryActionOpensSettings = false;
                    prompt.AcceptAllButtonDisplaysFirst = false;
                });

                o.Categories.Add(new CookieCategory
                {
                    TitleText = new()
                    {
                        ["en"] = "Google Services",
                        ["de"] = "Google Dienste"
                    },
                    DescriptionText = new()
                    {
                        ["en"] = "Allows the integration and usage of Google services.",
                        ["de"] = "Erlaubt die Verwendung von Google Diensten."
                    },
                    Identifier = "google",
                    IsPreselected = true,

                    Services = new()
                    {
                        //new CookieCategoryService
                        //{
                        //    Identifier = "google-maps",
                        //    PolicyUrl = "https://policies.google.com/privacy",
                        //    TitleText = new()
                        //    {
                        //        ["en"] = "Google Maps",
                        //        ["de"] = "Google Maps"
                        //    },
                        //    ShowPolicyText = new()
                        //    {
                        //        ["en"] = "Display policies",
                        //        ["de"] = "Richtlinien anzeigen"
                        //    }
                        //},
                        new CookieCategoryService
                        {
                            Identifier = "google-analytics",
                            PolicyUrl = "https://policies.google.com/privacy",
                            TitleText = new()
                            {
                                ["en"] = "Google Analytics",
                                ["de"] = "Google Analytics"
                            },
                            ShowPolicyText = new()
                            {
                                ["en"] = "Display policies",
                                ["de"] = "Richtlinien anzeigen"
                            }
                        }
                    }
                });
            });

            services.AddMvc();
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAllOrigins", builder => builder.AllowAnyOrigin());
                options.AddPolicy("AllowAllMethods", builder => builder.AllowAnyMethod());
                options.AddPolicy("AllowAllHeaders", builder => builder.AllowAnyHeader());
            });

            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromHours(24);
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            services.AddRazorPages();
            services.AddServerSideBlazor();
            services.AddHttpContextAccessor();
            services.AddResponseCaching();

            services.AddLocalization();
            services.Configure<RequestLocalizationOptions>(options =>
            {
                var supportedCultures = new[]
                {
                    new CultureInfo("en-US"),  // Add other cultures as needed
                    // new CultureInfo("de-DE"),
                    // new CultureInfo("fr-FR"),
                    // etc.
                };

                options.DefaultRequestCulture = new RequestCulture("en-US");
                options.SupportedCultures = supportedCultures;
                options.SupportedUICultures = supportedCultures;
            });

            services
                .AddBlazorise(options =>
                        {
                            options.Immediate = true;
                        })
            .AddBootstrapProviders()
            .AddFontAwesomeIcons();

            RegisterServices(services, appSettings);

            services.Configure<GzipCompressionProviderOptions>(options =>
              options.Level = System.IO.Compression.CompressionLevel.Optimal);

            services.AddResponseCompression(options =>
            {
                options.Providers.Add<GzipCompressionProvider>();
            });

            services.AddRavenNestHealthChecks(Configuration.GetSection("AppSettings"));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IHostApplicationLifetime applicationLifetime, IWebHostEnvironment env)
        {
            applicationLifetime.ApplicationStopping.Register(
                () => OnApplicaftionStopping(app));

            //app.UseCookiePolicy();

            //#if DEBUG
            //            app.AddRequestTiming();
            //#endif

            app.AddSessionCookies();

            app.UseCors(builder =>
                builder
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowAnyOrigin());

            var localizationOptions = app.ApplicationServices.GetService<IOptions<RequestLocalizationOptions>>();
            app.UseRequestLocalization(localizationOptions.Value);

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
#if DEBUG
            Console.WriteLine("Debug mode");
#endif

            // Serve AI model file downloads BEFORE response compression so that
            // the gzip middleware never wraps the response stream for these large
            // binary files. This is the only reliable way to get full line-speed
            // throughput for multi-GB downloads.
            app.Map("/ai/download", aiApp =>
            {
                aiApp.Run(async context =>
                {
                    const int BufferSize = 256 * 1024;
                    var expirationDate = new DateTime(2026, 3, 30, 23, 59, 59, DateTimeKind.Utc);
                    var basePath = @"C:\ai";

                    if (DateTime.UtcNow > expirationDate)
                    {
                        context.Response.StatusCode = 404;
                        await context.Response.WriteAsync("These files are no longer available.");
                        return;
                    }

                    var folder = context.Request.Query["folder"].ToString();
                    var file = context.Request.Query["file"].ToString();

                    if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(file))
                    {
                        context.Response.StatusCode = 400;
                        await context.Response.WriteAsync("Missing folder or file parameter.");
                        return;
                    }

                    var safeFolder = System.IO.Path.GetFileName(folder);
                    var safeFile = System.IO.Path.GetFileName(file);
                    var filePath = System.IO.Path.Combine(basePath, safeFolder, safeFile);

                    if (!System.IO.File.Exists(filePath) ||
                        !filePath.EndsWith(".safetensors", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = 404;
                        await context.Response.WriteAsync("File not found.");
                        return;
                    }

                    var fileInfo = new System.IO.FileInfo(filePath);
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "application/octet-stream";
                    context.Response.ContentLength = fileInfo.Length;
                    context.Response.Headers["Content-Disposition"] = $"attachment; filename=\"{safeFile}\"";
                    context.Response.Headers["Cache-Control"] = "no-store";

                    // Disable any response buffering
                    var bodyFeature = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpResponseBodyFeature>();
                    bodyFeature?.DisableBuffering();

                    await using var fs = new System.IO.FileStream(
                        filePath,
                        System.IO.FileMode.Open,
                        System.IO.FileAccess.Read,
                        System.IO.FileShare.Read,
                        BufferSize,
                        System.IO.FileOptions.Asynchronous | System.IO.FileOptions.SequentialScan);

                    await fs.CopyToAsync(context.Response.Body, BufferSize, context.RequestAborted);
                });
            });

            app.UseResponseCompression();
            app.UseSession();

            app.UseWebSockets(new WebSocketOptions()
            {
                KeepAliveInterval = TimeSpan.FromSeconds(30)
            });

            // the v2 game connection: one WebSocket per game session (RavenNest.Protocol)
            app.Map(RavenNest.Protocol.ProtocolInfo.Path, v2 => v2.Run(context =>
                context.RequestServices.GetRequiredService<GameConnectionHub>().HandleAsync(context)));

            // local testing in a browser that does not take the development certificate: RAVENNEST_HTTP=1 (Development
            // only) keeps plain http instead of redirecting to https
            if (!(env.IsDevelopment() && System.Environment.GetEnvironmentVariable("RAVENNEST_HTTP") == "1"))
                app.UseHttpsRedirection();
            app.UseResponseCaching();

            app.UseRewriter(new RewriteOptions()
#if !DEBUG
               .AddRedirectToWww()
               .AddRedirectToHttps()
#endif
            );

            app.UseSwagger();
            app.UseSwaggerUI();
            // Without a Cache-Control header browsers guessed how long to keep a file, so after a deploy players kept
            // the old styles and scripts until a Ctrl+Shift+R (2026-11-04). A versioned address (?v=, from
            // asp-append-version or WebHostEnvironmentExtensions.Versioned) changes with the file, so it is kept for
            // good; pictures are checked again after an hour; everything else on every load (a cheap 304 when unchanged).
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    var headers = ctx.Context.Response.Headers;
                    if (ctx.Context.Request.Query.ContainsKey("v"))
                    {
                        headers["Cache-Control"] = "public, max-age=31536000, immutable";
                        return;
                    }

                    var extension = System.IO.Path.GetExtension(ctx.File.Name).ToLowerInvariant();
                    var picture = extension is ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".svg" or ".ico";
                    headers["Cache-Control"] = picture ? "public, max-age=3600" : "no-cache";
                }
            });
            //app.UseStaticFiles(new StaticFileOptions()
            //{
            //    FileProvider = new PhysicalFileProvider(PublicAssetsFolder),
            //    RequestPath = new PathString(""),
            //    DefaultContentType = "application/json",
            //    ServeUnknownFileTypes = true,
            //});

            //app.UseStaticFiles(new StaticFileOptions()
            //{
            //    FileProvider = new PhysicalFileProvider("G:\\Ravenfall\\Projects\\RavenNest\\Publish\\wwwroot"),
            //    DefaultContentType = "application/json",
            //    ServeUnknownFileTypes = true,
            //});

            //app.UseUseBlazorise(options => { options.DelayTextOnKeyPress = true; });

            /*
                Linux
             */
            app.Map("/download/linux", builder =>
            {
                builder.Run(async context =>
                {
                    var gameData = app.ApplicationServices.GetService<GameData>();
                    var release = await Github.GetGithubReleaseAsync();
                    var clientVersion = gameData.GetClientVersion();
                    var client = gameData.Client;

                    if (release != null && release.Version >= clientVersion)
                    {
                        if (client.ClientVersion != release.VersionString)
                        {
                            client.ClientVersion = release.VersionString;
                            client.DownloadLink = release.UpdateDownloadUrl_Win;
                        }

                        var url = release.FullDownloadUrl_Linux;
                        context.Response.Redirect(url);
                        return;
                    }

                    // fall back to saved settings in db.
                    var redirectUrl = gameData.Client.DownloadLink;//Ravenfall.v0.9.4.1a-alpha-linux.7z
                    redirectUrl = redirectUrl.Replace("update-linux.7z", $"Ravenfall.v{client.ClientVersion}-alpha-linux.7z");
                    context.Response.Redirect(redirectUrl);
                });
            });


            /*
                Windows
             */
            app.Map("/download/latest", builder =>
            {
                builder.Run(async context =>
                {
                    var gameData = app.ApplicationServices.GetService<GameData>();
                    var release = await Github.GetGithubReleaseAsync();
                    var clientVersion = gameData.GetClientVersion();
                    var client = gameData.Client;

                    if (release != null && release.Version >= clientVersion)
                    {
                        if (client.ClientVersion != release.VersionString)
                        {
                            client.ClientVersion = release.VersionString;
                            client.DownloadLink = release.UpdateDownloadUrl_Win;
                        }

                        context.Response.Redirect(release.FullDownloadUrl_Win);
                        return;
                    }

                    // fall back to saved settings in db.
                    var redirectUrl = gameData.Client.DownloadLink;
                    redirectUrl = redirectUrl.Replace("update.7z", $"Ravenfall.v{client.ClientVersion}-alpha.7z");
                    context.Response.Redirect(redirectUrl);
                });
            });

            app.Map("/session-state.js", builder =>
            {
                builder.Run(async context =>
                {
                    var sessionInfo = new RavenNest.Models.SessionInfo();
                    context.Response.ContentType = "text/javascript";
                    var service = app.ApplicationServices.GetService<SessionInfoProvider>();

                    service.TryGet(context.GetSessionId(), out sessionInfo);
                    context.Response.Headers.Add("Cache-Control", "no-cache, no-store");
                    context.Response.Headers.Add("Expires", "-1");

                    await context.Response.WriteAsync($"var SessionState = {JSON.Stringify(sessionInfo)};");
                });
            });


            app.UseRouting();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRavenNestHealthChecks();
                endpoints.MapBlazorHub();
                endpoints.MapControllers();
                endpoints.MapFallbackToPage("/_Host");
            });

            app.MapWhen(x => !x.WebSockets.IsWebSocketRequest && !x.Request.Path.Value.StartsWith("/api"), builder =>
            {
                builder.UseRouting();
                builder.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllerRoute(
                        name: "default",
                        pattern: "{controller=Home}/{action=Index}/{id?}");

                    endpoints.MapFallbackToController("Index", "Home");
                });
            });

            // Start the TCP Api
            app.ApplicationServices.GetService<ITcpSocketApi>().Start();
            app.ApplicationServices.GetService<DeltaServer>().Start();
            app.ApplicationServices.GetService<GameConnectionHub>();

            // made now, so quest progress is counted from the start (the task processors report to it)
            app.ApplicationServices.GetService<QuestManager>();
            app.ApplicationServices.GetService<StreamQuestManager>();
            app.ApplicationServices.GetService<ClanQuestManager>();
            app.ApplicationServices.GetService<AchievementManager>();
            // the tower counts gathering for its parts' objectives from the first round on (QuestTracker.Tower)
            app.ApplicationServices.GetService<RavenNest.BusinessLogic.Game.TowerManager>();
            app.ApplicationServices.GetService<StreamerQuestManager>();
            app.ApplicationServices.GetService<VillageStoryManager>();
            // made now, so the fishing processor knows the own boats' guests (the captain's cut)
            app.ApplicationServices.GetService<BoatManager>();

            // Start Generating Ravenfall Tv Episodes
            app.ApplicationServices.GetService<RavenfallTvManager>();

            // Start the report aggregators
            app.ApplicationServices.GetService<MarketplaceReportAggregator>();
            app.ApplicationServices.GetService<EconomyReportAggregator>();

            // the news that ships with this server goes on the site once its game version is out (ReleaseNews)
            try
            {
                app.ApplicationServices.GetService<RavenNest.Blazor.Services.Announcements.AnnouncementService>()?.SeedReleaseNews();
            }
            catch (Exception exc)
            {
                System.Console.WriteLine("Could not put the release news on the site: " + exc.Message);
            }

            // 0.9.7.0a's first stream and Early Birds as they should have been (UpdateHonourManager, does nothing once done)
            app.ApplicationServices.GetService<UpdateHonourManager>()?.CorrectFirstOf0970();

            // chain rewards that went missing before they were counted per account (QuestManager.GiveMissedChainRewards,
            // does nothing once given, and nothing after 2026-12-12)
            app.ApplicationServices.GetService<QuestManager>()?.GiveMissedChainRewards();
            // the sleigh chain pays 10 Christmas Tokens since 2026-12-13: those who finished it earlier get them once
            app.ApplicationServices.GetService<QuestManager>()?.GiveEarlierChainTokens();
            // and since 2026-12-14 to every character, not once an account: the characters that missed it get it once
            app.ApplicationServices.GetService<QuestManager>()?.GiveSleighTokensToEveryCharacter();
            // dungeon drops that told two Christmas Tokens and gave one, this festival until 2026-12-16: the second one, once
            app.ApplicationServices.GetService<QuestManager>()?.GiveMissingSecondTokens();
            // enchanted gear that was used up as a skin until 2026-12-31 (UsedUpGear), once
            app.ApplicationServices.GetService<UsedUpGear>()?.GiveBack();
            // experience quests asked for Slayer exp (only from raids and dungeons) and a share of a level (days at high
            // levels) until 2026-12-14: the open ones get another skill or their minutes of training, once
            app.ApplicationServices.GetService<QuestManager>()?.FixExpQuestAmounts();

            // cheers and subs the bot sent while nothing counted them (January 2025 to 2026-11-30), once
            app.ApplicationServices.GetService<TwitchLoyaltyManager>()?.BackfillFromBotLog();
        }

        private void OnApplicaftionStopping(IApplicationBuilder app)
        {
            SimpleDropHandler.StopSaving();
            // writes its last counts into the game data, so before that saves for the last time
            Dispose<ClanQuestManager>(app);
            Dispose<GameData>(app);
            Dispose<ITcpSocketApi>(app);
            Dispose<IGameProcessorManager>(app);
            Dispose<MarketplaceReportAggregator>(app);
            Dispose<EconomyReportAggregator>(app);
            Dispose<RavenfallTvManager>(app);
            Dispose<DeltaServer>(app);
            Dispose<GameConnectionHub>(app);
        }

        private void Dispose<T>(IApplicationBuilder app) where T : IDisposable
        {
            try
            {
                app.ApplicationServices.GetService<T>().Dispose();
            }
            catch { }
        }

        private static void RegisterServices(IServiceCollection services, AppSettings settings)
        {
            var bus = MessageBus.Shared;
            services.AddSingleton<IMessageBus>(bus);

            services.AddHostedService<ServerEventService>();

            // Picks up a Twitch rename made part way through a stream. Session start handles the
            // case where someone renames first and then launches the game.
            services.AddHostedService<RavenNest.BusinessLogic.Game.PlatformNameWatcher>();
            services.AddHostedService<RavenNest.BusinessLogic.Game.MarketplaceExpiryWatcher>();
            services.AddHostedService<RavenNest.BusinessLogic.Game.StreamerShop.StreamerShopExpiryWatcher>();
            // deleted characters are removed for good after their 7 days
            services.AddHostedService<RavenNest.BusinessLogic.Game.DeletedCharacterWatcher>();
            services.AddHostedService<RavenNest.BusinessLogic.Game.GameReleaseWatcher>();
            // the thank-you boards: the Patreon supporters, synced once a day (only production refreshes the token)
            services.AddHostedService<RavenNest.BusinessLogic.Game.PatreonSupporterWatcher>();

            // Server settings and the AI service on top of them. Both are singletons and both read
            // their values fresh on every call, so changing a key in the admin panel takes effect on
            // the next request rather than on the next restart.
            services.AddSingleton<RavenNest.BusinessLogic.Settings.IServerSettingsProvider, RavenNest.BusinessLogic.Settings.ServerSettingsProvider>();
            services.AddSingleton<RavenNest.BusinessLogic.AI.IAiService, RavenNest.BusinessLogic.AI.AiService>();

            // Rebuilt from the transaction log on a timer rather than stored, so it can never
            // disagree with the trades it came from.
            services.AddSingleton<RavenNest.BusinessLogic.Game.MarketPriceIndex>();

            services.AddSingleton<MarketplaceReportAggregator>();
            services.AddSingleton<EconomyReportAggregator>();

            services.AddSingleton<EconomyService>();
            services.AddSingleton<PatreonService>();
            services.AddSingleton<AuthService>();
            services.AddSingleton<SessionService>();
            services.AddSingleton<HighscoreService>();
            services.AddSingleton<ItemService>();
            services.AddSingleton<ClanService>();
            services.AddSingleton<PublicClanService>();
            services.AddSingleton<ClanImageService>();
            services.AddSingleton<BoatService>();
            services.AddSingleton<CharacterLookService>();
            services.AddSingleton<LogoService>();
            services.AddSingleton<PlayerService>();
            services.AddSingleton<GearService>();
            services.AddSingleton<NotificationService>();
            services.AddSingleton<TwitchService>();
            services.AddSingleton<RavenNest.Blazor.Services.Announcements.AnnouncementService>();
            services.AddSingleton<RavenNest.Blazor.Services.Announcements.DiscordAnnouncer>();
            services.AddSingleton<RavenNest.Blazor.Services.Announcements.NewsAssistant>();
            services.AddSingleton<RavenNest.Blazor.Services.Knowledge.FactService>();
            services.AddSingleton(provider => new RavenNest.Blazor.Services.Knowledge.GameReleaseNotes());
            // a singleton that is also the hosted service, so the button on /admin/knowledge asks the same one the timer runs
            services.AddSingleton<RavenNest.Blazor.Services.Knowledge.KnowledgeRefresher>();
            services.AddHostedService(provider => provider.GetRequiredService<RavenNest.Blazor.Services.Knowledge.KnowledgeRefresher>());
            // the community bot's "refresh now" (api/community/facts/refresh), at most one every two minutes
            services.AddSingleton(provider => new RavenNest.Blazor.Services.Knowledge.KnowledgeRefreshGate(
                reason => provider.GetRequiredService<RavenNest.Blazor.Services.Knowledge.KnowledgeRefresher>().RefreshOnRequestAsync(reason)));
            services.AddSingleton<RavenNest.Blazor.Services.Assistant.GameActions>();
            services.AddSingleton<RavenNest.Blazor.Services.Assistant.PlayerAssistant>();
            services.AddSingleton<MarketplaceService>();
            services.AddSingleton<AccountService>();
            services.AddSingleton<UserService>();
            services.AddSingleton<ServerService>();
            services.AddSingleton<BotService>();
            services.AddSingleton<OutfitService>();
            services.AddSingleton<AIAssistanceService>();
            services.AddSingleton<LoyaltyService>();
            services.AddSingleton<TownService>();
            services.AddSingleton<WikiBlocks>();
            services.AddSingleton<WikiService>();
            services.AddSingleton<QuestPageService>();



            services.AddSingleton<IOpenAIFunctionCallService, AIAssistanceFunctionCallbacks>();
            services.AddSingleton<IOpenAIRequestBuilderFactory, OpenAIRequestBuilderFactory>();
            services.AddSingleton<IOpenAIModelProvider, OpenAIModelProvider>();
            services.AddSingleton<IOpenAIClient, OpenAIClient>();
            services.AddSingleton<RavenfallTvManager>();

            services.AddSingleton<IRavenBotApiClient, RavenBotApiClient>();

            services.AddSingleton<IKernel, Kernel>();

            services.AddSingleton<IMemoryCache, MemoryCache>();
            services.AddSingleton<IMemoryFileCacheProvider, MemoryFileCacheProvider>();

            services.AddSingleton<ISecureHasher, SecureHasher>();
            services.AddSingleton<IBinarySerializer, CompressedJsonSerializer>();

            services.AddSingleton<PlayerManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.AccountLinks>();
            services.AddSingleton<RavenNest.BusinessLogic.Kick.KickChat>();
            services.AddSingleton<GameManager>();
            services.AddSingleton<MarketplaceManager>();
            services.AddSingleton<SessionManager>();
            services.AddSingleton<HighScoreManager>();

            services.AddSingleton<IAuthManager, AuthManager>();
            services.AddSingleton<ClientLoginManager>();
            services.AddSingleton<ItemManager>();
            services.AddSingleton<AdminManager>();
            services.AddSingleton<IServerManager, ServerManager>();
            services.AddSingleton<VillageManager>();
            services.AddSingleton<VillageRoadManager>();
            services.AddSingleton<VillageDecorManager>();
            services.AddSingleton<BoatManager>();
            services.AddSingleton<MangroveManager>();
            services.AddSingleton<BottleManager>();
            services.AddSingleton<LegendaryManager>();
            services.AddSingleton<SubstitutionManager>();
            services.AddSingleton<QuestManager>();
            services.AddSingleton<StreamQuestManager>();
            services.AddSingleton<ClanQuestManager>();
            services.AddSingleton<AchievementManager>();
            services.AddSingleton<StreamerQuestManager>();
            services.AddSingleton<VillageStoryManager>();
            services.AddSingleton<HeroModeManager>();
            services.AddSingleton<UpdateHonourManager>();
            services.AddSingleton<UsedUpGear>();
            services.AddSingleton<TwitchLoyaltyManager>();
            services.AddSingleton<IPatreonManager, PatreonManager>();
            services.AddSingleton<IClanManager, ClanManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.ClanBank.ClanBankManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.StreamerShop.StreamerShopManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.ClanImages.ClanImageManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.ClanPageManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.SkillTreeManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.GemManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.BattlePetManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.OutfitManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.TowerManager>();
            services.AddSingleton<RavenNest.BusinessLogic.Game.AutoUseBoard>();
            services.AddSingleton<INotificationManager, NotificationManager>();

            services.AddSingleton<IQueryBuilder, QueryBuilder>();
            services.AddSingleton<IEntityResolver, EntityResolver>();
            services.AddSingleton<IIntegrityChecker, PlayerIntegrityChecker>();
            services.AddSingleton<ITwitchClient, TwitchClient>();

            services.AddSingleton<GameData>();
            services.AddSingleton<GameDataMigration>();
            services.AddSingleton<GameDataBackupProvider>();

            services.AddSingleton<EnchantmentManager>();
            services.AddSingleton<PlayerInventoryProvider>();
            services.AddSingleton<IPlayerHighscoreProvider, PlayerHighscoreProvider>();
            services.AddSingleton<IRavenfallDbContextProvider, RavenfallDbContextProvider>();
            services.AddSingleton<SessionInfoProvider>();
            services.AddSingleton<IPropertyProvider, MemoryCachedPropertyProvider>();


            services.AddSingleton<IGameProcessorManager, GameProcessorManager>();
            services.AddSingleton<GameEventRouter>();
            services.AddSingleton<GameConnectionTokens>();
            services.AddSingleton<GameConnectionHub>();

            services.AddSingleton<ITcpSocketApiConnectionProvider, TcpSocketApiConnectionProvider>();
            services.AddSingleton<ITcpSocketApi, TcpSocketApi>();
            services.AddSingleton<ITwitchExtensionConnectionProvider, TwitchExtensionConnectionProvider>();
            services.AddSingleton<IExtensionPacketDataSerializer, JsonPacketDataSerializer>();

            //services.AddHostedService<TcpSocketApiHostedService>();

            services.AddSingleton<DeltaServer>(services => new DeltaServer(
                services.GetService<ILogger<DeltaServer>>(),
                settings,
                services.GetService<GameData>(),
                services.GetService<SessionManager>(),
                services.GetService<PlayerManager>()));
        }
    }
}
