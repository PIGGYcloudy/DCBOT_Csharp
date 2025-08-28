using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.SlashCommands;
using OpenAI_API;

namespace DCbot.SlashCommands
{
    public class commands_openAI : ApplicationCommandModule
    {
        /*
        [SlashCommand("gpt", "Ask ChatGPT")]
        public async Task ChatGPT(InteractionContext ctx, string query)
        {
            await ctx.DeferAsync();

            var api = new OpenAIAPI("");


            var chat = api.Chat.CreateConversation();
            chat.AppendSystemMessage("Type in a query");

            chat.AppendUserInput(query);
            //var result = await api.Completions.GetCompletion(query);

            string response = await chat.GetResponseFromChatbotAsync();

            var Embed = new DiscordEmbedBuilder()
            {
                Title = "來自GPT的回答：" + query,
                Description = /*result*//*response,
                Color = DiscordColor.PhthaloGreen
            };

            await ctx.EditResponseAsync(new DiscordWebhookBuilder().AddEmbed(Embed));
        }
        */
    }
}
