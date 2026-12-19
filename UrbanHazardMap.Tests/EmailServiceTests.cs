
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Xunit;
using UrbanHazardMap.Services;

namespace UrbanHazardMap.Tests
{
    public class EmailServiceTests
    {
        // TEST 1: Default SMTP port

        [Fact]
        public void EmailSettings_DefaultPort_Is587()
        {
            var settings = new EmailSettings();

            Assert.Equal(587, settings.Port);
        }

        // TEST 2: Default timeout

        [Fact]
        public void EmailSettings_DefaultTimeout_Is10Seconds()
        {
            var settings = new EmailSettings();

            Assert.Equal(10, settings.TimeoutSeconds);
        }

        // TEST 3: STARTTLS enabled by default

        [Fact]
        public void EmailSettings_StartTls_IsEnabledByDefault()
        {
            var settings = new EmailSettings();

            Assert.True(settings.UseStartTls);
        }

        // TEST 4: Recipient logging

        [Fact]
        public async Task ConsoleEmailService_LogsRecipient()
        {
            var logger = new TestLogger<ConsoleEmailService>();
            var service = new ConsoleEmailService(logger);

            await service.SendAsync(
                "test@example.com",
                "Test Institution",
                "Test subject",
                "<p>Test body</p>");

            Assert.Contains(
                logger.Messages,
                message => message.Contains(
                    "Test Institution <test@example.com>"));
        }

        // TEST 5: Subject logging

        [Fact]
        public async Task ConsoleEmailService_LogsSubject()
        {
            var logger = new TestLogger<ConsoleEmailService>();
            var service = new ConsoleEmailService(logger);

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "New hazard report",
                "<p>Test body</p>");

            Assert.Contains(
                logger.Messages,
                message => message.Contains(
                    "Email subject: New hazard report"));
        }

        // TEST 6: HTML body logging

        [Fact]
        public async Task ConsoleEmailService_LogsHtmlBody()
        {
            var logger = new TestLogger<ConsoleEmailService>();
            var service = new ConsoleEmailService(logger);

            const string html = "<h1>Hazard report</h1>";

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                html);

