using System.Text.Encodings.Web;
using System.Text.Json;
using WorkshopLocalization;

try
{
    if (args.Length == 0 || args is ["--help"] or ["-h"])
    {
        Console.WriteLine("""
            Usage: WorkshopLocalization <validate|dry-run> [--workspace PATH] [--require-all] [--language CODE]
            validate: check local listing files; missing translations are reported, not substituted.
            dry-run: print the item ID and proposed localized text as JSON (requires mod_id.txt).
            --workspace defaults to ./workshop. --language selects one Steam API code for dry-run.
            --require-all fails unless all 14 supported Workshop translations exist.
            Both commands validate every file and run offline. Live updates are not implemented yet.
            """);
        return args.Length == 0 ? 1 : 0;
    }

    var command = args[0];
    if (command is not ("validate" or "dry-run"))
        throw new ArgumentException($"Unknown command: {command}. Use validate or dry-run.");
    var workspace = Path.GetFullPath("workshop");
    string? selectedLanguage = null;
    var requireAll = false;
    var seen = new HashSet<string>(StringComparer.Ordinal);
    for (var i = 1; i < args.Length; i++)
    {
        var option = args[i];
        if (!seen.Add(option))
            throw new ArgumentException($"Repeated option: {option}.");
        switch (option)
        {
            case "--require-all": requireAll = true; break;
            case "--workspace":
            case "--language":
                if (++i == args.Length || string.IsNullOrWhiteSpace(args[i]) || args[i].StartsWith("--"))
                    throw new ArgumentException($"{option} requires a value.");
                if (option == "--workspace") workspace = Path.GetFullPath(args[i]);
                else selectedLanguage = args[i];
                break;
            default: throw new ArgumentException($"Unknown option: {option}.");
        }
    }
    if (selectedLanguage != null && command != "dry-run")
        throw new ArgumentException("--language is only supported with dry-run.");

    var catalog = ListingFiles.ReadLanguages();
    var listings = ListingFiles.ReadListings(workspace, catalog);
    var missing = catalog.Values.Except(listings.Select(listing => listing.Language)).Order(StringComparer.Ordinal).ToArray();
    if (requireAll && missing.Length > 0)
        throw new InvalidDataException($"Missing Workshop translations: {string.Join(", ", missing)}.");
    if (selectedLanguage != null && !listings.Any(listing => listing.Language == selectedLanguage))
        throw new ArgumentException($"No supported translation file for {selectedLanguage}.");
    var itemId = ListingFiles.ReadItemId(workspace, required: command == "dry-run");

    if (command == "validate")
        Console.WriteLine($"Validated {listings.Count}/{catalog.Count} Workshop translations. Localization uploads are not enabled.");
    else
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            mode = "offline-dry-run",
            appId = 2868840,
            // A string preserves the complete uint64 ID in JavaScript/JSON consumers.
            publishedFileId = itemId!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            missingLanguages = missing,
            updates = listings.Where(listing => selectedLanguage == null || listing.Language == selectedLanguage)
        }, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }));
    if (missing.Length > 0)
        Console.Error.WriteLine($"Pending Workshop translations: {string.Join(", ", missing)}.");
    return 0;
}
catch (Exception error) when (error is ArgumentException or IOException or InvalidDataException or UnauthorizedAccessException
    or JsonException or InvalidOperationException)
{
    Console.Error.WriteLine($"Workshop localization failed: {error.Message}");
    return 1;
}
