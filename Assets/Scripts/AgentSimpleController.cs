using UnityEngine;
using UnityEngine.AI;
public class AgentSimpleController : MonoBehaviour
{
    public Transform Target;
    private NavMeshAgent agent;

    [Header("Combate")]
    public int damage = 10; // Daño que inflige el enemigo

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (Target == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                Target = playerObject.transform;
            }
        }
    }

    void Update()
    {
        if (agent != null && Target != null)
        {
            agent.SetDestination(Target.position);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ThirdPersonController player = other.GetComponent<ThirdPersonController>();
            if (player != null)
            {
                player.TakeDamage(damage);
            }
        }
    }
    
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (Target != null)
        {
            Vector3 dir = Target.position - transform.position;
            Gizmos.DrawRay(transform.position, dir);
        }
    }
}
