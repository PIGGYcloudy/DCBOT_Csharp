using DCbot.Commands;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using DSharpPlus.Interactivity;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.Lavalink;
using DSharpPlus.Net;
using DSharpPlus.VoiceNext;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace DCbot
{
    public class Bot
    {
        public DiscordClient Client { get; private set; }
        public InteractivityExtension Interactivity { get; private set; }
        public VoiceNextExtension VoiceNext { get; set; }
        public LavalinkExtension Lavalink { get; set; }
        public CommandsNextExtension Commands { get; private set; }
        //public SlashCommandsExtension SlashCommands { get; private set; }

        public async Task RunAsync()
        {
            var json = string.Empty;

            using (var fs = File.OpenRead("config.json"))
            using (var sr = new StreamReader(fs, new UTF8Encoding(false)))
                json = await sr.ReadToEndAsync().ConfigureAwait(false);

            var configJson = JsonConvert.DeserializeObject<ConfigJson>(json);

            var config = new DiscordConfiguration
            {
                Token = configJson.Token,
                TokenType = TokenType.Bot,
                AutoReconnect = true,
                MinimumLogLevel = LogLevel.Debug,
                //UseInternalLogHandler = true;                
            };

            Client = new DiscordClient(config);

            Client.Ready += OnClientReady;

            Client.UseInteractivity(new InteractivityConfiguration 
            {
                Timeout = TimeSpan.FromMinutes(1)
            });

            Client.UseVoiceNext(new VoiceNextConfiguration
            {
                AudioFormat = AudioFormat.Default
            });

            var endpoint = new ConnectionEndpoint
            {
                Hostname = "127.0.0.1",
                Port = 2333
            };

            var lavalinkConfig = new LavalinkConfiguration
            {
                Password = "youshallnotpass",                
                RestEndpoint = endpoint,
                SocketEndpoint = endpoint
            };
            
            var lavalink = Client.UseLavalink();

            var commandsConfig = new CommandsNextConfiguration
            {                
                StringPrefixes = new string[] {configJson.Prefix},
                EnableDms = false,
                EnableMentionPrefix = true,
                DmHelp = true,
                EnableDefaultHelp = true,
                IgnoreExtraArguments = false,
                UseDefaultCommandHandler = true
            };

            Commands = Client.UseCommandsNext(commandsConfig);
            //在Commands資料夾新增後記得
            Commands.RegisterCommands<commands_NoManners>();
            Commands.RegisterCommands<commands_Functions>();
            
            /*
            var slashCommandsConfig = Client.UseSlashCommands();
            
            slashCommandsConfig.RegisterCommands<commands_openAI>();
            */

            await Client.ConnectAsync();

            await lavalink.ConnectAsync(lavalinkConfig);
            //await Client.UpdateStatusAsync(new DiscordActivity("使用 'help", ActivityType.Playing));

            await Task.Delay(-1);
        }

        private Task OnClientReady(DiscordClient client, ReadyEventArgs e)
        {
            return Task.CompletedTask;
        }
    }
}
