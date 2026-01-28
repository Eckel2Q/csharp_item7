using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Xml.Linq;

namespace BusStopWebJob
{

    public interface IBusStops
    {
        string GetGreeting();
        Task<List<StopPoint>> GetBusStopsByAtcoCode(string atcoCode);
        Task<Boolean> StoreBusStopsByAtcoCode(string atcoCode);
    }

    public class BusStops: IBusStops
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<BusStops> _logger;

        private readonly string _environment;

        private string _naptanBusStopUrl;
        private string _naptanNamespace;

        private Boolean _localStorage;
        private string _fileName;

        private readonly string _storageAccountName;
        private readonly string _containerName;
        private readonly string _blobName;

        public BusStops(
            IConfiguration configuration,
            ILogger<BusStops> logger,
            IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;

            _logger = logger;
            _httpClientFactory = httpClientFactory;

            // Validate and load configuration with error handling
            _environment = GetRequiredConfigValue("Environment");

            _naptanBusStopUrl = GetRequiredConfigValue("naptan:busStopUrl");
            _naptanNamespace = GetRequiredConfigValue("naptan:namespace");

            _localStorage = _configuration.GetValue("localStorage", false);

            _fileName = GetRequiredConfigValue("localFile:fileName");

            _storageAccountName = GetRequiredConfigValue("azureStorage:accountName");
            _containerName = GetRequiredConfigValue("azureStorage:containerName");
            _blobName = GetRequiredConfigValue("azureStorage:blobName");
        }

        public string GetGreeting()
        {
            string greeting = "Hello, world!";
            _logger.LogInformation($"Greeting: {greeting}");
            return greeting;
        }

        public async Task<List<StopPoint>> GetBusStopsByAtcoCode(string atcoCode)
        {
            string url = String.Format(_naptanBusStopUrl, atcoCode);
            _logger.LogInformation($"Retrieving bus stops from: {url}");

            using HttpClient client = _httpClientFactory.CreateClient("BusStop");
            var response = await client.GetStringAsync(url);

            XDocument doc = XDocument.Parse(response);

            XNamespace ns = _naptanNamespace;
            var stopPoints = doc.Descendants(ns + "StopPoint")
                //.Take(20)
                .Select(r =>
                {
                    XElement elLocation = r.Descendants(ns + "Location").FirstOrDefault();

                    Location location = new Location
                    {
                        GridType = (string)elLocation.Descendants(ns + "GridType").FirstOrDefault(),
                        Easting = (string)elLocation.Descendants(ns + "Easting").FirstOrDefault(),
                        Northing = (string)elLocation.Descendants(ns + "Northing").FirstOrDefault(),
                        Longitude = (float?)elLocation.Descendants(ns + "Longitude").FirstOrDefault(),
                        Latitude = (float?)elLocation.Descendants(ns + "Latitude").FirstOrDefault()
                    };

                    // Ensure latitude and longitude are populated by converting if necessary
                    location.EnsureLatLong();

                    return new StopPoint
                    {
                        AtcoCode = (string?)r.Descendants(ns + "AtcoCode").FirstOrDefault(),
                        CommonName = (string?)r.Descendants(ns + "Descriptor").Descendants(ns + "CommonName").FirstOrDefault(),
                        Location = location
                    };
                })
                .ToList();

            stopPoints.ForEach((s) =>
            {
                _logger.LogDebug(JsonSerializer.Serialize(s));
            });
            _logger.LogInformation($"Number of bus stops: {stopPoints.Count}");
            return stopPoints;
        }

        public async Task<Boolean> StoreBusStopsByAtcoCode(string atcoCode)
        {

            try
            {
                var stopPoints = await GetBusStopsByAtcoCode(atcoCode);

                if (stopPoints.Count > 0)
                {
                    if (_localStorage == true)
                    {
                        // Save to local file
                        await SaveToFileAsynch(stopPoints);
                    }
                    else
                    {
                        // Save to Azure Blob Storage
                        await SaveToBlobAsync(stopPoints);
                    }

                    return true;
                }

                _logger.LogWarning("No stop points found to save.");
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while storing bus stops data.");
                throw;
            }

        }

        private async Task<String> SaveToFileAsynch(List<StopPoint> stopPoints)
        {
            // Serialize list of StopPoints...
            var serializeOptions = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var jsonString = JsonSerializer.Serialize(stopPoints, serializeOptions);

            // Get the current user's Downloads folder
            string downloadsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads"
            );

            // Create the full path for the file
            string filePath = Path.Combine(downloadsPath, _fileName);
            // Write the JSON data to the file
            await File.WriteAllTextAsync(filePath, jsonString);

            _logger.LogInformation($"Saved to File: {filePath}");

            return filePath;
        }

        private async Task<string> SaveToBlobAsync(List<StopPoint> stopPoints)
        {
            // Serialize list of StopPoints...
            var serializeOptions = new JsonSerializerOptions
            {
                WriteIndented = false // Compact JSON for production to reduce size
            };
            var jsonString = JsonSerializer.Serialize(stopPoints, serializeOptions);

            // if dev environment use AzureDeveloperCliCredential, else use ManagedIdentityCredential
            TokenCredential credential = string.Equals(_environment, "Dev", StringComparison.OrdinalIgnoreCase) ? new AzureDeveloperCliCredential() : new ManagedIdentityCredential();

            // Get service client
            var storageUri = new Uri($"https://{_storageAccountName}.blob.core.windows.net");
            var blobServiceClient = new BlobServiceClient(storageUri, credential);

            // Get container client, create if it does not exist
            var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            // Get blobClient
            var blobClient = containerClient.GetBlobClient(_blobName);

            // Write jsonString to blobClient (encapsulate to ensure stream is closed before adjusting header)...
            using (var uploadStream = await blobClient.OpenWriteAsync(overwrite: true))
            {
                // Write directly to uploadStream, (file is large and is memory efficient compared to using MemoryStream)
                using var writer = new StreamWriter(uploadStream);
                await writer.WriteAsync(jsonString);
                await writer.FlushAsync();
            }

            // Set the content type after upload
            await blobClient.SetHttpHeadersAsync(new BlobHttpHeaders
            {
                ContentType = "application/json"
            });

            _logger.LogInformation($"Saved to Storage: {blobClient.Uri}");
            return blobClient.Uri.ToString();
        }
        
        private string GetRequiredConfigValue(string key)
        {
            var value = _configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                var errorMessage = $"Required configuration value '{key}' is missing or empty.";
                _logger.LogError(errorMessage);
                throw new InvalidOperationException(errorMessage);
            }
            return value;
        }

    }

}