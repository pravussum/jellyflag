using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyFlag;

/// <summary>Payload handed to <see cref="InjectionService.AddScriptTag"/> by the File Transformation plugin.</summary>
public class PatchRequestPayload
{
    /// <summary>Gets or sets the current file contents.</summary>
    public string? Contents { get; set; }
}

/// <summary>
/// Registers an index.html transformation with the File Transformation plugin (via reflection,
/// because plugins live in separate load contexts) that adds the JellyFlag script tag.
/// </summary>
public class InjectionService : BackgroundService
{
    private const string Marker = "data-jellyflag";
    private static readonly Guid TransformationId = Guid.Parse("64fa8261-12ad-4444-9d57-72f3ddded381");
    private readonly ILogger<InjectionService> _logger;

    /// <summary>Initializes a new instance of the <see cref="InjectionService"/> class.</summary>
    /// <param name="logger">Logger.</param>
    public InjectionService(ILogger<InjectionService> logger)
    {
        _logger = logger;
    }

    /// <summary>Callback invoked by File Transformation: inserts the script tag before &lt;/body&gt;.</summary>
    /// <param name="payload">The request payload.</param>
    /// <returns>The transformed html.</returns>
    public static string AddScriptTag(PatchRequestPayload payload)
    {
        var html = payload.Contents ?? string.Empty;
        if (html.Contains(Marker, StringComparison.Ordinal))
        {
            return html;
        }

        // "../" resolves from <base>/web/index.html to <base>/JellyFlag/..., also with a custom base URL.
        const string Tag = "<script " + Marker + " defer src=\"../JellyFlag/jellyflag.js\"></script>";
        var idx = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return idx >= 0 ? html.Insert(idx, Tag) : html + Tag;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // File Transformation may load after us, so retry for a while.
        for (var attempt = 1; attempt <= 30 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                if (TryRegister())
                {
                    _logger.LogInformation("JellyFlag: registered index.html transformation with File Transformation");
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "JellyFlag: registration attempt {Attempt} failed", attempt);
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
        }

        _logger.LogWarning("JellyFlag: could not register with the File Transformation plugin. Install it from https://www.iamparadox.dev/jellyfin/plugins/manifest.json and restart Jellyfin; without it no flags are shown.");
    }

    private bool TryRegister()
    {
        var ftAssembly = AssemblyLoadContext.All
            .SelectMany(c => c.Assemblies)
            .FirstOrDefault(a => a.FullName?.Contains(".FileTransformation", StringComparison.Ordinal) == true);
        var iface = ftAssembly?.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface");
        var method = iface?.GetMethod("RegisterTransformation");
        if (method is null)
        {
            return false;
        }

        // The parameter is a Newtonsoft JObject from the other plugin's context: build it via reflection.
        var jobjectType = method.GetParameters()[0].ParameterType;
        var self = typeof(InjectionService);
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            id = TransformationId,
            fileNamePattern = @"index\.html",
            callbackAssembly = self.Assembly.FullName,
            callbackClass = self.FullName,
            callbackMethod = nameof(AddScriptTag),
        });
        var parse = jobjectType.GetMethod("Parse", [typeof(string)]);
        var payload = parse?.Invoke(null, [json]);
        if (payload is null)
        {
            return false;
        }

        method.Invoke(null, [payload]);
        return true;
    }
}
