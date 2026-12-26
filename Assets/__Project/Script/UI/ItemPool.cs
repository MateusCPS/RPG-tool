using System.Collections.Generic;
using UnityEngine;

public class ItemPool<T> where T : Component
{
    readonly T template;
    readonly List<T> items = new List<T>();

    public ItemPool(T template) => this.template = template;

    public int Count { get; private set; }
    public T this[int index] => items[index];

    public void SetCount(int count)
    {
        while (items.Count < count) items.Add(Object.Instantiate(template, template.transform.parent));
        for (int i = 0; i < items.Count; i++) items[i].gameObject.SetActive(i < count);
        Count = count;
    }
}
