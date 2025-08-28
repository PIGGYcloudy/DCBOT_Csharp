using DCbot.Handlers.Dialogue;
using DCbot.Handlers.Dialogue.Steps;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity.Extensions;
using DSharpPlus.Lavalink;
using DSharpPlus.VoiceNext;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DCbot.Commands
{
    public class commands_Functions : BaseCommandModule
    {
        public List<LavalinkTrack> trackList = new List<LavalinkTrack>();//記得增加檢視播放清單與移除某首歌以及略過
        public List<string> titleList = new List<string>();//用以暫存title以防Lavalink重新連接
        public const int maxList = 6;
        public bool repeatStatus = false;
                
        
        [Command("music")]
        [RequireOwner]
        [Description("音樂控制台")]
        public async Task MusicControl(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }
            //暫停 暫停 停止 循環 清單
            var emojiTmp = new DiscordComponentEmoji(DiscordEmoji.FromName(ctx.Client, ":pause_button:"));
            var pauseButton = new DiscordButtonComponent(ButtonStyle.Secondary, "pauseButtonId", "", false, emojiTmp);

            emojiTmp = new DiscordComponentEmoji(DiscordEmoji.FromName(ctx.Client, ":arrow_forward:"));
            var resumeButton = new DiscordButtonComponent(ButtonStyle.Success, "resumeButtonId", "", false, emojiTmp);

            emojiTmp = new DiscordComponentEmoji(DiscordEmoji.FromName(ctx.Client, ":red_square:"));
            var stopButton = new DiscordButtonComponent(ButtonStyle.Secondary, "stopButtonId", "", false, emojiTmp);

            emojiTmp = new DiscordComponentEmoji(DiscordEmoji.FromName(ctx.Client, ":repeat:"));
            var repeatButton = new DiscordButtonComponent(ButtonStyle.Primary, "repeatButtonId", "", false, emojiTmp);

            var listButton = new DiscordButtonComponent(ButtonStyle.Primary, "listButtonId", "播放清單");

            string description;

            description = "";

            if (connection.CurrentState.CurrentTrack != null)
                description += $"正在播放：{connection.CurrentState.CurrentTrack.Title}\n";
            else
                description += "沒有正在播放的歌曲，使用 'play開始播放\n";

            if (repeatStatus)
                description += "循環模式：開啟\n";
            else
                description += "循環模式：關閉\n";

            description += "1分鐘內無回應控制台自動關閉";

            var Embed = new DiscordEmbedBuilder()
            {
                Title = "音樂控制台",
                Color = DiscordColor.Blurple,
                Description = description
            };

            var messageBuilder = new DiscordMessageBuilder().AddEmbed(Embed).AddComponents(pauseButton, resumeButton, stopButton, repeatButton, listButton);

            var message = await ctx.Channel.SendMessageAsync(messageBuilder);

            var result = await interactivity.WaitForButtonAsync(message, ctx.Member, TimeSpan.FromMinutes(1));

            if (result.TimedOut)
            {
                await ctx.RespondAsync("動作已取消");
                await ctx.Channel.DeleteMessageAsync(message);
                return;
            }

            switch (result.Result.Id)
            {
                case "pauseButtonId":
                    await PauseMusic(ctx);
                    break;
                case "resumeButtonId":
                    await ResumeMusic(ctx);
                    break;
                case "stopButtonId":
                    await StopMusic(ctx);
                    break;
                case "repeatButtonId":
                    await RepeatMusic(ctx);
                    break;
                case "listButtonId":
                    await ListMusic(ctx);
                    break;
                default:
                    await ctx.RespondAsync("動作已取消");
                    await ctx.Channel.DeleteMessageAsync(message);
                    break;
            }

            await ctx.Channel.DeleteMessageAsync(message);
        }
        

        //list功能 查看清單 刪除 進階插播（指定哪一首前面）（還沒做）
        [Command("list")]
        [Description("檢視目前播放清單")]
        public async Task ListMusic(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            await ctx.Channel.SendMessageAsync($"目前清單有{trackList.Count}首歌");

            for (int i = 1; i <= titleList.Count; i++)
            {
                await ctx.Channel.TriggerTypingAsync();
                await ctx.Channel.SendMessageAsync($"第{i.ToString()}首歌：{titleList[i - 1]}");
                await Task.Delay(500);
            }
            
            if (trackList.Count <= 1)
                return;
            
            await ctx.Channel.SendMessageAsync(
                "若要刪除其中音頻請回覆 del\n" +
                "一分鐘未回覆則不進行任何操作");

            var message = await interactivity.WaitForMessageAsync(x => x.Channel == ctx.Channel && x.Author == ctx.User).ConfigureAwait(false);

            if (message.Result == null)
            {
                return;
            }

            if (message.Result.Content == "del")
            {
                await ctx.RespondAsync($"請回覆想要刪除第1~{trackList.Count.ToString()}首中的哪一首");

                message = await interactivity.WaitForMessageAsync(x => x.Channel == ctx.Channel && x.Author == ctx.User).ConfigureAwait(false);

                if (message.Result == null)
                {
                    await ctx.RespondAsync("動作已取消");
                    return;
                }

                int number;
                var isNumber = int.TryParse(message.Result.Content, out number);
                if (!isNumber)
                {
                    await ctx.RespondAsync("輸入無效，動作已取消");
                    return;
                }

                number = int.Parse(message.Result.Content);

                await DeleteMusic(ctx, number);
                return;
            }            
        }

        [Command("play")]
        [Description("搜尋youtube並開始播放")]
        public async Task PlayMusic(CommandContext ctx, [Description("搜尋內容")] params string[] searchStrAry)
        {
            string searchStr;
            if (searchStrAry.Length == 0)
                searchStr = "Rick Astley - Never Gonna Give You Up (Official Music Video)";
            else
                searchStr = string.Join(" ", searchStrAry);

            /****************************已經預防：可能要預防重複呼叫play指令造成tracklist重複播放（導向其他指令）**********************************/
            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            //檢查是否已在播放
            if (connection.CurrentState.CurrentTrack != null)
            {
                var interactivity = ctx.Client.GetInteractivity();

                var interruptButton = new DiscordButtonComponent(ButtonStyle.Danger, "interruptButtonId", "插播");
                var AddButton = new DiscordButtonComponent(ButtonStyle.Success, "AddButtonId", "待播");
                var warnEmbed = new DiscordEmbedBuilder()
                {
                    Title = $"已經正在播放：{connection.CurrentState.CurrentTrack.Title}",
                    Color = DiscordColor.PhthaloGreen,
                    Description = "點擊綠色按鈕待播；點擊紅色按鈕插播\n" +
                    "十秒內未點擊視為取消動作"
                };

                var messageBuilder = new DiscordMessageBuilder().AddEmbed(warnEmbed).AddComponents(AddButton).AddComponents(interruptButton);

                var message = await ctx.Channel.SendMessageAsync(messageBuilder);

                var result = await interactivity.WaitForButtonAsync(message, ctx.Member, TimeSpan.FromSeconds(10));

                if (result.TimedOut)
                {
                    await ctx.RespondAsync("動作已取消");
                    return;
                }
                else if (result.Result.Id == "AddButtonId")
                {
                    await ctx.RespondAsync("進入待播清單");

                    await AddTrackToList(ctx, searchStr);
                    return;
                }
                else if (result.Result.Id == "interruptButtonId")
                {
                    await ctx.RespondAsync("即將插播");

                    await InterruptMusic(ctx, searchStr);
                    return;
                }
            }

            var loadResult = await node.Rest.GetTracksAsync(searchStr);
            if (loadResult.LoadResultType == LavalinkLoadResultType.LoadFailed ||
                loadResult.LoadResultType == LavalinkLoadResultType.NoMatches)
            {
                await ctx.RespondAsync($"找不到影片：{searchStr}||錯誤：loadResult failed").ConfigureAwait(false);
                return;
            }

            var track = loadResult.Tracks.First();

            trackList.Add(track);
            titleList.Add(track.Title);

            while (trackList.Count > 0)
            {
                /*************************************暫時打的預防reconnect，暫無測試方法；初始化各式變數*********************************************/
                if (!lavalink.ConnectedNodes.Any())
                {
                    lavalink = ctx.Client.GetLavalink();
                    if (!lavalink.ConnectedNodes.Any())
                    {
                        await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                        return;
                    }

                    if (connection == null)
                    {
                        connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
                        if (connection == null)
                        {
                            await ctx.RespondAsync("Lavalink 連接失敗");
                            return;
                        }

                        for (int i = 0; i < trackList.Count; i++)
                        {
                            loadResult = await node.Rest.GetTracksAsync(titleList[i]);
                            if (loadResult.LoadResultType == LavalinkLoadResultType.LoadFailed ||
                                loadResult.LoadResultType == LavalinkLoadResultType.NoMatches)
                            {
                                await ctx.RespondAsync($"找不到影片：{titleList[i]}||錯誤：loadResult reconnect failed").ConfigureAwait(false);
                                return;
                            }

                            trackList[i] = loadResult.Tracks.First();
                        }
                    }
                }
                /****************************************************************************************************************************/

                await connection.PlayAsync(trackList[0]);

                if (repeatStatus)
                    await ctx.Channel.SendMessageAsync("循環播放狀態：開啟");

                string musicDescription =
                    $"現正播放： {trackList[0].Title}\n" +
                    $"上傳頻道： {trackList[0].Author}\n" +
                    $"URL： {trackList[0].Uri}";

                var Embed = new DiscordEmbedBuilder()
                {
                    Color = DiscordColor.Aquamarine,
                    Title = "別睡了起來嗨:women_with_bunny_ears_partying: :men_with_bunny_ears_partying: :women_with_bunny_ears_partying: :men_with_bunny_ears_partying: ",
                    Description = musicDescription
                };

                await ctx.Channel.SendMessageAsync(embed: Embed);

                await Task.Delay(5000);

                while (connection.CurrentState.CurrentTrack != null)
                {
                    await Task.Delay(100);
                }

                if (repeatStatus)
                    continue;

                trackList.RemoveAt(0);
                titleList.RemoveAt(0);
            }
        }

        [Command("repeat")]
        [Description("切換循環播放")]
        public async Task RepeatMusic(CommandContext ctx)
        {
            if (repeatStatus)
            {
                repeatStatus = false;
                await ctx.Channel.SendMessageAsync("循環模式已關閉");
            }
            else
            {
                repeatStatus = true;
                await ctx.Channel.SendMessageAsync("循環模式已開啟");
            }
        }

        [Command("Add")]
        [Description("增加一個待播放的歌曲")]
        public async Task AddTrackToList(CommandContext ctx, [Description("搜尋內容")] params string[] searchStrAry)
        {
            string searchStr;
            if (searchStrAry.Length == 0)
            {
                await ctx.RespondAsync("請輸入搜尋內容");
                return;
            }
            else
                searchStr = string.Join(" ", searchStrAry);

            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            //檢查是否已在播放
            if (connection.CurrentState.CurrentTrack == null)
            {
                var errorEmbed = new DiscordEmbedBuilder()
                {
                    Title = "沒有正在播放的音訊，請優先使用 'play 指令",//待優化 （可以自動播放）
                    Color = DiscordColor.Red
                };

                await ctx.RespondAsync(embed: errorEmbed);
                return;
            }

            if (trackList.Count >= maxList)
            {
                await ctx.RespondAsync(
                    $"播放清單已經有{trackList.Count.ToString()}首歌，" +
                    "請使用 'list指令查看並刪除，" +
                    "或等當前音樂結束再增加");
                return;
            }

            var loadResult = await node.Rest.GetTracksAsync(searchStr);
            if (loadResult.LoadResultType == LavalinkLoadResultType.LoadFailed ||
                loadResult.LoadResultType == LavalinkLoadResultType.NoMatches)
            {
                await ctx.RespondAsync($"找不到影片：{searchStr}||錯誤：loadResult failed").ConfigureAwait(false);
                return;
            }

            var track = loadResult.Tracks.First();

            trackList.Add(track);
            titleList.Add(track.Title);

            string musicDescription =
                    $"即將播放： {track.Title}\n" +
                    $"上傳頻道： {track.Author}\n" +
                    $"URL： {track.Uri}";

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.Yellow,
                Title = $"已新增到第{trackList.Count.ToString()}首歌",
                Description = musicDescription
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        [Command("interrupt")]
        [Description("插播並取代目前音訊")]
        public async Task InterruptMusic(CommandContext ctx, [Description("搜尋內容")] params string[] searchStrAry)
        {
            string searchStr;
            if (searchStrAry.Length == 0)
            {
                await ctx.RespondAsync("請輸入搜尋內容");
                return;
            }
            else
                searchStr = string.Join(" ", searchStrAry);

            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            //檢查是否已在播放
            if (connection.CurrentState.CurrentTrack == null)
            {
                var errorEmbed = new DiscordEmbedBuilder()
                {
                    Title = "沒有正在播放的音訊",
                    Color = DiscordColor.Red
                };

                await ctx.RespondAsync(embed: errorEmbed);
                return;
            }

            var loadResult = await node.Rest.GetTracksAsync(searchStr);
            if (loadResult.LoadResultType == LavalinkLoadResultType.LoadFailed ||
                loadResult.LoadResultType == LavalinkLoadResultType.NoMatches)
            {
                await ctx.RespondAsync($"找不到影片：{searchStr}||錯誤：loadResult failed").ConfigureAwait(false);
                return;
            }

            var track = loadResult.Tracks.First();

            trackList[0] = track;
            titleList[0] = track.Title;

            await connection.PlayAsync(trackList[0]);

            await ctx.RespondAsync("插播成功");

            string musicDescription =
                    $"現正播放： {trackList[0].Title}\n" +
                    $"上傳頻道： {trackList[0].Author}\n" +
                    $"URL： {trackList[0].Uri}";

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.Aquamarine,
                Title = "別睡了起來嗨:women_with_bunny_ears_partying: :men_with_bunny_ears_partying: :women_with_bunny_ears_partying: :men_with_bunny_ears_partying: ",
                Description = musicDescription
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        [Command("del")]
        [Description("刪除播放清單中指定歌曲，可用 'list指令查看目前清單")]
        public async Task DeleteMusic(CommandContext ctx, [Description("輸入整數")] int number)
        {
            if (number == 1)
            {
                await SkipMusic(ctx);
                return;
            }

            if (number < 1 || number > trackList.Count)
            {
                await ctx.RespondAsync("數字無效");
                return;
            }

            var trackTmp = trackList[number - 1];

            trackList.RemoveAt(number - 1);
            titleList.RemoveAt(number - 1);

            await ctx.Channel.SendMessageAsync($"成功刪除第{number.ToString()}首歌：{trackTmp.Title}");
        }

        [Command("pause")]
        [Description("音訊暫停 需繼續請使用 'pause")]
        public async Task PauseMusic(CommandContext ctx)
        {
            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            if (connection.CurrentState.CurrentTrack == null)
            {
                await ctx.RespondAsync("沒有正在播放的音訊");
                return;
            }

            await connection.PauseAsync();

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.Red,
                Title = "大家安靜一下",
                Description = "注意:speaking_head: :speaking_head: "
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        [Command("resume")]
        [Description("繼續播放已暫停的音訊")]
        public async Task ResumeMusic(CommandContext ctx)
        {
            var voiceNext = ctx.Client.GetVoiceNext();

            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            if (connection.CurrentState.CurrentTrack == null)
            {
                await ctx.RespondAsync("沒有正在播放的音訊");
                return;
            }

            await connection.ResumeAsync();

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.SpringGreen,
                Title = "好了大家繼續動作",
                Description = "謝謝大家的注意:congratulations: :ideograph_advantage: :regional_indicator_c: :o: :regional_indicator_v: :id: :bat: :bat: "
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        [Command("skip")]
        [Description("跳過正在播放的音樂")]
        public async Task SkipMusic(CommandContext ctx)
        {
            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            if (connection.CurrentState.CurrentTrack == null)
            {
                await ctx.RespondAsync("沒有正在播放的音訊");
                return;
            }

            if (trackList.Count <= 1)
            {
                await ctx.RespondAsync("沒有下一首了");
                return;
            }

            await ctx.RespondAsync("成功跳過");

            if (repeatStatus)
            {
                trackList.RemoveAt(0);
                titleList.RemoveAt(0);
            }

            await connection.StopAsync();
        }

        [Command("stop")]
        [Description("停止播放並清除播放清單")]
        public async Task StopMusic(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            var warnButton = new DiscordButtonComponent(ButtonStyle.Danger, "warnButtonId", "清除");
            //var continueButton = new DiscordButtonComponent(ButtonStyle.Secondary, "continueButtonId", "Continue");
            var warnEmbed = new DiscordEmbedBuilder()
            {
                Title = "即將清除所有播放清單，並停止播放",
                Color = DiscordColor.Rose,
                Description = "點擊按鈕繼續清除\n" +
                "十秒內未點擊視為取消動作"
            };

            var messageBuilder = new DiscordMessageBuilder().AddEmbed(warnEmbed).AddComponents(warnButton)/*.AddComponents(continueButton)*/;

            var message = await ctx.Channel.SendMessageAsync(messageBuilder);

            var result = await interactivity.WaitForButtonAsync(message, ctx.Member, TimeSpan.FromSeconds(10));

            if (result.TimedOut)
            {
                await ctx.RespondAsync("動作已取消");
                return;
            }
            else
            {
                await ctx.RespondAsync("即將清除播放清單");
            }

            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            await node.ConnectAsync(voiceState.Channel);

            var connection = node.GetGuildConnection(ctx.Member.VoiceState.Guild);
            if (connection == null)
            {
                await ctx.RespondAsync("Lavalink 連接失敗");
                return;
            }

            if (connection.CurrentState.CurrentTrack == null)
            {
                await ctx.RespondAsync("沒有正在播放的音訊");
                return;
            }

            trackList.Clear();
            titleList.Clear();

            await connection.StopAsync();
            //await connection.DisconnectAsync();

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.Purple,
                Title = "晚安 :sleeping_accommodation: 瑪卡巴卡",
                Description = "清除所有播放清單"
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        [Command("leave")]//需先開啟機器人後加入語音頻道才可使用，比stop指令更完整，可取代stop
        [Description("清除播放清單並且離開語音頻道")]
        public async Task Leave(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            var warnButton = new DiscordButtonComponent(ButtonStyle.Danger, "warnButtonId", "離開");
            //var continueButton = new DiscordButtonComponent(ButtonStyle.Secondary, "continueButtonId", "Continue");
            var warnEmbed = new DiscordEmbedBuilder()
            {
                Title = "即將清除所有播放清單，並停止播放和離開頻道",
                Color = DiscordColor.Rose,
                Description = "點擊按鈕繼續清除\n" +
                "十秒內未點擊視為取消動作"
            };

            var messageBuilder = new DiscordMessageBuilder().AddEmbed(warnEmbed).AddComponents(warnButton)/*.AddComponents(continueButton)*/;

            var message = await ctx.Channel.SendMessageAsync(messageBuilder);

            var result = await interactivity.WaitForButtonAsync(message, ctx.Member, TimeSpan.FromSeconds(10));

            if (result.TimedOut)
            {
                await ctx.RespondAsync("動作已取消");
                return;
            }
            else
            {
                await ctx.RespondAsync("即將清除播放清單並離開");
            }

            var voiceNext = ctx.Client.GetVoiceNext();
            var lavalink = ctx.Client.GetLavalink();

            if (!lavalink.ConnectedNodes.Any())
            {
                await ctx.RespondAsync("Lavalink 伺服器尚未連接！");
                return;
            }

            var voiceState = ctx.Member.VoiceState;
            if (voiceState == null || voiceState.Channel == null)
            {
                await ctx.RespondAsync("您必須先加入一個語音頻道！");
                return;
            }

            if (voiceState.Channel.Type != ChannelType.Voice)
            {
                await ctx.Channel.SendMessageAsync("語音頻道無效");
                return;
            }

            var node = lavalink.ConnectedNodes.Values.First();
            var connection = node.GetGuildConnection(voiceState.Guild);

            if (connection.CurrentState.CurrentTrack != null)
            {
                trackList.Clear();
                titleList.Clear();
                await connection.StopAsync();
            }

            await connection.DisconnectAsync();

            var Embed = new DiscordEmbedBuilder()
            {
                Color = DiscordColor.Purple,
                Title = "晚安 :sleeping_accommodation: 瑪卡巴卡",
                Description = "清除所有播放清單"
            };

            await ctx.Channel.SendMessageAsync(embed: Embed);
        }

        /**********************************************************************************************/
        [Command("poll")]
        [Description(
            "投票功能\n" +
            "格式為： 'poll[]持續時間[]標題[]Emoji[]Emoji[]...\n" +
            "[]為空格\n")]
        public async Task Poll(
            CommandContext ctx,
            [Description("持續時間為格式為「數字」+「單位」，ex: 10s, 1m")] TimeSpan duration,
            [Description("投票內容")] string title,
            [Description("用哪些emoji進行投票，預設加入:+1:和:-1:")] params DiscordEmoji[] EmojiOptions)
        {
            var interactivity = ctx.Client.GetInteractivity();
            var options = EmojiOptions.Select(x => x.ToString());

            //若是title為空會偵測到第一個emoji
            bool isEmoji = DiscordEmoji.TryFromUnicode(ctx.Client, title, out DiscordEmoji emoji);
            DiscordEmoji firstEmoji = null;
            if (title == "" || isEmoji)
            {
                firstEmoji = DiscordEmoji.FromUnicode(title);
                title = "投票";
            }


            var pollEmbed = new DiscordEmbedBuilder
            {
                Title = title,
                Description = "大家來投票"
            };

            var pollMessage = await ctx.Channel.SendMessageAsync(embed: pollEmbed).ConfigureAwait(false);

            var ThumbUpEmoji = DiscordEmoji.FromName(ctx.Client, ":+1:");
            var ThumbDownEmoji = DiscordEmoji.FromName(ctx.Client, ":-1:");

            await pollMessage.CreateReactionAsync(ThumbUpEmoji).ConfigureAwait(false);
            await pollMessage.CreateReactionAsync(ThumbDownEmoji).ConfigureAwait(false);

            if (isEmoji)
                await pollMessage.CreateReactionAsync(firstEmoji).ConfigureAwait(false);

            foreach (var option in EmojiOptions)
            {
                if (option != ThumbUpEmoji && option != ThumbDownEmoji)
                    await pollMessage.CreateReactionAsync(option).ConfigureAwait(false);
            }

            var result = await interactivity.CollectReactionsAsync(pollMessage, duration).ConfigureAwait(false);

            var results = result.Select(x => $"{x.Emoji}： {x.Total}");
            if (string.Join("\n", results) != "")
            {
                await ctx.Channel.SendMessageAsync(title + "：\n" + string.Join("\n", results)).ConfigureAwait(false);
            }
            else
            {
                await ctx.Channel.SendMessageAsync(title + "：\n哭阿沒人投票QAQ").ConfigureAwait(false);
            }
        }

        [Command("dialogue")]
        //[RequireOwner]
        public async Task Dialogue(CommandContext ctx)
        {
            var inputStep = new TextStep("說話，你這啞巴", null);
            var funnyStep = new IntStep("我中了兩槍", null, maxValue: 100);

            string input = string.Empty;
            int value = 0;

            inputStep.OnValidResult += (result) =>
            {
                input = result;

                if (result == "媽的")
                {
                    inputStep.SetNextStep(funnyStep);
                }
            };

            funnyStep.OnValidResult += (result) => value = result;

            var userChannel = await ctx.Member.CreateDmChannelAsync().ConfigureAwait(false);

            var intputDialogueHandler = new DialogueHandler(
                ctx.Client,
                userChannel,
                ctx.User,
                inputStep
                );

            bool succeeded = await intputDialogueHandler.ProcessDialogue().ConfigureAwait(false);

            if (!succeeded) { return; }

            await ctx.Channel.SendMessageAsync(input).ConfigureAwait(false);

            await ctx.Channel.SendMessageAsync(value.ToString()).ConfigureAwait(false);
        }

        /*
        [Command("gpt")]
        [RequireOwner]
        public async Task ChatGPT(CommandContext ctx, params string[] query)
        {
            //await ctx.DeferAsync();
            //await ctx.Channel.TriggerTypingAsync();

            var api = new OpenAIAPI("");
            if (api != null)
                Console.WriteLine("\napi成功建立\n");
            /*
            var chat = api.Chat.CreateConversation();
            if (chat != null)
                Console.WriteLine("\nchat成功建立\n");
            
            chat.AppendSystemMessage("Type in a query");

            chat.AppendUserInput(string.Join(" ", query));
            
            string response = await chat.GetResponseFromChatbotAsync();
            */
        /*
            var result = await api.Completions.GetCompletion(string.Join(" ", query));

            var Embed = new DiscordEmbedBuilder()
            {
                Title = "來自GPT的回答：" + query,
                Description = /*response*//* result,
                Color = DiscordColor.PhthaloGreen
            };

            await ctx.RespondAsync(embed: Embed);
        }
        */
    }
}
