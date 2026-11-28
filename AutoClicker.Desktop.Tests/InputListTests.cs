using AutoClicker.Desktop.Data;

namespace AutoClicker.Desktop.Tests;

[TestClass]
public class InputListTests
{
    [TestMethod]
    public void Add_IncreasesCount()
    {
        InputList inputList = new();

        inputList.Add(new InputData(0x41));

        Assert.AreEqual(1, inputList.Count);
        Assert.AreEqual(0x41, inputList[0].VKey);
    }

    [TestMethod]
    public void Swap_ExchangesItems()
    {
        InputList inputList = new();
        InputData first = new(0x41);
        InputData second = new(0x42);

        inputList.Add(first);
        inputList.Add(second);
        inputList.Swap(0, 1);

        Assert.AreSame(second, inputList[0]);
        Assert.AreSame(first, inputList[1]);
    }

    [TestMethod]
    public void RemoveAt_RemovesItem()
    {
        InputList inputList = new();

        inputList.Add(new InputData(0x41));
        inputList.Add(new InputData(0x42));
        inputList.RemoveAt(0);

        Assert.AreEqual(1, inputList.Count);
        Assert.AreEqual(0x42, inputList[0].VKey);
    }

    [TestMethod]
    public void Clear_RemovesAllItems()
    {
        InputList inputList = new();

        inputList.Add(new InputData(0x41));
        inputList.Add(new InputData(0x42));
        inputList.Clear();

        Assert.AreEqual(0, inputList.Count);
    }

    [TestMethod]
    public void Contains_And_IndexOf_FindItem()
    {
        InputList inputList = new();
        InputData item = new(0x41);

        inputList.Add(item);
        inputList.Add(new InputData(0x42));

        Assert.IsTrue(inputList.Contains(item));
        Assert.AreEqual(0, inputList.IndexOf(item));
    }

    [TestMethod]
    public void Insert_AddsItemAtIndex()
    {
        InputList inputList = new();

        inputList.Add(new InputData(0x42));
        inputList.Insert(0, new InputData(0x41));

        Assert.AreEqual(2, inputList.Count);
        Assert.AreEqual(0x41, inputList[0].VKey);
        Assert.AreEqual(0x42, inputList[1].VKey);
    }
}
