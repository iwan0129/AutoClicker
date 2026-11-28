using System.Threading;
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
    [TestMethod]
    public async Task Logger_RaisesEvent_ForPressedKey()
    {
        const int pressedKey = 65; // 'A'
        using var fired = new ManualResetEventSlim(false);
        int receivedKey = -1;
        KeyState receivedState = KeyState.None;

        var logger = new KeyLogger(key => key == pressedKey ? (short)1 : (short)0);
        logger.OnKeyPressEvent += (_, vKey, keyState) =>
        {
            receivedKey = vKey;
            receivedState = keyState;
            fired.Set();
        };

        logger.Start();
        bool raised = fired.Wait(TimeSpan.FromSeconds(5));
        await logger.StopAsync();

        Assert.IsTrue(raised, "OnKeyPressEvent did not fire within the timeout");
        Assert.AreEqual(pressedKey, receivedKey);
        Assert.AreEqual(KeyState.Pressed, receivedState);
    }

    [TestMethod]
    public async Task Logger_SwallowsSubscriberException()
    {
        const int pressedKey = 65; // 'A'
        using var firstFired = new ManualResetEventSlim(false);
        using var secondFired = new ManualResetEventSlim(false);

        // Time-based provider: key is down [0, 80ms), up [80, 160ms), down again [160ms, ∞).
        // Edge detection produces two separate presses.
        long start = Environment.TickCount64;
        Func<int, short> provider = key =>
        {
            if (key != pressedKey)
            {
                return 0;
            }

            long elapsed = Environment.TickCount64 - start;
            bool down = elapsed < 80 || elapsed >= 160;
            return down ? (short)1 : (short)0;
        };

        var logger = new KeyLogger(provider);
        logger.OnKeyPressEvent += (_, _, _) =>
        {
            if (!firstFired.IsSet)
            {
                firstFired.Set();
                throw new InvalidOperationException("simulated subscriber failure");
            }

            secondFired.Set();
        };

        logger.Start();
        bool first = firstFired.Wait(TimeSpan.FromSeconds(5));
        bool second = secondFired.Wait(TimeSpan.FromSeconds(5));
        await logger.StopAsync();

        Assert.IsTrue(first, "First OnKeyPressEvent did not fire within the timeout");
        Assert.IsTrue(second, "Logger thread stopped after a subscriber exception");
    }
}
