using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class SceneObjectsBehavior : MonoBehaviour
{

    AreaSceneObjectManager areaSceneObjectManager;
    SceneObjectsManager manager;
    public ArrayList unused = new ArrayList();
    [SerializeField] SceneObject Catapulta;
    [SerializeField] SceneObject Star;
    [SerializeField] SceneObject Water;
    [SerializeField] SceneObject Lava;
    [SerializeField] SceneObject Boss1;

    [SerializeField] SceneObject BossCreator;
    [SerializeField] SceneObject BossSpace1;
    [SerializeField] SceneObject BossCalecitas1;
    [SerializeField] SceneObject BossPacmans;
    [SerializeField] SceneObject BossGalaga;
    [SerializeField] SceneObject Starting;
    [SerializeField] SceneObject Ending;
    [SerializeField] SceneObject FloorSlider;
    [SerializeField] SceneObject FloorSurface;
    [SerializeField] SceneObject house1;
    [SerializeField] SceneObject house2;
    [SerializeField] SceneObject house3;
    [SerializeField] SceneObject house4;
    [SerializeField] SceneObject PisoPinche;
    [SerializeField] SceneObject rampa;
    [SerializeField] SceneObject rampaHuge;
    [SerializeField] SceneObject rampaSmall;
    [SerializeField] SceneObject bomb1;
    [SerializeField] SceneObject Laser;
    [SerializeField] SceneObject Container;
    [SerializeField] SceneObject enemyGhost;
    [SerializeField] SceneObject cilindro;
    [SerializeField] SceneObject cilindroBig;

    [SerializeField] SceneObject Fish;
    [SerializeField] SceneObject borde1;

    [SerializeField] SceneObject fences;

    [SerializeField] SceneObject tunel1;
    [SerializeField] SceneObject tunel2;
    [SerializeField] SceneObject jumper;

    [SerializeField] SceneObject cruz;
    [SerializeField] SceneObject CruzGrande;
    [SerializeField] SceneObject rueda1;
    [SerializeField] SceneObject helice1;
    [SerializeField] SceneObject levelSignal;
    [SerializeField] SceneObject streetFloor;
    [SerializeField] SceneObject streetFloorSmall;
    [SerializeField] SceneObject pisoRotatorio;
    [SerializeField] SceneObject wallBig;
    [SerializeField] SceneObject wallMedium;
    [SerializeField] SceneObject wallSmall;
    [SerializeField] SceneObject wallSuperSmall;
    [SerializeField] SceneObject sombrilla;
    [SerializeField] SceneObject GrabbableItem;

    public Game game;
    private ObjectPool Pool;

    // ---- Spawn repartido en varios frames ----
    // Antes cada área (hasta ~400 objetos) se creaba entera en un solo frame y producía tirones.
    // Ahora las áreas se encolan y se procesan en orden, con un presupuesto de tiempo por frame.
    // Si un área pendiente queda cerca del jugador se crea entera en el acto, así nunca falta piso.
    class SpawnJob
    {
        public AreaData areaData;
        public float z_length;
        public float areaStartZ;
        public int index;
    }
    readonly Queue<SpawnJob> pendingJobs = new Queue<SpawnJob>();
    readonly System.Diagnostics.Stopwatch spawnStopwatch = new System.Diagnostics.Stopwatch();

    [Tooltip("Milisegundos por frame para crear objetos de áreas pendientes")]
    [SerializeField] float spawnBudgetMs = 2.5f;
    [Tooltip("Si el inicio de un área pendiente está a menos de esta distancia del jugador, se crea entera ya")]
    [SerializeField] float forceSpawnDistance = 100f;

    private void Awake()
    {
        areaSceneObjectManager = GetComponent<AreaSceneObjectManager>();
        manager = GetComponent<SceneObjectsManager>();
        Pool = Data.Instance.sceneObjectsPool;
        Events.OnResetLevel += OnResetLevel;
    }
    private void OnDestroy()
    {
        Events.OnResetLevel -= OnResetLevel;
    }
    void OnResetLevel()
    {
        // Se va a cargar otra escena: lo que no se creó no se crea (si no, quedarían objetos fuera del pool).
        pendingJobs.Clear();
    }
    public void AddSceneObjects(AreaData areaData, float z_length)
    {
        if (areaData == null || areaData.data == null)
            return;
        SpawnJob job = new SpawnJob();
        job.areaData = areaData;
        job.z_length = z_length;
        // z_length es el centro del área; uso el largo entero como margen extra.
        job.areaStartZ = z_length - areaData.z_length;
        job.index = 0;
        pendingJobs.Enqueue(job);

        // Si es urgente (p.ej. el área inicial) se crea ya, igual que antes.
        FlushUrgentJobs();
    }
    float GetPlayerDistance(out bool known)
    {
        Game g = Game.Instance;
        if (g != null && g.level != null && g.level.charactersManager != null)
        {
            known = true;
            return g.level.charactersManager.getDistance();
        }
        known = false;
        return 0;
    }
    bool processing; // evita reentrar si algún evento disparado al crear un objeto agrega otra área
    void FlushUrgentJobs()
    {
        if (processing)
            return;
        processing = true;
        try { FlushUrgentJobsInternal(); }
        finally { processing = false; }
    }
    void FlushUrgentJobsInternal()
    {
        bool known;
        float distance = GetPlayerDistance(out known);
        while (pendingJobs.Count > 0)
        {
            SpawnJob job = pendingJobs.Peek();
            // Si no sabemos dónde está el jugador, mejor crear todo (comportamiento original).
            if (known && job.areaStartZ - distance >= forceSpawnDistance)
                break;
            ProcessJob(job, -1);
        }
    }
    private void Update()
    {
        if (pendingJobs.Count == 0 || processing)
            return;

        FlushUrgentJobs();

        processing = true;
        try
        {
            spawnStopwatch.Restart();
            double budget = spawnBudgetMs;
            while (pendingJobs.Count > 0)
            {
                ProcessJob(pendingJobs.Peek(), budget);
                if (spawnStopwatch.Elapsed.TotalMilliseconds >= budget)
                    break;
            }
        }
        finally { processing = false; }
    }
    // Procesa objetos del job en orden. budgetMs < 0 = sin límite (lo termina entero).
    void ProcessJob(SpawnJob job, double budgetMs)
    {
        List<AreaSceneObjectData> list = job.areaData.data;
        while (job.index < list.Count)
        {
            AreaSceneObjectData go = list[job.index];
            job.index++;
            AddSingleSO(go, job.areaData, job.z_length);
            if (budgetMs >= 0 && spawnStopwatch.Elapsed.TotalMilliseconds >= budgetMs)
                break;
        }
        if (job.index >= list.Count && pendingJobs.Count > 0 && pendingJobs.Peek() == job)
            pendingJobs.Dequeue();
    }
    void AddSingleSO(AreaSceneObjectData go, AreaData areaData, float z_length)
    {
        {
            SceneObject sceneObject = null;
            Vector3 pos = go.pos;
            Vector3 rot = go.rot;
            pos.z += z_length;
            string goName = go.name;
            switch (goName)
            {
                case "smallBlock1":
                case "extraSmallBlock1":
                    pos.y += 1;
                    sceneObject = SetSceneObject(Pool.GetObjectForType(goName + "_real", true), pos, rot);
                    break;

                case "palm":
                    string soName = goName;
                    int randNum = Random.Range(0, 3);
                    if (randNum == 1)
                        soName = "palm2";
                    else if (randNum == 2)
                        soName = "palm3";
                    sceneObject = SetSceneObject(Pool.GetObjectForType(goName + "_real", false), pos, rot);
                    break;

                case "extralargeBlock1":
                case "largeBlock1":
                case "mediumBlock1":
                    pos.y += 1;
                    sceneObject = SetSceneObject(Pool.GetObjectForType(goName + "_real", false), pos, rot);
                    break;

                case "Coin":
                case "bloodx1":
                    sceneObject = SetSceneObject(Pool.GetObjectForType(goName + "_real", false), pos, rot);
                    sceneObject.GetComponent<GrabbableItem>().SetComboGrabbable(z_length, areaData.totalCoins);//area.totalCoins);
                    break;

                case "LevelChanger":
                case "Dropper":
                case "Sapo":
                case "flyer":

                //case "Yuyo":
                case "enemyRunner":
                case "enemyFrontal":
                case "enemyShooter":
                case "enemyWater":
                case "enemySide":
                case "ExplotionEffectBoss":
                case "enemyBack":
                case "castle":
                case "BossPartMarker":
                case "SideMountain":
                case "bonusEntrance":
                case "Cascade":
                case "firewall":
                case "Baranda1":
                case "Ray":
                case "Special3":
                case "enemyNaveSimple":
                case "BichoVuela":
                case "palmTall":
                case "palmSmall":
                    sceneObject = SetSceneObject(Pool.GetObjectForType(goName + "_real", false), pos, rot);
                    break;
                default:
                    if (goName != "Coin1")
                    {
                       // print("OTHER: " + goName);
                        sceneObject = SetOtherGO(goName, pos, go);
                    }
                    break;
            }
            if (sceneObject != null)
            {
                areaSceneObjectManager.AddComponentsToSceneObject(go, sceneObject.gameObject);
                SceneObjectData soData = sceneObject.SoData;

                if (soData != null)
                {
                    if (soData.random_pos_x != 0)
                    {
                        pos.x += Random.Range(-soData.random_pos_x, soData.random_pos_x);
                    }
                }
                if (lastSceneObjectContainer != null && go.isChild)
                    manager.AddSceneObject(sceneObject, pos, lastSceneObjectContainer);
                else
                    manager.AddSceneObject(sceneObject, pos);
            }
            if (goName == "Container")
            {
                lastSceneObjectContainer = sceneObject.transform;
            }
        }
    }
    SceneObject SetSceneObject(SceneObject so, Vector3 pos, Vector3 rot)
    {
        so.isActive = false;
        so.transform.position = pos;
        so.transform.localEulerAngles = rot;
        return so;
    }
    SceneObject SetOtherGO(string goName, Vector3 pos, AreaSceneObjectData go)
    {
        SceneObject clone = null;
        if (goName == "FloorSurface")
            clone = FloorSurface;
        if (goName == "PisoPinche")
            clone = PisoPinche;
        else if (goName == "Catapulta")
            clone = Catapulta;
        else if (goName == "house1")
            clone = house1;
        else if (goName == "house2")
            clone = house2;
        else if (goName == "house3")
            clone = house3;
        else if (goName == "house4")
            clone = house4;
        else if (goName == "rampa")
            clone = rampa;
        else if (goName == "rampaHuge")
            clone = rampaHuge;
        else if (goName == "rampaSmall")
            clone = rampaSmall;
        else if (goName == "wallBig")
        {
            //  addDecorationWithRotation("Graffiti_Real", pos, go.transform.localEulerAngles);
            clone = wallBig;
        }
        else if (goName == "wallMedium")
            clone = wallMedium;
        else if (goName == "wallSmall")
            clone = wallSmall;
        else if (goName == "wallSuperSmall")
            clone = wallSuperSmall;
        else if (goName == "jumper")
            clone = jumper;
        else if (goName == "Lava")
            clone = Lava;
        else if (goName == "Star")
            clone = Star;
        else if (goName == "Water")
            clone = Water;
        else if (goName == "Boss1")
            clone = Boss1;
        else if (goName == "BossCalecitas1")
            clone = BossCalecitas1;
        else if (goName == "BossCreator")
            clone = BossCreator;
        else if (goName == "BossSpace1")
            clone = BossSpace1;
        else if (goName == "BossPacmans")
            clone = BossPacmans;
        else if (goName == "BossGalaga")
            clone = BossGalaga;
        else if (goName == "Starting")
            clone = Starting;
        else if (goName == "Ending")
            clone = Ending;
        else if (goName == "bomb1")
        {
            clone = bomb1;
        }
        else if (goName == "Laser")
        {
            clone = Laser;
            Events.OnBossDropBomb();
        }
        else if (goName == "tunel1")
            clone = tunel1;
        else if (goName == "tunel2")
            clone = tunel2;
        else if (goName == "cilindro")
            clone = cilindro;
        else if (goName == "cilindroBig")
            clone = cilindroBig;
        else if (goName == "enemyGhost")
            clone = enemyGhost;
        else if (goName == "streetFloor")
            clone = streetFloor;
        else if (goName == "Container")
            clone = Container;
        else if (goName == "Fish")
            clone = Fish;
        else if (goName == "streetFloorSmall")
            clone = streetFloorSmall;
        else if (goName == "levelSignal")
            clone = levelSignal;
        else if (goName == "GrabbableItem")
            clone = GrabbableItem;
        else if (goName == "borde1")
            clone = borde1;
        else if (goName == "fences")
            clone = fences;
        else if (goName == "cruz")
            clone = cruz;
        else if (goName == "CruzGrande")
            clone = CruzGrande;
        else if (goName == "rueda1")
            clone = rueda1;
        else if (goName == "helice1")
            clone = helice1;
        else if (goName == "pisoRotatorio")
            clone = pisoRotatorio;
        else if (goName == "sombrilla")
            clone = sombrilla;
        else if (goName == "FloorSlider")
            clone = FloorSlider;

        if (clone)
        {
            SceneObject sceneObject = Instantiate(clone, pos, Quaternion.identity) as SceneObject;
            sceneObject.transform.localEulerAngles = go.rot;
            return sceneObject;
        }
        return null;
    }
    Transform lastSceneObjectContainer;


    //public void addDecoration(string name, Vector3 pos, Vector3 offset)
    //{
    //    SceneObject newSceneObject = Pool.GetObjectForType(name, true);
    //    if (newSceneObject == null)
    //        return;
    //    pos.z += offset.z;
    //    pos.x += offset.x;
    //    manager.AddSceneObject(newSceneObject, pos);
    //}

    public void deleteAll()
    {
        GameObject[] objects = GameObject.FindGameObjectsWithTag("sceneObject");
        foreach (var go in objects)
        {
            Destroy(go);
        }
    }

    //bool canBeDisplayed(AreaSceneObjectData go)
    //{
    //    if (go == null)
    //        return false;
    //    if (go.soData.Count > 0)
    //    {
    //        SceneObjectDataGeneric data = go.soData[0];
    //        if (data.minPayers > 0 && data.minPayers > Game.Instance.level.charactersManager.getTotalCharacters())
    //            return false;
    //    }
    //    return true;
    //}

}
