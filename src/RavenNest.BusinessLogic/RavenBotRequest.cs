using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace RavenNest.BusinessLogic
{
    public class RavenBotRequest : IDisposable
    {
        private readonly RequestPath requestPath;
        private readonly ILogger logger;
        private readonly TcpClient socket;

        private RavenBotRequest(RequestPath requestPath, ILogger logger = null)
        {
            this.requestPath = requestPath;
            this.logger = logger;
            this.socket = new TcpClient();
        }

        public static RavenBotRequest Create(string requestUrl, ILogger logger = null)
        {
            return new RavenBotRequest(RequestPath.Parse(requestUrl), logger);
        }

        public async Task<bool> SendAsync(params string[] args)
        {
            try
            {
                if (!this.socket.Connected)
                {
                    await socket.ConnectAsync(this.requestPath.Host, this.requestPath.Port);
                }

                using (var mem = new MemoryStream())
                using (var writer = new BinaryWriter(mem))
                {
                    var typeData = UTF8Encoding.UTF8.GetBytes(this.requestPath.Method);
                    writer.Write((byte)typeData.Length);
                    writer.Write(typeData);

                    var bytes = args.Select(UTF8Encoding.UTF8.GetBytes).ToArray();

                    var stringSize = (short)bytes.Sum(x => x.Length);
                    var shortSize = (args.Length * sizeof(short));

                    writer.Write((short)(stringSize + shortSize));

                    for (var i = 0; i < args.Length; ++i)
                    {
                        var data = bytes[i];
                        writer.Write((short)data.Length);
                        writer.Write(data);
                    }

                    var stream = socket.GetStream();
                    

                    await stream.WriteAsync(mem.ToArray());
                    await stream.FlushAsync();
                }

                return true;
            }
            catch (Exception exc)
            {
                if (logger != null)
                {
                    // only the count: some requests carry access tokens (pubsub, kickchat)
                    logger.LogError("Error sending request to Ravenbot: '" + requestPath + "', " + args.Length + " args, exc: " + exc.Message);
                }

                return false;
            }
        }

        public void Dispose()
        {
            try
            {
                if (this.socket.Connected)
                {
                    this.socket.Close();
                }

                this.socket.Dispose();
            }
            catch
            {
            }
        }

        public override string ToString()
        {
            return "RavenBotRequest: " + requestPath.ToString();
        }

        private class RequestPath
        {
            public string Host { get; }
            public int Port { get; }
            public string Method { get; }

            public RequestPath(string host, int port, string method)
            {
                Host = host;
                Port = port;
                Method = method;
            }
            public static RequestPath Parse(string value)
            {
                try
                {
                    var hp = value.Split(':', '/');
                    return new RequestPath(hp[0], int.Parse(hp[1]), hp[2]);
                }
                catch
                {
                    return null;
                }
            }

            public override string ToString()
            {
                return $"ravenbot://{Host}:{Port}/{Method}";
            }
        }
    }
}
