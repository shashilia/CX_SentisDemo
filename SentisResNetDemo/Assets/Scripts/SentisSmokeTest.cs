using UnityEngine;
using Unity.InferenceEngine;

public class SentisSmokeTest : MonoBehaviour
{
    public Unity.InferenceEngine.ModelAsset modelAsset;

    void Start()
    {
        Debug.Log("SentisSmokeTest running. ModelAsset type = " + (modelAsset == null ? "null" : modelAsset.GetType().Name));
    }
}
