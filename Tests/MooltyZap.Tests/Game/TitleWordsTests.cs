using System.Globalization;
using MooltyZap.Core.Game;

namespace MooltyZap.Tests.Game;

public sealed class TitleWordsTests
{
    [Theory]
    [InlineData("fr-FR", "Le Voyage dans la Lune", "LE|VOYAGE|DANS|LA|LUNE")]
    [InlineData("fr-FR", "La Ruée vers l'or", "LA|RUÉE|VERS|L'|OR")]
    [InlineData("fr-FR", "La Ruée vers l’or", "LA|RUÉE|VERS|L'|OR")]
    [InlineData("fr-FR", "Qu'est-ce qu'on a fait au Bon Dieu ?", "QU'|EST|CE|QU'|ON|A|FAIT|AU|BON|DIEU")]
    [InlineData("fr-FR", "Maman, j'ai raté l'avion !", "MAMAN|J'|AI|RATÉ|L'|AVION")]
    [InlineData("fr-FR", "WALL-E", "WALL|E")]
    [InlineData("fr-FR", "S.O.S. Fantômes", "S|O|S|FANTÔMES")]
    [InlineData("fr-FR", "12 hommes en colère", "12|HOMMES|EN|COLÈRE")]
    [InlineData("it-IT", "C'era una volta il West", "C'|ERA|UNA|VOLTA|IL|WEST")]
    [InlineData("it-IT", "L'attimo fuggente", "L'|ATTIMO|FUGGENTE")]
    [InlineData("it-IT", "8½", "8½")]
    [InlineData("en-US", "Schindler's List", "SCHINDLER'S|LIST")]
    [InlineData("en-US", "Singin' in the Rain", "SINGIN|IN|THE|RAIN")]
    [InlineData("en-US", "Ocean's 11.5", "OCEAN'S|11.5")]
    [InlineData("de-DE", "Der weiße Hai", "DER|WEIßE|HAI")]
    [InlineData("es-ES", "¡Ay, Carmela!", "AY|CARMELA")]
    [InlineData("pt-BR", "À Procura da Felicidade", "À|PROCURA|DA|FELICIDADE")]
    public void Split_KeepsOnlyTheWords(string cultureName, string title, string expected) =>
        Assert.Equal(expected.Split('|'), TitleWords.Split(title, CultureInfo.GetCultureInfo(cultureName)));

    [Fact]
    public void AreSame_IgnoresTheOrderButNotTheCount()
    {
        Assert.True(TitleWords.AreSame(["LE", "KID"], ["KID", "LE"]));
        Assert.False(TitleWords.AreSame(["LE", "LE", "KID"], ["KID", "LE"]));
    }
}
