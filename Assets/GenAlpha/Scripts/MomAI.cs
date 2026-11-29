using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using System.Collections.Generic;

[System.Serializable]
public class MomStateChangedEvent : UnityEvent<MomAI.State> { }
public class MomAI : MonoBehaviour
{
    [SerializeField]
    private List<Transform> choreSpots = new List<Transform>();
    [SerializeField]
    private float wanderSpeed = 1.4f;
    [SerializeField]
    private float investigateSpeed = 2.6f; //MAKE SURE THIS IS FASTER THAN THE TODDLER SO RUNNING ISNT FREE
    [SerializeField]
    private float minChoreTime = 3f;
    [SerializeField]
    private float maxChoreTime = 8f;
    [SerializeField]
    private float lookAroundTime = 4f;
    [SerializeField]
    private float lookAroundSpeed = 70f; //degrees per second she turns while looking around
    [SerializeField]
    private float arriveDistance = 0.4f;
    [SerializeField]
    private bool blaresAttractMom = true; //turn off if blares feel unfair
    [SerializeField]
    private float hearingRange = 8f; //ABOUT ONE ROOM
    [SerializeField]
    private float sightDistance = 10f;
    [SerializeField]
    private float sightAngle = 110f;
    [SerializeField]
    private float eyeHeight = 1.6f; //KEEP INSIDE HER COLLIDER OR THE SIGHT RAY HITS HERSELF
    [SerializeField]
    private float spotGraceTime = 0.4f; //how long she has to see the tablet before she notices, time to slam it down
    [SerializeField]
    private float chaseWarning = 1.6f; //she freezes and gasps this long before running, MAKE SURE THIS IS LONGER THAN THE TODDLERS LOOK AT MOM TURN
    [SerializeField]
    private float chaseSpeed = 3.0f; //MAKE SURE THIS IS FASTER THAN THE TODDLER WALKING BUT SLOWER THAN SPRINTING
    [SerializeField]
    private float catchDistance = 1.1f;
    [SerializeField]
    private float chaseDuration = 10f; //SURVIVE THIS LONG WITHOUT GETTING CAUGHT AND SHE GIVES UP
    [SerializeField]
    private float calmDownTime = 2f; //after giving up she cant spot the tablet for this long
    [SerializeField]
    private float minCheckInTime = 20f; //HOW OFTEN SHE PEEKS IN ON THE KID, she goes to the chore spot closest to them
    [SerializeField]
    private float maxCheckInTime = 35f;
    [SerializeField]
    private float timeBetweenPathFinding = 0.2f;
    [SerializeField]
    private GameObject alertIcon; //the ! over her head, turned on when she spots you

    public UnityEvent onToddlerSpotted = new UnityEvent();
    public UnityEvent onToddlerCaught = new UnityEvent();
    public MomStateChangedEvent onStateChanged = new MomStateChangedEvent();

    public static MomAI Instance { get; private set; }

    private NavMeshAgent agent;
    private Transform toddler;
    private Transform toddlerHead;
    private State currentState = State.Wandering;
    private Transform currentSpot;
    private Vector3 noisePosition;
    private bool caught = false;

    //helpers
    private int stateLifeTime = -1; //how long the state has lived in frames
    private float timeWhenEnteredState = 0;
    private float choreDuration = 0;
    private float timeWhenArrived = -1;
    private float lookDirection = 1;
    private float nextLookFlip = 0;
    private bool spotting = false;
    private float timeWhenSpotted = 0;
    private float lastPathfind = 0;
    private float nextCheckIn = 0;
    private float timeWhenGaveUp = -100;

    public bool IsSpotting => spotting;

    public enum State
    {
        Wandering, //walking to a random chore spot
        DoingChores, //standing at the spot, footsteps stop
        Investigating, //heard a blare, walks fast to it and looks around
        Chasing, //saw the tablet, gasps then runs at the toddler
    }

    void Awake()
    {
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("MOM NEEDS A NAVMESH AGENT");
            return;
        }
        if (alertIcon != null) alertIcon.SetActive(false);

