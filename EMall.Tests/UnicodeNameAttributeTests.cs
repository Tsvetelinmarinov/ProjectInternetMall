using EMall.Data.Validation;
using static EMall.Data.EntityModels.Common.DbConstants.Validation;

namespace EMall.Tests;

[TestFixture]
public class UnicodeNameAttributeTests
{
    [TestCase("Anna")]
    [TestCase("Иван")]
    [TestCase("O'Sean")]
    [TestCase("Martin-Lucas")]
    [TestCase("Maria del Carmen")]
    [TestCase("Иван Петров")]
    public void IsValid_AcceptsUnicodeAndCompoundNames(string name)
    {
        var validator = new UnicodeNameAttribute(ApplicationUserFirstNameRegExValidator);

        Assert.That(validator.IsValid(name), Is.True);
    }

    [TestCase("anna")]
    [TestCase(" Иван")]
    [TestCase("Иван ")]
    [TestCase("Иван  Петров")]
    [TestCase("Иван123")]
    public void IsValid_RejectsInvalidNames(string name)
    {
        var validator = new UnicodeNameAttribute(ApplicationUserFirstNameRegExValidator);

        Assert.That(validator.IsValid(name), Is.False);
    }
}