            Assert.Contains(
                logger.Messages,
                message => message.Contains(html));
        }

        // TEST 7: Attachment filename logging

        [Fact]
        public async Task ConsoleEmailService_LogsAttachment()
        {
            var logger = new TestLogger<ConsoleEmailService>();
            var service = new ConsoleEmailService(logger);

            using var stream = new MemoryStream(
                new byte[] { 1, 2, 3 });

            var attachment = new EmailAttachment
            {
                FileName = "hazard.jpg",
                ContentType = "image/jpeg",
                Content = stream
            };

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                "<p>Test body</p>",
                attachment);

            Assert.Contains(
                logger.Messages,
                message => message.Contains(
                    "Email attachment: hazard.jpg"));
        }

        // TEST 8: Optional attachment

        [Fact]
        public async Task ConsoleEmailService_WithoutAttachment_DoesNotLogAttachment()
        {
            var logger = new TestLogger<ConsoleEmailService>();
            var service = new ConsoleEmailService(logger);

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                "<p>Test body</p>");

            Assert.Equal(3, logger.Messages.Count);

            Assert.DoesNotContain(
                logger.Messages,
                message => message.Contains(
                    "Email attachment:"));
        }

        // TEST 9: Successful SMTP delivery

        [Fact]
        public async Task SmtpEmailService_SendsEmailSuccessfully()
        {
            await using var server = new FakeSmtpServer();

            var service = CreateSmtpService(server.Port);

            await service.SendAsync(
                "institution@example.com",
                "Test Institution",
                "New hazard report",
                "<p>Hazard description</p>");

            using var message = await server.GetMessageAsync();

            Assert.Equal("New hazard report", message.Subject);

            Assert.Equal(
                "institution@example.com",
                message.To.Mailboxes.Single().Address);

            Assert.Equal(
                "sender@example.com",
                message.From.Mailboxes.Single().Address);
        }

        // TEST 10: HTML body preservation

        [Fact]
        public async Task SmtpEmailService_PreservesHtmlBody()
        {
            await using var server = new FakeSmtpServer();

            var service = CreateSmtpService(server.Port);

            const string html =
                "<h1>Hazard</h1><p>Damaged road</p>";

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                html);

            using var message = await server.GetMessageAsync();

            Assert.Equal(html, message.HtmlBody?.TrimEnd());
        }

        // TEST 11: Attachment content and MIME type

        [Fact]
        public async Task SmtpEmailService_IncludesAttachment()
        {
            await using var server = new FakeSmtpServer();

            var service = CreateSmtpService(server.Port);

            byte[] expectedContent = { 1, 2, 3, 4, 5 };

            using var stream = new MemoryStream(expectedContent);

            var attachment = new EmailAttachment
            {
                FileName = "hazard.jpg",
                ContentType = "image/jpeg",
                Content = stream
            };

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                "<p>Test body</p>",
                attachment);

            using var message = await server.GetMessageAsync();

            var savedAttachment = Assert.IsType<MimePart>(
                Assert.Single(message.Attachments));

            Assert.Equal(
                "hazard.jpg",
                savedAttachment.FileName);

            Assert.Equal(
                "image/jpeg",
                savedAttachment.ContentType.MimeType);

            using var decoded = new MemoryStream();

            savedAttachment.Content.DecodeTo(decoded);

            Assert.Equal(
                expectedContent,
                decoded.ToArray());
        }

        // TEST 12: Authentication is optional

        [Fact]
        public async Task SmtpEmailService_WithoutUsername_SkipsAuthentication()
        {
            await using var server = new FakeSmtpServer();

            var service = CreateSmtpService(server.Port);

            await service.SendAsync(
                "test@example.com",
                "Institution",
                "Test subject",
                "<p>Test body</p>");

            using var message = await server.GetMessageAsync();

            Assert.DoesNotContain(
                server.Commands,
                command => command.StartsWith(
                    "AUTH",
                    StringComparison.OrdinalIgnoreCase));
        }

        // TEST 13: Connection failure propagation

        [Fact]
        public async Task SmtpEmailService_ConnectionFailure_ThrowsException()
        {
            var listener = new TcpListener(
                IPAddress.Loopback, 0);

            listener.Start();

            int unusedPort =
                ((IPEndPoint)listener.LocalEndpoint).Port;

            listener.Stop();

            var service = CreateSmtpService(unusedPort);

            var exception = await Record.ExceptionAsync(
                () => service.SendAsync(
                    "test@example.com",
                    "Institution",
                    "Test subject",
                    "<p>Test body</p>"));

            Assert.NotNull(exception);

            Assert.IsAssignableFrom<SocketException>(
                exception);
        }

        // TEST 14: Overall SMTP timeout

        [Fact]
        public async Task SmtpEmailService_UnresponsiveServer_TimesOut()
        {
            await using var server = new FakeSmtpServer(
                stallConnection: true);

            var service = CreateSmtpService(
                server.Port,
                timeoutSeconds: 1);

            var stopwatch = Stopwatch.StartNew();

            var exception = await Record.ExceptionAsync(
                () => service.SendAsync(
                    "test@example.com",
                    "Institution",
                    "Test subject",
                    "<p>Test body</p>"));

            stopwatch.Stop();

            Assert.NotNull(exception);

            Assert.True(
                exception is TimeoutException ||
                exception is IOException,
                $"Unexpected exception: {exception}");

            Assert.InRange(
                stopwatch.Elapsed.TotalSeconds,
                0.5,
                5.0);
        }

        // TEST 15: Invalid timeout fallback

        [Fact]
        public async Task SmtpEmailService_InvalidTimeout_FallsBackTo10Seconds()
        {
            await using var server = new FakeSmtpServer(
                stallConnection: true);

            var service = CreateSmtpService(
                server.Port,
                timeoutSeconds: 0);

            var stopwatch = Stopwatch.StartNew();

            var exception = await Record.ExceptionAsync(
                () => service.SendAsync(
                    "test@example.com",
                    "Institution",
                    "Test subject",
                    "<p>Test body</p>"));

            stopwatch.Stop();

            Assert.NotNull(exception);

            Assert.True(
                exception is TimeoutException ||
                exception is IOException,
                $"Unexpected exception: {exception}");

            Assert.InRange(
                stopwatch.Elapsed.TotalSeconds,
                8.0,
                15.0);
        }

        // HELPER: Create SMTP service

        private static SmtpEmailService CreateSmtpService(
            int port,
            int timeoutSeconds = 10)
        {
            var settings = new EmailSettings
            {
                Host = "127.0.0.1",
                Port = port,
                UseStartTls = false,
                Username = string.Empty,
                Password = string.Empty,
                FromEmail = "sender@example.com",
                FromName = "UrbanHazardMap",
                TimeoutSeconds = timeoutSeconds
            };

            return new SmtpEmailService(
                Options.Create(settings));
        }

        // HELPER: Test logger

        private sealed class TestLogger<T> : ILogger<T>
        {
            public List<string> Messages { get; } = new();

            public IDisposable? BeginScope<TState>(
                TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                Messages.Add(formatter(state, exception));
            }
        }

        // HELPER: Local fake SMTP server

        private sealed class FakeSmtpServer : IAsyncDisposable
        {
            private readonly TcpListener _listener;

            private readonly CancellationTokenSource
                _cancellation = new();

            private readonly Task _serverTask;

            private readonly TaskCompletionSource<byte[]>
                _message = new(
                    TaskCreationOptions.RunContinuationsAsynchronously);

            public List<string> Commands { get; } = new();

            public int Port { get; }

            public FakeSmtpServer(
                bool stallConnection = false)
            {
                _listener = new TcpListener(
                    IPAddress.Loopback, 0);

                _listener.Start();

                Port = ((IPEndPoint)
                    _listener.LocalEndpoint).Port;

                _serverTask = RunAsync(stallConnection);
            }

            public async Task<MimeMessage> GetMessageAsync()
            {
                var bytes = await _message.Task.WaitAsync(
                    TimeSpan.FromSeconds(5));

                using var stream = new MemoryStream(bytes);

                return await MimeMessage.LoadAsync(stream);
            }

            private async Task RunAsync(bool stallConnection)
            {
                try
                {
                    using var client =
                        await _listener.AcceptTcpClientAsync(
                            _cancellation.Token);

                    if (stallConnection)
                    {
                        await Task.Delay(
                            Timeout.Infinite,
                            _cancellation.Token);

                        return;
                    }

                    using var stream = client.GetStream();

                    using var reader = new StreamReader(
                        stream,
                        Encoding.UTF8,
                        false,
                        1024,
                        leaveOpen: true);

                    using var writer = new StreamWriter(
                        stream,
                        new UTF8Encoding(false),
                        1024,
                        leaveOpen: true)
                    {
                        AutoFlush = true,
                        NewLine = "\r\n"
                    };

                    await writer.WriteLineAsync(
                        "220 localhost Test SMTP Server");

                    while (!_cancellation.IsCancellationRequested)
                    {
                        var command = await reader.ReadLineAsync(
                            _cancellation.Token);

                        if (command == null)
                        {
                            break;
                        }

                        Commands.Add(command);

                        if (command.StartsWith(
                            "EHLO",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "250 localhost");
                        }
                        else if (command.StartsWith(
                            "HELO",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "250 localhost");
                        }
                        else if (command.StartsWith(
                            "MAIL FROM:",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "250 Sender accepted");
                        }
                        else if (command.StartsWith(
                            "RCPT TO:",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "250 Recipient accepted");
                        }
                        else if (command.Equals(
                            "DATA",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "354 End data with <CRLF>.<CRLF>");

                            var data = new StringBuilder();

                            while (true)
                            {
                                var line =
                                    await reader.ReadLineAsync(
                                        _cancellation.Token);

                                if (line == null)
                                {
                                    throw new IOException(
                                        "SMTP message interrupted.");
                                }

                                if (line == ".")
                                {
                                    break;
                                }

                                if (line.StartsWith(".."))
                                {
                                    line = line.Substring(1);
                                }

                                data.Append(line);
                                data.Append("\r\n");
                            }

                            _message.TrySetResult(
                                Encoding.UTF8.GetBytes(
                                    data.ToString()));

                            await writer.WriteLineAsync(
                                "250 Message accepted");
                        }
                        else if (command.Equals(
                            "QUIT",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync(
                                "221 Goodbye");

                            break;
                        }
                        else
                        {
                            await writer.WriteLineAsync(
                                "502 Command not implemented");
                        }
                    }
                }
                catch (OperationCanceledException)
                    when (_cancellation.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    _message.TrySetException(ex);
                    throw;
                }
            }

            public async ValueTask DisposeAsync()
            {
                _cancellation.Cancel();
                _listener.Stop();

                try
                {
                    await _serverTask;
                }
                finally
                {
                    _cancellation.Dispose();
                }
            }
        }
    }
}
