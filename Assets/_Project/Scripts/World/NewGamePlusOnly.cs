using UnityEngine;

// Phase 10: on an object that only exists in New Game+ (layout '?' remix enemies). Hidden on the first journey.
public class NewGamePlusOnly : MonoBehaviour
{
    private void Awake()
    {
        if (Progress.NewGamePlus <= 0) gameObject.SetActive(false);
    }
}
