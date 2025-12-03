using UnityEngine;
using Unity.InferenceEngine;

public class ImageBatchPetSpawner : MonoBehaviour
{
    [Header("Model & Assets")]
    public ModelAsset modelAsset;         // ResNet50 ONNX model
    public TextAsset labelsFile;         // synset.txt label file
    public Texture2D[] inputTextures;    // drag multiple images here

    [Header("Prefabs")]
    public GameObject catPrefab;         // cat prefab
    public GameObject dogPrefab;         // dog prefab
    public Transform spawnParent;        // usually the Player transform

    [Header("Thresholds & Layout")]
    public float petScoreThreshold = 5f; // minimum score to spawn
    public float spawnRadius = 3f;       // random area radius around Player

    Model _runtimeModel;
    Worker _worker;
    string[] _labels;

    void Start()
    {
        // 1. Load label list (one per line)
        _labels = labelsFile.text.Split('\n');

        // 2. Load ONNX model into a runtime model
        _runtimeModel = ModelLoader.Load(modelAsset);

        // 3. Create the inference worker
        _worker = new Worker(_runtimeModel, BackendType.GPUCompute);

        // 4. Loop through all test images
        foreach (Texture2D tex in inputTextures)
        {
            if (tex == null) continue;

            (string label, float score) = ClassifyTexture(tex);

            Debug.Log($"[Batch] '{tex.name}' → {label} (score={score})");

            // Skip if score too low
            if (score < petScoreThreshold)
                continue;

            // Spawn based on category
            if (IsCatLabel(label))
            {
                SpawnPet(catPrefab, "CatFrom_" + tex.name);
            }
            else if (IsDogLabel(label))
            {
                SpawnPet(dogPrefab, "DogFrom_" + tex.name);
            }
        }
    }

    (string, float) ClassifyTexture(Texture2D inputTexture)
    {
        // Prepare input tensor for ResNet50 (1x3x224x224)
        var shape = new TensorShape(1, 3, 224, 224);
        using Tensor<float> inputTensor = new Tensor<float>(shape);

        // Resize + convert from Texture2D to tensor
        var transform = new TextureTransform().SetDimensions(224, 224, 3);
        TextureConverter.ToTensor(inputTexture, inputTensor, transform);

        // Run inference
        _worker.Schedule(inputTensor);

        // Get output (1x1000 logits)
        using Tensor<float> outputTensor = _worker.PeekOutput() as Tensor<float>;

        float[] scores = outputTensor.DownloadToArray();

        // Top-1 selection
        int best = 0;
        float bestScore = scores[0];
        for (int i = 1; i < scores.Length; i++)
        {
            if (scores[i] > bestScore)
            {
                bestScore = scores[i];
                best = i;
            }
        }

        string label =
            best < _labels.Length ? _labels[best].Trim() : $"Class #{best}";

        return (label, bestScore);
    }

    bool IsCatLabel(string label)
    {
        string l = label.ToLower();
        return l.Contains("cat") || l.Contains("lynx");
    }

    bool IsDogLabel(string label)
    {
        string l = label.ToLower();

        // Common dog-related keywords that appear in ImageNet labels
        string[] dogKeywords =
        {
            "dog", "poodle", "terrier", "retriever", "shepherd", "spaniel",
            "hound", "chihuahua", "pug", "bulldog", "collie", "maltese",
            "pinscher", "doberman", "husky", "dalmatian", "rottweiler",
            "greyhound", "ridgeback", "mastiff", "setter", "dachshund",
            "schipperke", "chow", "eskimo dog", "papillon"
        };

        foreach (var kw in dogKeywords)
        {
            if (l.Contains(kw))
                return true;
        }

        return false;
    }

    void SpawnPet(GameObject prefab, string newName)
    {
        if (prefab == null)
        {
            Debug.LogWarning("Prefab not assigned.");
            return;
        }

        // If spawnParent exists (e.g., Player), use its transform.
        Vector3 center = spawnParent != null ? spawnParent.position : Vector3.zero;

        // Random position around parent, but keep Y unchanged
        Vector3 randomOffset = new Vector3(
        UnityEngine.Random.Range(-spawnRadius, spawnRadius), // X
        0f,                                                  // Y 不动
        UnityEngine.Random.Range(-spawnRadius, spawnRadius)  // Z
        );

        Vector3 spawnPos = center + randomOffset;

        GameObject pet = Instantiate(prefab, spawnPos, Quaternion.identity);

        pet.name = newName;

        // Optional: parent under Player
        if (spawnParent != null)
            pet.transform.SetParent(spawnParent);
    }

    void OnDestroy()
    {
        _worker?.Dispose();
    }
}
