#region

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#endregion

namespace CatUtilLib;

public static class RandomUtils
{
    public static KRandom GenRandomSource(GameObject gameObject)
    {
        return new(
            SaveLoader.Instance.clusterDetailSave.globalWorldSeed
                + (int)gameObject.transform.GetPosition().x
                + (int)gameObject.transform.GetPosition().y
        );
    }

    public static KRandom GenRandomSource(int seed)
    {
        return new(seed);
    }

    private static bool AreYouNull() =>
        SaveLoader.Instance == null || SaveLoader.Instance.clusterDetailSave == null;

    private static bool AreYouRidiculous(float min, float max) => min >= max;

    private static bool AreYouRidiculous(int min, int max) => min >= max;

    public static float[] RollFloats(GameObject gameObject, float min, float max, int count)
    {
        float[] result = Enumerable.Repeat(-1f, count).ToArray();
        if (AreYouNull() || AreYouRidiculous(min, max))
            return result;

        KRandom randomSource = GenRandomSource(gameObject);

        for (int i = 0; i < count; i++)
            result[i] = (float)(randomSource.NextDouble() * (max - min)) + min;
        return result;
    }

    public static float RollFloat(GameObject gameObject, float min = 0f, float max = 1f)
    {
        return RollFloats(gameObject, min, max, 1)[0];
    }

    public static float[] RollFloats(int seed, float min, float max, int count)
    {
        float[] result = Enumerable.Repeat(-1f, count).ToArray();
        if (AreYouNull() || AreYouRidiculous(min, max))
            return result;

        KRandom randomSource = GenRandomSource(seed);

        for (int i = 0; i < count; i++)
            result[i] = (float)(randomSource.NextDouble() * (max - min)) + min;
        return result;
    }

    public static float RollFloat(int seed, float min = 0f, float max = 1f)
    {
        return RollFloats(seed, min, max, 1)[0];
    }

    public static int[] RollInts(GameObject gameObject, int min, int max, int count)
    {
        int[] result = Enumerable.Repeat(-1, count).ToArray();
        if (AreYouNull() || AreYouRidiculous(min, max))
            return result;

        KRandom randomSource = GenRandomSource(gameObject);

        for (int i = 0; i < count; i++)
            result[i] = randomSource.Next(min, max);
        return result;
    }

    public static int RollInt(GameObject gameObject, int min, int max)
    {
        return RollInts(gameObject, min, max, 1)[0];
    }

    public static (T, int) RollPrefixSum<T>(
        List<T> list,
        Dictionary<T, float> dict,
        float randomResult
    )
    {
        foreach (T t in list)
        {
            if (dict.GetValueOrDefault(t) < randomResult)
                continue;

            return (t, list.IndexOf(t));
        }

        return (list[^1], list.Count - 1);
    }

    public static float[] RollRealFloats(float min, float max, int count)
    {
        float[] result = Enumerable.Repeat(-1f, count).ToArray();
        if (AreYouRidiculous(min, max))
            return result;

        for (int i = 0; i < count; i++)
        {
            result[i] = Random.Range(min, max);
        }

        return result;
    }

    public static float RollRealFloat(float min, float max)
    {
        return RollRealFloats(min, max, 1)[0];
    }

    public static int[] RollRealInts(int min, int max, int count)
    {
        int[] result = Enumerable.Repeat(-1, count).ToArray();
        if (AreYouRidiculous(min, max))
            return result;

        for (int i = 0; i < count; i++)
        {
            result[i] = Random.Range(min, max);
        }

        return result;
    }

    public static float RollRealInt(int min, int max)
    {
        return RollRealInts(min, max, 1)[0];
    }

    /// <param name="t">原始随机 roll，范围 [0,1]</param>
    /// <param name="min">区间下界</param>
    /// <param name="max">区间上界</param>
    /// <param name="dataPct">有多少比例的数据落在中心范围内，0-100，默认 80</param>
    /// <param name="spreadPct">上述数据落在中值附近 ±多少% 范围内，0-50，默认 18.3</param>
    public static float Resample(
        float t,
        float min,
        float max,
        float dataPct = 80f,
        float spreadPct = 18.3f
    )
    {
        float p = Mathf.Clamp(dataPct, 0.1f, 99.9f) / 100f;
        float s = Mathf.Clamp(spreadPct, 0.1f, 49.9f);
        float k = Mathf.Log((1f + p) / (1f - p)) * 50f / s;
        float eps = 1f / (1f + Mathf.Exp(k)); // sigmoid(-k)，随 k 联动
        float t2 = t * (1f - eps * 2f) + eps;

        return (-Mathf.Log(1f / t2 - 1f) + k) / (k * 2f) * (max - min) + min;
    }
}
