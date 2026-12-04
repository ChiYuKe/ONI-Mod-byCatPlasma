#region

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;

#endregion

namespace CatUtilLib;

public static class MathUtils
{
    public static float Sum(params ReadOnlySpan<float> data)
    {
        float sum = 0;
        foreach (float num in data)
            sum += num;
        return sum;
    }

    public static float Sum(List<float> data)
    {
        float sum = 0;
        foreach (float num in data)
            sum += num;
        return sum;
    }

    public static float Mul(params ReadOnlySpan<float> data)
    {
        float mul = 1;
        foreach (float num in data)
            mul *= num;
        return mul;
    }

    public static float Mul(List<float> data)
    {
        float mul = 1;
        foreach (float num in data)
            mul *= num;
        return mul;
    }

    public static float Reciprocal(float num) => num == 0 ? float.PositiveInfinity : 1 / num;

    public static float ArithmeticAverage(params ReadOnlySpan<float> data)
    {
        float avg = Sum(data);
        return avg / data.Length;
    }

    public static float ArithmeticAverage(params List<float> data)
    {
        float avg = Sum(data);
        return avg / data.Count;
    }

    public static float WeightedAverage(params ReadOnlySpan<(float data, float weight)> data)
    {
        List<float> weightedArr = new(),
            weightArr = new();
        foreach (var (num, weight) in data)
        {
            weightedArr.Add(num * weight);
            weightArr.Add(weight);
        }
        return Sum(weightedArr) / Sum(weightArr);
    }

    public static float WeightedAverage(Dictionary<float, float> data)
    {
        List<float> weightedData = data.Select(pair => pair.Key * pair.Value).ToList(),
            weights = data.Select(pair => pair.Value).ToList();
        return Sum(weightedData) / Sum(weights);
    }

    public static float HarmonicAverage(params Span<float> data)
    {
        foreach (ref float num in data)
            num = Reciprocal(num);
        return data.Length / Sum(data);
    }

    public static float HarmonicAverage(params List<float> data)
    {
        foreach (ref float num in CollectionsMarshal.AsSpan(data))
            num = Reciprocal(num);
        return data.Count / Sum(data);
    }

    public static float GeometricAverage(params Span<float> data)
    {
        int negativeCount = 0;
        foreach (ref float num in data)
        {
            if (num == 0)
                return 0;
            if (num < 0)
                negativeCount++;
            num = Mathf.Log(Mathf.Abs(num));
        }

        return (negativeCount % 2 == 1 ? -1 : 1) * Mathf.Exp(Reciprocal(data.Length) * Sum(data));
    }

    public static float Square(float num) => num * num;

    public static float Cube(float num) => num * num * num;
}
