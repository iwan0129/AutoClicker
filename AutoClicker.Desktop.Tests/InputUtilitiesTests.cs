using AutoClicker.Desktop.Data;
using AutoClicker.Desktop.Utilities;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class InputUtilitiesTests
{
    [TestMethod]
    public void ParseToInputData_LowercaseLetter_ProducesUppercaseVKey()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("a");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual(0x41, inputs[0].VKey);
    }

    [TestMethod]
    public void ParseToInputData_UppercaseLetter_ProducesShiftAndLetter()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("A");

        Assert.AreEqual(2, inputs.Length);
        Assert.AreEqual(SpecialKeys.VK_SHIFT, inputs[0].VKey);
        Assert.AreEqual(0x41, inputs[1].VKey);
    }

    [TestMethod]
    public void ParseToInputData_Digit_ProducesDigit()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("5");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual(0x35, inputs[0].VKey);
    }

    [TestMethod]
    public void ParseToInputData_Newline_ProducesReturn()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("a\nb");

        Assert.AreEqual(3, inputs.Length);
        Assert.AreEqual(SpecialKeys.VK_RETURN, inputs[1].VKey);
    }

    [TestMethod]
    public void ParseToInputData_CarriageReturn_IsSkipped()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("a\r\nb");

        Assert.AreEqual(3, inputs.Length);
    }

    [TestMethod]
    public void ParseToInputData_Space_ProducesSpaceKey()
    {
        InputData[] inputs = InputUtilities.ParseToInputData(" ");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual(SpecialKeys.VK_SPACE, inputs[0].VKey);
    }

    [DataTestMethod]
    [DataRow(";", SpecialKeys.VK_OEM_1)]
    [DataRow(".", SpecialKeys.VK_OEM_PERIOD)]
    [DataRow("-", SpecialKeys.VK_OEM_MINUS)]
    public void ParseToInputData_MappedPunctuation_ProducesMappedVKey(string text, int expectedVKey)
    {
        InputData[] inputs = InputUtilities.ParseToInputData(text);

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual(expectedVKey, inputs[0].VKey);
    }

    [TestMethod]
    public void ParseToInputData_UnmappedChar_ProducesUnicodeInput()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("!");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual('!', inputs[0].UnicodeChar);
    }

    [TestMethod]
    public void ParseToInputData_CyrillicChar_ProducesUnicodeInput()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("а");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual('а', inputs[0].UnicodeChar);
        Assert.AreEqual(DataType.Keyboard, inputs[0].Type);
    }

    [TestMethod]
    public void ParseToInputData_CyrillicWord_ProducesMultipleUnicodeInputs()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("Здравей");

        Assert.AreEqual(7, inputs.Length);
        Assert.AreEqual('З', inputs[0].UnicodeChar);
        Assert.AreEqual('д', inputs[1].UnicodeChar);
        Assert.AreEqual('р', inputs[2].UnicodeChar);
    }

    [TestMethod]
    public void ParseToInputData_MixedAsciiAndCyrillic_ProducesCorrectInputs()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("aб");

        Assert.AreEqual(2, inputs.Length);
        Assert.AreEqual(0x41, inputs[0].VKey);
        Assert.AreEqual('б', inputs[1].UnicodeChar);
    }

    [TestMethod]
    public void ParseToInputData_CombiningMark_IsPreserved()
    {
        // 'e' + U+0301 (combining acute accent) — the decomposed form of 'é'.
        InputData[] inputs = InputUtilities.ParseToInputData("e" + (char)0x0301);

        Assert.AreEqual(2, inputs.Length);
        Assert.AreEqual(0x45, inputs[0].VKey);
        Assert.AreEqual((char)0x0301, inputs[1].UnicodeChar);
    }

    [TestMethod]
    public void ParseToInputData_SurrogatePair_IsPreserved()
    {
        // U+1F600 (grinning face) is a UTF-16 surrogate pair: D83D DE00.
        InputData[] inputs = InputUtilities.ParseToInputData("\U0001F600");

        Assert.AreEqual(2, inputs.Length);
        Assert.AreEqual((char)0xD83D, inputs[0].UnicodeChar);
        Assert.AreEqual((char)0xDE00, inputs[1].UnicodeChar);
    }
}
