using UnityEngine;

namespace Core.Events
{
    public class EventQueueProcessor : MonoBehaviour
    {
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {
            EventQueue.ProcessQueue();
        }
    }
}

