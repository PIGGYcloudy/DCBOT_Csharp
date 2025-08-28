using DSharpPlus.CommandsNext;
using DSharpPlus.CommandsNext.Attributes;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity.Extensions;
using System.IO;
using System.Threading.Tasks;
//在Commands資料夾新增後記得到Bot.cs register
namespace DCbot.Commands
{
    public class commands_NoManners : BaseCommandModule
    {
        
        [Command("ping")]
        [RequireOwner]
        //[RequireCategories(ChannelCheckMode.Any, "TEXT CHANNELS", "文字頻道")]
        public async Task Ping(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("Pong").ConfigureAwait(false);
        }

        [Command("再見")]
        [Description("看你媽")]
        public async Task GoodBye(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("終於明白你該離開了。").ConfigureAwait(false);
        }

        [Command("早安")]
        [Description("看你媽")]
        public async Task GoodMorning(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("早你媽逼").ConfigureAwait(false);
        }

        [Command("午安")]
        [Description("看你媽")]
        public async Task GoodAfternoon(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("午你媽逼").ConfigureAwait(false);
        }

        [Command("晚安")]
        [Description("看你媽")]
        public async Task GoodNight(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("晚你媽逼").ConfigureAwait(false);
        }

        [Command("你好")]
        [Description("你好爛")]
        public async Task Hello(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync("你好爛").ConfigureAwait(false);
        }

        [Command("相加")]
        [Description("就是加起來")]
        [RequireOwner]
        public async Task Add(
            CommandContext ctx,
            [Description("數字1")] int num1,
            [Description("數字2")] int num2)
        {
            await ctx.Channel.SendMessageAsync((num1 + num2).ToString()).ConfigureAwait(false);
        }

        [Command("學人精")]
        [Description(
            "很煩的功能；"
            + "一分鐘未回覆自動停止；"
            + "快試試")]
        public async Task ResponseMsg(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            await ctx.Channel.SendMessageAsync(":middle_finger:學人精模式開啟:middle_finger:");
            while (true)
            {
                var message = await interactivity.WaitForMessageAsync(x => x.Channel == ctx.Channel && x.Author == ctx.User).ConfigureAwait(false);

                if (message.Result == null)//時間內未回應(1min)自動跳出
                {
                    await ctx.Channel.SendMessageAsync("乖乖閉嘴就沒事了:middle_finger:");
                    break;
                }

                if (message.Result.Content == "閉嘴")
                {
                    await ctx.Channel.SendMessageAsync("高歌離席:middle_finger:");
                    break;
                }

                await ctx.Channel.SendMessageAsync(message.Result.Content + ":middle_finger:");                
            } 
        }

        [Command("responseemoji")]
        [RequireOwner]
        public async Task ResponseReaction(CommandContext ctx)
        {
            var interactivity = ctx.Client.GetInteractivity();

            var message = await interactivity.WaitForReactionAsync(x => x.Channel == ctx.Channel).ConfigureAwait(false);

            await ctx.Channel.SendMessageAsync(message.Result.Emoji);
        }

        [Command("fk")]
        [Description("無傷大雅的小功能")]
        public async Task FkEmoji(CommandContext ctx)
        {
            await ctx.Channel.SendMessageAsync(
                ":middle_finger:        :man:\n" + 
                " :bug::zzz::necktie::bug:\n" +
                "              :rotating_light:    :boot:\n" +
                "            :barber: 8=:punch:=D:sweat_drops:\n" +
                "        :guitar:     :closed_umbrella:\n" +
                "        :boot:       :boot:").ConfigureAwait(false);
        }

        
        [Command("RRR")]
        public async Task SendRRR(CommandContext ctx)
        {            
            using (var stream = new FileStream(@"C:\Users\tseng\OneDrive - NTHU\桌面\DCbot\video\RRRR.mp4", FileMode.Open))
            {
                var messageBuilder = new DiscordMessageBuilder().WithFile("RRRR.mp4", stream);
                await ctx.Channel.SendMessageAsync(messageBuilder);
            }            
        }
        
                      
    }
}
