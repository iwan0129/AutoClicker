using AutoClicker.Desktop.Data;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class SpecialKeysTests
{
    [DataTestMethod]
    [DataRow(SpecialKeys.VK_LMB, true)]
    [DataRow(SpecialKeys.VK_MMB, true)]
    [DataRow(SpecialKeys.VK_RMB, true)]
    [DataRow(0x41, false)]
    public void IsMouseButton_ReturnsExpected(int vKey, bool expected)
    {
        Assert.AreEqual(expected, SpecialKeys.IsMouseButton(vKey));
    }

    [DataTestMethod]
    [DataRow(SpecialKeys.VK_F1, true)]
    [DataRow(SpecialKeys.VK_RETURN, true)]
    [DataRow(0x41, false)]
    public void IsSpecialKey_ReturnsExpected(int vKey, bool expected)
    {
        Assert.AreEqual(expected, SpecialKeys.IsSpecialKey(vKey));
    }

    [DataTestMethod]
    [DataRow(SpecialKeys.VK_F1, "F1")]
    [DataRow(SpecialKeys.VK_OEM_PERIOD, ".")]
    [DataRow(SpecialKeys.VK_OEM_MINUS, "-")]
    [DataRow(SpecialKeys.VK_LMB, "{LEFT MOUSE}")]
    public void TryGetFormattedKey_KnownKey_ReturnsFormattedKey(int vKey, string expected)
    {
        Assert.IsTrue(SpecialKeys.TryGetFormattedKey(vKey, out string formattedKey));
        Assert.AreEqual(expected, formattedKey);
    }

    [TestMethod]
    public void TryGetFormattedKey_UnknownKey_ReturnsFalse()
    {
        Assert.IsFalse(SpecialKeys.TryGetFormattedKey(0x41, out string formattedKey));
        Assert.IsNull(formattedKey);
    }

    [DataTestMethod]
    [DataRow(';', SpecialKeys.VK_OEM_1)]
    [DataRow('.', SpecialKeys.VK_OEM_PERIOD)]
    [DataRow('-', SpecialKeys.VK_OEM_MINUS)]
    [DataRow('+', SpecialKeys.VK_OEM_PLUS)]
    public void TryGetVKeyForChar_MappedChar_ReturnsVKey(char c, int expectedVKey)
    {
        Assert.IsTrue(SpecialKeys.TryGetVKeyForChar(c, out int vKey));
        Assert.AreEqual(expectedVKey, vKey);
    }

    [TestMethod]
    public void TryGetVKeyForChar_UnmappedChar_ReturnsFalse()
    {
        Assert.IsFalse(SpecialKeys.TryGetVKeyForChar('A', out _));
        Assert.IsFalse(SpecialKeys.TryGetVKeyForChar('!', out _));
    }
}
