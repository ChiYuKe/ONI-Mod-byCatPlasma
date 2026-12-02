using UnityEngine;

namespace CatUtilLib;

public static class UIUtils
{
    public static GameObject MakeContainer(string name, GameObject parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent.transform, false);
        return go;
    }
}