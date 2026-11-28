using AutoClicker.Desktop.Data;
using AutoClicker.Desktop.Utilities;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class InputUtilitiesTests
{
    [TestMethod]
    public void ParseToInputData_LowercaseLetter_ProducesShiftAndUppercase()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("a");

        Assert.AreEqual(2, inputs.Length);
        Assert.AreEqual(SpecialKeys.VK_SHIFT, inputs[0].VKey);
        Assert.AreEqual(0x41, inputs[1].VKey);
    }

    [TestMethod]
    public void ParseToInputData_UppercaseLetter_ProducesLetterOnly()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("A");

        Assert.AreEqual(1, inputs.Length);
        Assert.AreEqual(0x41, inputs[0].VKey);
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

        Assert.AreEqual(5, inputs.Length);
        Assert.AreEqual(SpecialKeys.VK_RETURN, inputs[2].VKey);
    }

    [TestMethod]
    public void ParseToInputData_CarriageReturn_IsSkipped()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("a\r\nb");

        Assert.AreEqual(5, inputs.Length);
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
    public void ParseToInputData_UnmappedChar_IsSkipped()
    {
        InputData[] inputs = InputUtilities.ParseToInputData("!");

        Assert.AreEqual(0, inputs.Length);
    }
}
