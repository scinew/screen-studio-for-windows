using Lumencast.Core.Filters;
using Xunit;

namespace Lumencast.Core.Tests;

public class OneEuroFilterTests
{
    [Fact]
    public void FirstSampleIsReturnedUnchanged()
    {
        var f = new OneEuroFilter();
        Assert.Equal(42.0, f.Filter(42.0, 0.0));
    }

    [Fact]
    public void ConstantSignalStaysConstant()
    {
        var f = new OneEuroFilter();
        for (var i = 0; i < 50; i++)
        {
            var v = f.Filter(10.0, i * 0.01);
            Assert.InRange(v, 9.99, 10.01);
        }
    }

    [Fact]
    public void NoisySignalIsAttenuated()
    {
        var f = new OneEuroFilter(minCutoff: 1.0, beta: 0.0); // pure low-pass, no adaptive term
        var rng = new Random(0);
        double inputVar = 0, outputVar = 0;
        double inputSum = 0, outputSum = 0;
        var inputs = new List<double>();
        var outputs = new List<double>();
        for (var i = 0; i < 200; i++)
        {
            var x = 5.0 + rng.NextDouble() * 2 - 1; // [4,6]
            var y = f.Filter(x, i * 0.01);
            inputs.Add(x);
            outputs.Add(y);
            inputSum += x;
            outputSum += y;
        }
        var inputMean = inputSum / inputs.Count;
        var outputMean = outputSum / outputs.Count;
        foreach (var x in inputs) inputVar += (x - inputMean) * (x - inputMean);
        foreach (var y in outputs) outputVar += (y - outputMean) * (y - outputMean);
        Assert.True(outputVar < inputVar * 0.5,
            $"Filter did not attenuate noise: input var={inputVar:F4}, output var={outputVar:F4}");
    }

    [Fact]
    public void OutOfOrderTimestampsAreIgnored()
    {
        var f = new OneEuroFilter();
        f.Filter(0.0, 0.1);
        var v = f.Filter(100.0, 0.05); // backwards
        Assert.InRange(v, -1e-6, 1e-6);
    }

    [Fact]
    public void ResetForgetsHistory()
    {
        var f = new OneEuroFilter();
        f.Filter(100.0, 0.0);
        f.Filter(200.0, 0.01);
        f.Reset();
        Assert.Equal(7.0, f.Filter(7.0, 1.0)); // first-after-reset behaves like first sample
    }
}