        GameObject toddlerObj = GameObject.FindWithTag("Player");
        if (toddlerObj != null)
        {
            toddler = toddlerObj.transform;
            Camera camera = toddlerObj.GetComponentInChildren<Camera>();
            toddlerHead = camera != null ? camera.transform : toddler;
        }
        else
        {
            Debug.LogError("MOM CANT FIND THE TODDLER (TAG IT PLAYER)");
        }

        if (choreSpots.Count == 0)
            Debug.LogError("MOM HAS NO CHORE SPOTS");

        nextCheckIn = Time.time + Random.Range(minCheckInTime, maxCheckInTime);
    }

    // Update is called once per frame
    void Update()
    {
        if (agent == null || caught) return;

        stateLifeTime++;
        switch (currentState)
        {
            case State.Wandering:
                Wandering();
                break;
            case State.DoingChores:
                DoingChores();
                break;
            case State.Investigating:
                Investigating();
                break;
            case State.Chasing:
                Chasing();
                break;
        }

        if (isGamePlaying() && currentState != State.Chasing && !isCalmingDown()) checkForTablet();
    }

    /// <summary>
    /// Sends her to look at the spot if its within hearing range. Does nothing if blares are turned off.
    /// </summary>
    public void HearNoise(Vector3 position)
    {
        if (!blaresAttractMom || agent == null || caught) return;
        if (currentState == State.Chasing) return;
        if (Vector3.Distance(transform.position, position) > hearingRange) return;

        noisePosition = position;
        switchState(State.Investigating); //already investigating just restarts it at the new spot
        Debug.Log("MOM HEARD SOMETHING");
    }

    public State getCurrentState()
    {
        return currentState;
    }

    public bool IsMoving()
    {
        return agent != null && agent.velocity.sqrMagnitude > 0.01f;
    }

    private void Wandering()
    {
        if (JustEnteredState())
        {
            changeSpeed(wanderSpeed);
            currentSpot = pickChoreSpot();
            if (currentSpot == null || !goTo(currentSpot.position))
            {
                switchState(State.DoingChores); //nowhere to go, just stand there for a bit
                return;
            }
        }

        if (!hasArrived()) return;
        switchState(State.DoingChores);
    }

    private void DoingChores()
    {
        if (JustEnteredState())
            choreDuration = Random.Range(minChoreTime, maxChoreTime);

        if (currentSpot != null)
            turnTowards(currentSpot.forward);

        if (timeSinceLastState() < choreDuration) return;
        switchState(State.Wandering);
    }

    private void Investigating()
    {
        if (JustEnteredState())
        {
            changeSpeed(investigateSpeed);
            timeWhenArrived = -1;
            if (!goTo(noisePosition))
            {
                switchState(State.Wandering);
                return;
            }
        }

        if (!hasArrived()) return;

        if (timeWhenArrived < 0)
        {
            timeWhenArrived = Time.time;
            lookDirection = Random.value < 0.5f ? -1 : 1;
            nextLookFlip = Time.time + Random.Range(0.8f, 1.6f);
        }
        LookAround();

        if (Time.time - timeWhenArrived < lookAroundTime) return;
        switchState(State.Wandering);
    }

    private void Chasing()
    {
        if (JustEnteredState())
        {
            agent.ResetPath();
            if (alertIcon != null) alertIcon.SetActive(true);
        }

        if (timeSinceLastState() < chaseWarning)
        {
            turnTowards(toddler.position - transform.position);
            return;
        }

        if (timeSinceLastState() > chaseWarning + chaseDuration)
        {
            GiveUp();
            return;
        }

        changeSpeed(chaseSpeed);
        if (isPathfindTime()) goTo(toddler.position);

        if (!isGamePlaying() || distanceFromToddler() > catchDistance) return;

        caught = true;
        agent.ResetPath();
        Debug.Log("TABLET CONFISCATED");
        onToddlerCaught.Invoke();
    }

    private void GiveUp()
    {
        if (alertIcon != null) alertIcon.SetActive(false);
        timeWhenGaveUp = Time.time;
        Debug.Log("MOM GAVE UP");
        switchState(State.Wandering);
    }

    //turns one way then the other at random times so the sweep isnt predictable
    private void LookAround()
    {
        if (Time.time >= nextLookFlip)
        {
            lookDirection *= -1;
            nextLookFlip = Time.time + Random.Range(0.8f, 1.6f);
        }
        transform.Rotate(0, lookDirection * lookAroundSpeed * Time.deltaTime, 0);
    }

    //distance, then angle, then raycast, the tablet bool goes first since its free
    private void checkForTablet()
    {
        if (!canSeeTablet())
        {
            spotting = false;
            return;
        }

        if (!spotting)
        {
            spotting = true;
            timeWhenSpotted = Time.time;
        }
        if (Time.time - timeWhenSpotted < spotGraceTime) return;

        spotting = false;
        Debug.Log("MOM SAW THE TABLET");
        switchState(State.Chasing);
        onToddlerSpotted.Invoke();
    }

    private bool canSeeTablet()
    {
        if (toddlerHead == null) return false;
        if (Tablet.Instance == null || !Tablet.Instance.IsUp) return false;

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 toToddler = toddlerHead.position - eye;
        if (toToddler.magnitude > sightDistance) return false;

        Vector3 flat = new Vector3(toToddler.x, 0, toToddler.z);
        if (Vector3.Angle(transform.forward, flat) > sightAngle / 2) return false;

        if (Physics.Linecast(eye, toddlerHead.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.root != toddler) return false;
        }
        return true;
    }

    private Transform pickChoreSpot()
    {
        if (choreSpots.Count == 0) return null;
        if (choreSpots.Count == 1) return choreSpots[0];
        if (Time.time >= nextCheckIn && toddler != null) return CheckOnToddler();

        Transform spot = currentSpot;
        while (spot == currentSpot)
            spot = choreSpots[Random.Range(0, choreSpots.Count)];
        return spot;
    }

    //every so often she does the chore closest to the kid, so hiding in one room doesnt work forever
    private Transform CheckOnToddler()
    {
        nextCheckIn = Time.time + Random.Range(minCheckInTime, maxCheckInTime);

        Transform closest = null;
        float closestDistance = Mathf.Infinity;
        foreach (Transform spot in choreSpots)
        {
            if (spot == currentSpot) continue;
            float distance = Vector3.Distance(spot.position, toddler.position);
            if (distance >= closestDistance) continue;

            closest = spot;
            closestDistance = distance;
        }
        Debug.Log("MOM IS CHECKING ON THE KID");
        return closest;
    }

    //HELPERS
    //right after a chase she leaves you alone for a bit so you dont get caught again straight away
    private bool isCalmingDown()
    {
        return Time.time - timeWhenGaveUp < calmDownTime;
    }

    private bool isPathfindTime()
    {
        if (Time.time - lastPathfind < timeBetweenPathFinding && !JustEnteredState())
            return false;

        lastPathfind = Time.time;
        return true;
    }

    private float distanceFromToddler()
    {
        Vector3 offset = toddler.position - transform.position;
        offset.y = 0;
        return offset.magnitude;
    }

    private bool goTo(Vector3 position)
    {
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return false;

        agent.isStopped = false;
        agent.SetDestination(hit.position);
        return true;
    }

    private bool hasArrived()
    {
        if (agent.pathPending) return false;
        return agent.remainingDistance <= arriveDistance;
    }

    private void turnTowards(Vector3 direction)
    {
        direction.y = 0;
        if (direction.sqrMagnitude < 0.001f) return;
        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, agent.angularSpeed * Time.deltaTime);
    }

    private void switchState(State newState)
    {
        stateLifeTime = -1;
        currentState = newState;
        timeWhenEnteredState = Time.time;
        Debug.Log("MOM: " + currentState);
        onStateChanged.Invoke(newState);
    }

    private float timeSinceLastState()
    {
        return Time.time - timeWhenEnteredState;
    }

    //wont change speed if it already is set to this
    //because changing speed when you dont need to every frame messes with the acceleration
    private void changeSpeed(float speed)
    {
        if (agent.speed == speed) return;
        agent.speed = speed;
    }

    private bool JustEnteredState()
    {
        if (stateLifeTime <= 0)
            return true;
        else
            return false;
    }

    private bool isGamePlaying()
    {
        return GameManager.Instance == null || GameManager.Instance.IsPlaying;
    }
}
