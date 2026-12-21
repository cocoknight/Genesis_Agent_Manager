using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgentManager.Infrastructure.Configuration
{
    public sealed class ServerConfiguration
    {
        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 5001;
        public string ApiBasePath { get; set; } = "/api/genesislab/v1";

        public string ListenerPrefix { get { return "http://" + Host + ":" + Port + "/"; } }
        public string ApiUrl { get { return ListenerPrefix.TrimEnd('/') + ApiBasePath; } }

        public static ServerConfiguration Load()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "manager.settings.json");
            ServerConfiguration config = File.Exists(path)
                ? JsonConvert.DeserializeObject<ServerConfiguration>(File.ReadAllText(path))
                : new ServerConfiguration();
            if (config == null) throw new InvalidDataException("Empty manager.settings.json");
            // Deliberately do not allow LAN binding in this localhost-only MVP.
            if (config.Host != "127.0.0.1")
                throw new InvalidDataException("Only 127.0.0.1 is supported in localhost MVP");
            if (config.Port < 1024 || config.Port > 65535)
                throw new InvalidDataException("Invalid REST port");
            if (string.IsNullOrWhiteSpace(config.ApiBasePath) ||
                !config.ApiBasePath.StartsWith("/api/", StringComparison.Ordinal) ||
                config.ApiBasePath.EndsWith("/", StringComparison.Ordinal))
                throw new InvalidDataException("Invalid API base path");
            return config;
        }

        public bool IsAllowedOrigin(string origin)
        {
            Uri uri;
            return Uri.TryCreate(origin, UriKind.Absolute, out uri) &&
                   uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) &&
                   (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host == "127.0.0.1");
        }
    }


}
