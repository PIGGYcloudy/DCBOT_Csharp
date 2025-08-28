using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Interactivity.Extensions;
using System;
using System.Threading.Tasks;

namespace DCbot.Handlers.Dialogue.Steps
{
    public class IntStep : DialogueStepBase
    {
        private readonly int? _minValue;
        private readonly int? _maxValue;

        private IDialogueStep _nextStep;

        public IntStep(
            string content,
            IDialogueStep nextStep,
            int? minValue = null,
            int? maxValue = null): base(content)
        {
            _nextStep = nextStep;
            _minValue = minValue;
            _maxValue = maxValue;
        }

        public Action<int> OnValidResult { get; set; } = delegate { };

        public override IDialogueStep NextStep => _nextStep;

        public void SetNextStep(IDialogueStep nextStep)
        {
            _nextStep = nextStep;
        }

        public override async Task<bool> ProcessStep(DiscordClient client, DiscordChannel channel, DiscordUser user)
        {
            var embedBuilder = new DiscordEmbedBuilder
            {
                Title = $"回答整數阿傻逼",
                Description = $"{user.Mention}, {_content}",
            };

            embedBuilder.AddField("如要停止對話", "請打 'cancel 指令");

            if (_minValue.HasValue)
            {
                embedBuilder.AddField("最小：", $"{_minValue.Value}");
            }
            if (_maxValue.HasValue)
            {
                embedBuilder.AddField("最大：", $"{_maxValue.Value}");
            }

            var interactivity = client.GetInteractivity();

            while (true)
            {
                var embed = await channel.SendMessageAsync(embed: embedBuilder).ConfigureAwait(false);

                OnMessageAdded(embed);

                var messageResult = await interactivity.WaitForMessageAsync(
                    x => x.ChannelId == channel.Id && x.Author.Id == user.Id).ConfigureAwait(false);

                OnMessageAdded(messageResult.Result);

                if (messageResult.Result.Content.Equals("'cancel", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                if(!int.TryParse(messageResult.Result.Content, out int inputValue))
                {
                    await TryAgain(channel, $"你打錯了，白癡").ConfigureAwait(false);
                    continue;
                }

                if (_minValue.HasValue)
                {
                    if(inputValue < _minValue.Value)
                    {
                        await TryAgain(channel, $"你輸入{inputValue}，太小了，需大於{_minValue.Value}").ConfigureAwait(false);
                        continue;
                    }
                }

                if (_maxValue.HasValue)
                {
                    if (inputValue > _maxValue.Value)
                    {
                        await TryAgain(channel, $"你輸入{inputValue}，太大了，需小於{_maxValue.Value}").ConfigureAwait(false);
                        continue;
                    }
                }

                OnValidResult(inputValue);

                return false;
            }
        }
    }
}
