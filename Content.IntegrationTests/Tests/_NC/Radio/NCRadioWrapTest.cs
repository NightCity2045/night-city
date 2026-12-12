// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Globalization;
using Content.IntegrationTests.Fixtures;
using Robust.Shared.Localization;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._NC.Radio;

[TestFixture]
[NonParallelizable]
public sealed class NCRadioWrapTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    /// <summary>
    /// The radio line is built for each listener in their language with only the arguments RadioSystem passes: a
    /// string that asks for anything else (a language label, a message colour) breaks its markup and the line never
    /// shows in the chat.
    /// </summary>
    [TestCase("en-US")]
    [TestCase("ru-RU")]
    public async Task RadioWrapBuildsValidMarkup(string culture)
    {
        var loc = Server.ResolveDependency<ILocalizationManager>();
        await Server.WaitAssertion(() =>
        {
            var previous = loc.DefaultCulture;
            loc.DefaultCulture = CultureInfo.GetCultureInfo(culture);
            try
            {
                foreach (var id in new[] { "chat-radio-message-wrap", "chat-radio-message-wrap-bold" })
                {
                    var wrapped = loc.GetString(id,
                        ("color", Robust.Shared.Maths.Color.Green),
                        ("fontType", "Default"),
                        ("fontSize", 12),
                        ("verb", "says"),
                        ("channel", "\\[City\\]"),
                        ("name", "Martin Howard"),
                        ("message", "Hello city"));

                    Assert.That(wrapped, Does.Not.Contain("{$"), $"{culture}/{id} asks for an argument the code does not pass.");
                    Assert.That(wrapped, Does.Contain("Hello city"));
                    Assert.That(wrapped, Does.Contain("Martin Howard"));
                    Assert.That(FormattedMessage.TryFromMarkup(wrapped, out _), Is.True,
                        $"{culture}/{id} is not valid markup: {wrapped}");
                }
            }
            finally
            {
                loc.DefaultCulture = previous;
            }
        });
    }
}
