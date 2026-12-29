using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Rudder
{
    // Transport only. The caller verifies the signed manifest before requesting
    // an installer, then verifies the downloaded file before offering to run it.
    public sealed class ReleaseHttp : IDisposable
    {
        private const string Releases = "https://github.com/Salvehn/t-rudder-control/releases/";
        private static readonly Uri Feed = new Uri(Releases + "latest/download/trudder-update.json");
        private const int ManifestLimit = 65536;
        private readonly HttpClient http;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();

        public ReleaseHttp()
        {
            // A standalone csc build can inherit .NET 4.0 defaults (SSL 3.0/TLS 1.0).
            // Use modern protocols on this handler only, with Windows certificate checks.
            http = new HttpClient(new HttpClientHandler
            {
                SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                AllowAutoRedirect = false,
                UseCookies = false,
                MaxResponseHeadersLength = 32
            });
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("TRudderControl/"+typeof(ReleaseHttp).Assembly.GetName().Version.ToString(3));
            http.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        }

        public Task<byte[]> ManifestAsync(CancellationToken token)
        {
            return TransferAsync(Feed, 0, null, null, token);
        }

        public async Task DownloadAsync(Uri url, long expectedBytes, string newFilePath,
            Action<long, double> progress, CancellationToken token)
        {
            if (!ReleaseFile(url)) throw new InvalidDataException("Недопустимый адрес файла обновления.");
            if (expectedBytes <= 0) throw new ArgumentOutOfRangeException("expectedBytes");
            await TransferAsync(url, expectedBytes, Path.GetFullPath(newFilePath), progress, token)
                .ConfigureAwait(false);
        }

        private static bool Https(Uri uri)
        {
            return uri != null && uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttps &&
                uri.IsDefaultPort && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0;
        }

        private static bool ReleaseFile(Uri uri)
        {
            const string prefix = Releases + "download/";
            return Https(uri) && uri.Query.Length == 0 &&
                uri.AbsoluteUri.StartsWith(prefix, StringComparison.Ordinal) &&
                Regex.IsMatch(uri.AbsoluteUri.Substring(prefix.Length), @"\A[A-Za-z0-9._+-]+/[A-Za-z0-9._+-]+\z");
        }

        private static bool Asset(Uri uri)
        {
            return Https(uri) && (uri.Host == "release-assets.githubusercontent.com" ||
                uri.Host == "objects.githubusercontent.com") &&
                Regex.IsMatch(uri.AbsolutePath, @"\A/github-production-release-asset/[0-9]+/[a-fA-F0-9-]+\z");
        }

        private async Task<HttpResponseMessage> OpenAsync(Uri url, CancellationToken token)
        {
            for (int hop = 0; hop <= 3; hop++)
            {
                HttpResponseMessage response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead,
                    token).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.OK) return response;
                using (response)
                {
                    int code = (int)response.StatusCode;
                    if (code != 301 && code != 302 && code != 303 && code != 307 && code != 308)
                        throw new HttpRequestException("Сервер обновлений вернул HTTP " + code + ".");
                    Uri location = response.Headers.Location;
                    Uri next;
                    if (location == null || !Uri.TryCreate(url, location, out next) ||
                        !(Asset(next) || (url == Feed && ReleaseFile(next) &&
                            next.Segments[next.Segments.Length - 1] == Feed.Segments[Feed.Segments.Length - 1])))
                        throw new InvalidDataException("Сервер обновлений перенаправил запрос на недопустимый адрес.");
                    url = next;
                }
            }
            throw new InvalidDataException("Слишком много перенаправлений при загрузке обновления.");
        }

        private async Task<byte[]> TransferAsync(Uri url, long expected, string path,
            Action<long, double> progress, CancellationToken token)
        {
            bool manifest = path == null, created = false;
            long limit = manifest ? ManifestLimit : expected;
            using (var timer = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token))
            {
                CancellationToken cancel = timer.Token;
                timer.CancelAfter(TimeSpan.FromSeconds(30));
                try
                {
                    cancel.ThrowIfCancellationRequested();
                    using (var response = await OpenAsync(url, cancel).ConfigureAwait(false))
                    {
                        long? length = response.Content.Headers.ContentLength;
                        if (length > limit || (!manifest && length.HasValue && length != expected))
                            throw new InvalidDataException("Неверный размер файла обновления.");

                        // ResponseHeadersRead ends HttpClient's cancellation scope at the
                        // headers. Close the response to interrupt a stalled Framework stream.
                        using (cancel.Register(response.Dispose))
                        using (Stream input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (Stream output = manifest ? (Stream)new MemoryStream() :
                            new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
                        {
                            created = !manifest;
                            byte[] buffer = new byte[65536];
                            var clock = Stopwatch.StartNew();
                            long total = 0, reportedAt = 0;
                            while (true)
                            {
                                cancel.ThrowIfCancellationRequested();
                                int n = await input.ReadAsync(buffer, 0, buffer.Length, cancel).ConfigureAwait(false);
                                if (n == 0) break;
                                if (n > limit - total) throw new InvalidDataException("Размер обновления превышает допустимый.");
                                await output.WriteAsync(buffer, 0, n, cancel).ConfigureAwait(false);
                                total += n;
                                if (!manifest)
                                {
                                    // Allow slow connections, but time out after 30 seconds with no data.
                                    timer.CancelAfter(TimeSpan.FromSeconds(30));
                                    if (progress != null && clock.ElapsedMilliseconds - reportedAt >= 100 && total < expected)
                                    {
                                        reportedAt = clock.ElapsedMilliseconds;
                                        progress(total, total / Math.Max(0.001, clock.Elapsed.TotalSeconds));
                                    }
                                }
                            }
                            cancel.ThrowIfCancellationRequested();
                            if ((!manifest && total != expected) || (length.HasValue && length != total))
                                throw new InvalidDataException("Файл обновления загружен не полностью.");
                            if (manifest) return ((MemoryStream)output).ToArray();
                            await output.FlushAsync(cancel).ConfigureAwait(false);
                            if (progress != null) progress(total, total / Math.Max(0.001, clock.Elapsed.TotalSeconds));
                            cancel.ThrowIfCancellationRequested();
                            return null;
                        }
                    }
                }
                catch
                {
                    if (created)
                    {
                        try { File.Delete(path); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                    token.ThrowIfCancellationRequested();
                    if (lifetime.IsCancellationRequested) throw new OperationCanceledException();
                    if (cancel.IsCancellationRequested) throw new TimeoutException("Сервер обновлений не ответил вовремя.");
                    throw;
                }
            }
        }

        public void Dispose()
        {
            if (lifetime.IsCancellationRequested) return;
            lifetime.Cancel();
            http.Dispose();
            lifetime.Dispose();
        }
    }
}
