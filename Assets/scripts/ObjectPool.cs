using System;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;


[AddComponentMenu("Gameplay/ObjectPool")]
public class ObjectPool : MonoBehaviour
{
    #region member
    [Serializable]
    public class ObjectPoolEntry
    {
        [SerializeField]
        public SceneObject Prefab;

        [SerializeField]
        public int Count;
    }
    #endregion
    [SerializeField] ObjectPoolEntry[] Entries;

    [HideInInspector]
    public GameObject containerObject;

    public static ObjectPool instance;

    // Queue: mismo orden que antes (sale el más viejo) pero sin mover toda la lista en cada Get.
    private Dictionary<string, Queue<SceneObject>> pool = new Dictionary<string, Queue<SceneObject>>();

    public PixelsPool pixelsPool;
    public BossesPool bossesPool;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        pixelsPool = GetComponent<PixelsPool>();
        DontDestroyOnLoad(this);

        containerObject = new GameObject("ObjectPool");
       // Scene = new GameObject("Scene");

        pixelsPool.Init(containerObject.transform, containerObject.transform);

        DontDestroyOnLoad(containerObject);
       // DontDestroyOnLoad(Scene);

        pool = new Dictionary<string, Queue<SceneObject>>();

        foreach (ObjectPoolEntry poe in Entries)
        {
            for (int a = 0; a < poe.Count; a++)
            {
                if (pool.ContainsKey(poe.Prefab.name) == false)
                {
                    pool.Add(poe.Prefab.name, new Queue<SceneObject>());
                }
                SceneObject so = CreateSceneObject(poe.Prefab);
                pool[so.name].Enqueue(so);
            }
        }
    }
    SceneObject CreateSceneObject(SceneObject so)
    {
        SceneObject instance = Instantiate(so) as SceneObject;        
        instance.name = so.name;
        instance.transform.SetParent(containerObject.transform);
        instance.gameObject.SetActive(false);
        
        return instance;
    }

    public SceneObject GetObjectForType(string instanceName, bool onlyPooled)
    {
        if (pool.TryGetValue(instanceName, out Queue<SceneObject> queue))
        {
            if (queue.Count > 0)
            {
                return queue.Dequeue();
            }
            else
            {
              //  Debug.Log("_____________ agrega al pool : " + instanceName);
                foreach (ObjectPoolEntry poe in Entries)
                {
                    if (poe.Prefab.name == instanceName)
                    {
                        SceneObject so = CreateSceneObject(poe.Prefab);
                        so.Init();
                        return so;
                    }
                }
            }
            return null;
        }
        else
        {
            Debug.LogError(" no existe: " + instanceName);
            return null;
        }
    }

    public void PoolObject(SceneObject obj)
    {
        if (obj.broken)
        {
            Destroy(obj.gameObject);
            return;
        }
        else if (pool.TryGetValue(obj.name, out Queue<SceneObject> queue))
        {
            obj.transform.SetParent(containerObject.transform);
            obj.gameObject.SetActive(false);
            queue.Enqueue(obj);
        }
        else
            Destroy(obj.gameObject);
    }
    //public void PoolSceneObjectsInScene()
    //{
    //    foreach(SceneObject so in Scene.GetComponentsInChildren<SceneObject>())
    //        so.Pool();
    //    Utils.RemoveAllChildsIn(Scene.transform);
    //}
}