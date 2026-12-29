using Uca.Core;

namespace Uca.Core.Tests;

public class PasteCheckTests
{
    [Fact]
    public void TextWrittenInTheBackgroundIsComparedLineBreaksAside()
    {
        // Notepad's RichEdit reads back \r for the \n written through the Value pattern.
        Assert.True(PasteCheck.SameText("one\rtwo", "one\ntwo"));
        Assert.True(PasteCheck.SameText("one\r\ntwo", "one\ntwo"));
        Assert.True(PasteCheck.SameText(null, ""));
        Assert.False(PasteCheck.SameText("one two", "one\ntwo"));
    }

    [Fact]
    public void APasteIsRetriedOnlyWhenTheFieldDidNotChangeAtAll()
    {
        // A tab created a moment ago took no Ctrl+V: nothing changed, a second paste cannot double the text.
        Assert.True(PasteCheck.Unchanged("", null, "", null));
        Assert.True(PasteCheck.Unchanged(null, "draft", "", "draft"));
        // Qt rewrote the text (the tail check misses it), but the field changed: it landed, never pasted again.
        Assert.False(PasteCheck.Unchanged("", null, "Привет" + (char)0x2029 + "мир", null));
        Assert.False(PasteCheck.Unchanged("old", "old", "old", "old new"));
    }

    [Theory]
    [InlineData("Привет из UCA! Hello 123\nВторая строка.", "Привет из UCA! Hello 123\u2029Вторая\u00A0строка.")] // Qt paragraph, NBSP
    [InlineData("ok 👍 see you", "ok 👍\uFE0F see you")]                       // a variation selector added
    [InlineData("done ✔\uFE0F thanks", "done ✔ thanks")]                            // and dropped
    [InlineData("line one\r\nline two", "line one\nline two")]
    [InlineData("Café crème brûlée", "Cafe\u0301 cre\u0300me bru\u0302le\u0301e")] // decomposed accents
    [InlineData("see :) you", "see 🙂 you")]                                      // an app's own emoji for a smiley
    public void RewrittenTextStillCountsAsLanded(string pasted, string readBack)
    {
        var tail = PasteCheck.Tail(pasted);
        Assert.NotNull(tail);
        Assert.True(PasteCheck.Landed(tail!, readBack), $"{tail} in {readBack}");
    }

    [Fact]
    public void TheOldContentAloneIsNotTheNewText()
    {
        var tail = PasteCheck.Tail("a brand new message for Alice")!;
        Assert.False(PasteCheck.Landed(tail, "an older draft"));
        Assert.False(PasteCheck.Landed(tail, null));
        Assert.True(PasteCheck.Landed(tail, "an older draft a brand new message for Alice"));
    }

    [Fact]
    public void ADraftAlreadyHoldingTheTextIsCountedNotTrusted()
    {
        // A retried paste or a kept draft: the tail is there before Ctrl+V, so only one more occurrence means it landed.
        var tail = PasteCheck.Tail("see you at 5 pm")!;
        Assert.Equal(1, PasteCheck.Count(tail, "draft: see you at 5 pm"));
        Assert.Equal(2, PasteCheck.Count(tail, "draft: see you at 5 pm see you at 5 pm"));
        Assert.Equal(0, PasteCheck.Count(tail, null));
    }

    [Fact]
    public void TooFewLettersMeansNoReadBack()
    {
        Assert.Null(PasteCheck.Tail("🙂 !!"));
        Assert.Equal("abcdefghijklmnop", PasteCheck.Tail("xyz abcdefgh ijklmnop"));
    }
}
