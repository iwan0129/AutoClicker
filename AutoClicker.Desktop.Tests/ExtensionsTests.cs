using System.Windows.Input;
using AutoClicker.Desktop.Tools;
using AutoClicker.Desktop.Utilities;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class ExtensionsTests
{
    [DataTestMethod]
    [DataRow(Key.A, 'a')]
    [DataRow(Key.Z, 'z')]
    [DataRow(Key.D0, '0')]
    [DataRow(Key.D9, '9')]
    [DataRow(Key.F1, '\0')]
    [DataRow(Key.Space, '\0')]
    public void ToChar_ReturnsExpected(Key key, char expected)
    {
        Assert.AreEqual(expected, key.ToChar());
    }

    [DataTestMethod]
    [DataRow(5, true)]
    [DataRow(6, false)]
    public void EqualsOneOf_ReturnsExpected(int value, bool expected)
    {
        Assert.AreEqual(expected, value.EqualsOneOf(1, 5, 10));
    }
}

[TestClass]
public class KeyLoggerTests
{
    [DataTestMethod]
    [DataRow((short)1, true, KeyState.Pressed)]
    [DataRow(unchecked((short)0x8000), true, KeyState.Held)]
    [DataRow(unchecked((short)0x8001), true, KeyState.Pressed)]
    [DataRow((short)0, false, KeyState.None)]
    [DataRow((short)2, false, KeyState.None)]
    public void TryDecodeState_ReturnsExpected(short state, bool expectedResult, KeyState expectedKeyState)
    {
        Assert.AreEqual(expectedResult, KeyLogger.TryDecodeState(state, out KeyState keyState));
        Assert.AreEqual(expectedKeyState, keyState);
    }
}
