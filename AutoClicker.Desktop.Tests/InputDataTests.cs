using AutoClicker.Desktop.Data;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class InputDataTests
{
    [TestMethod]
    public void Ctor_LetterKey_CreatesKeyboardInput()
    {
        InputData inputData = new(0x41);

        Assert.AreEqual(0x41, inputData.VKey);
        Assert.AreEqual("A", inputData.Name);
        Assert.AreEqual(DataType.Keyboard, inputData.Type);
        Assert.AreEqual(2, inputData.Inputs.Length);
        Assert.AreEqual(Input.Keyboard, inputData.Inputs[0].Type);
        Assert.AreEqual(0u, inputData.Inputs[0].Data.Keyboard.Flags);
        Assert.AreEqual(KeyEventFlags.KeyUp, inputData.Inputs[1].Data.Keyboard.Flags);
        Assert.IsFalse(inputData.IsSpecialKey());
    }

    [TestMethod]
    public void Ctor_SpecialKey_CreatesNamedKeyboardInput()
    {
        InputData inputData = new(SpecialKeys.VK_SHIFT);

        Assert.AreEqual("{SHIFT}", inputData.Name);
        Assert.IsTrue(inputData.IsSpecialKey());
    }

    [TestMethod]
    public void Ctor_LeftMouseButton_CreatesMouseInput()
    {
        InputData inputData = new(SpecialKeys.VK_LMB);

        Assert.AreEqual("{LEFT MOUSE}", inputData.Name);
        Assert.AreEqual(DataType.Mouse, inputData.Type);
        Assert.AreEqual(2, inputData.Inputs.Length);
        Assert.AreEqual(Input.Mouse, inputData.Inputs[0].Type);
        Assert.AreEqual(MouseEventFlags.LeftDown, inputData.Inputs[0].Data.Mouse.Flags);
        Assert.AreEqual(MouseEventFlags.LeftUp, inputData.Inputs[1].Data.Mouse.Flags);
        Assert.IsFalse(inputData.IsSpecialKey());
    }

    [DataTestMethod]
    [DataRow(SpecialKeys.VK_MMB, MouseEventFlags.MiddleDown, MouseEventFlags.MiddleUp)]
    [DataRow(SpecialKeys.VK_RMB, MouseEventFlags.RightDown, MouseEventFlags.RightUp)]
    public void Ctor_MouseButton_CreatesMatchingFlags(int vKey, uint downFlags, uint upFlags)
    {
        InputData inputData = new(vKey);

        Assert.AreEqual(downFlags, inputData.Inputs[0].Data.Mouse.Flags);
        Assert.AreEqual(upFlags, inputData.Inputs[1].Data.Mouse.Flags);
    }
}
