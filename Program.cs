using ARSoft.Tools.Net.Dns;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DnsProxy
{
    public static class Program
    {
        public static async Task Main(string[] args)
        {
            await Host.CreateDefaultBuilder(args)
                .UseWindowsService(options => { options.ServiceName = "DnsProxy"; })
                .ConfigureServices((context, services) => { services.AddHostedService<DnsProxyBackgroundService>(); })
                .Build().RunAsync();
        }
    }

    public class DnsProxyBackgroundService(ILogger<DnsProxyBackgroundService> logger, IConfiguration configuration) : BackgroundService
    {
        private readonly ILogger<DnsProxyBackgroundService> _logger = logger;
        private readonly IConfiguration _configuration = configuration;
        private readonly Dictionary<RecordType, DnsClient> _clients = [];
        private readonly DnsServer _server = new();

        private void ConfigureClient()
        {
            Dictionary<string, IEnumerable<string>>? forwarders = _configuration.GetSection("DnsProxy:Forwarders").Get<Dictionary<string, IEnumerable<string>>>();
            if (forwarders == null)
            {
                return;
            }

            foreach (var forwarder in forwarders)
            {
                if (Enum.TryParse(forwarder.Key, true, out RecordType type) && forwarder.Value != null && forwarder.Value.Any())
                {
                    _clients[type] = new DnsClient(forwarder.Value.Select(System.Net.IPAddress.Parse));
                    _logger.LogInformation("DNS Server for Query Type {type}: {servers}", type, string.Join(", ", forwarder.Value));
                }
            }
        }

        protected override async Task ExecuteAsync(CancellationToken token)
        {
            ConfigureClient();

            _server.QueryReceived += OnQueryReceived;
            _server.Start();

            token.Register(_server.Stop);
            await Task.Delay(Timeout.Infinite, token);
        }

        private async Task OnQueryReceived(object? sender, QueryReceivedEventArgs e)
        {
            if (e.Query is not DnsMessage query || query.Questions.Count == 0)
            {
                e.Response = new DnsMessage { ReturnCode = ReturnCode.FormatError };
                return;
            }

            if (!_clients.TryGetValue(query.Questions.First().RecordType, out DnsClient? client))
            {
                client = _clients.GetValueOrDefault(RecordType.Any, DnsClient.Default);
            }

            DnsMessage? response = await client.SendMessageAsync(query, token: CancellationToken.None);
            if (response == null)
            {
                response = query.CreateResponseInstance();
                response.ReturnCode = ReturnCode.ServerFailure;
            }
            e.Response = response;
        }
    }
}